using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MKSANCrud.DTOs.Agente;

namespace MKSANCrud.Services.Agente;

public sealed partial class AgenteClinicaService
{
    private sealed record OpcaoHorarioDisponivel(
        int MedicoId,
        string Medico,
        string Especialidade,
        string Data,
        string Horario);

    private static bool EhConfirmacaoDireta(string mensagem)
    {
        var texto = NormalizarTexto(mensagem);
        return texto is
            "sim" or "s" or "ss" or "simm" or "confirmo" or
            "confirmado" or "pode" or "pode sim" or "pode agendar" or
            "pode fazer" or "pode fazer isso" or "claro" or
            "ok" or "okay" or "beleza" or "blz" or "isso mesmo";
    }

    private async Task<AgenteResposta> ConfirmarAgendamentoSelecionadoAsync(
        Sessao sessao,
        string sessionId,
        string textoUsuario,
        AgenteUsuarioContexto usuario,
        CancellationToken cancellationToken)
    {
        var args = (JsonObject)sessao.MutacaoPendenteArgs!.DeepClone();
        var chaveEsperada = sessao.MutacaoPendenteChave;
        var chaveAtual = ChaveMutacao("agendar_consulta", args, usuario);

        sessao.Historico.Add(ConteudoTexto("user", textoUsuario));

        if (!string.Equals(chaveEsperada, chaveAtual, StringComparison.Ordinal))
        {
            LimparMutacaoPendente(sessao);
            const string alteracao = "A opção escolhida mudou. Consulte os horários novamente antes de confirmar.";
            sessao.Historico.Add(ConteudoTexto("model", alteracao));
            ApararHistorico(sessao.Historico);
            return new AgenteResposta { SessionId = sessionId, Resposta = alteracao };
        }

        var resultado = await _tools.ExecutarAsync(
            "agendar_consulta",
            args,
            textoUsuario,
            usuario,
            cancellationToken);

        var resposta =
            CriarRespostaDiretaFerramenta("agendar_consulta", resultado) ??
            resultado["mensagem"]?.GetValue<string?>() ??
            "Não consegui concluir o agendamento. Confira a disponibilidade e tente novamente.";

        // A tentativa foi consumida. Se a vaga tiver sido ocupada nesse intervalo,
        // o paciente pode escolher outra opção sem reutilizar uma confirmação antiga.
        LimparMutacaoPendente(sessao);

        if (resultado["sucesso"]?.GetValue<bool?>() == true)
        {
            sessao.UltimoResultadoAgendamento = null;
            sessao.UltimoResultadoAgendamentoUtc = null;
        }

        sessao.Historico.Add(ConteudoTexto("model", resposta));
        ApararHistorico(sessao.Historico);

        return new AgenteResposta
        {
            SessionId = sessionId,
            Resposta = resposta
        };
    }

    private AgenteResposta? TentarResponderSelecaoHorario(
        Sessao sessao,
        string sessionId,
        string textoUsuario,
        AgenteUsuarioContexto usuario)
    {
        if (!TentarLerHorario(textoUsuario, out var hora, out var minuto))
            return null;

        if (sessao.UltimoResultadoAgendamento is null ||
            !sessao.UltimoResultadoAgendamentoUtc.HasValue ||
            sessao.UltimoResultadoAgendamentoUtc.Value < DateTime.UtcNow.AddMinutes(-15))
            return null;

        var opcoes = ExtrairOpcoesDisponibilidade(sessao.UltimoResultadoAgendamento);
        var correspondencias = opcoes
            .Where(o =>
                TentarLerHorario(o.Horario, out var h, out var m) &&
                h == hora &&
                (!minuto.HasValue || m == minuto.Value))
            .OrderBy(o => o.Data, StringComparer.Ordinal)
            .ThenBy(o => o.Horario, StringComparer.Ordinal)
            .ThenBy(o => o.Medico, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (correspondencias.Count == 0)
            return null;

        sessao.Historico.Add(ConteudoTexto("user", textoUsuario));

        string resposta;
        if (correspondencias.Count == 1)
        {
            var opcao = correspondencias[0];
            var args = new JsonObject
            {
                ["medicoId"] = opcao.MedicoId,
                ["data"] = opcao.Data,
                ["horario"] = opcao.Horario,
                ["observacao"] = string.Empty
            };

            var chamada = new FunctionCall("agendar_consulta", args);
            var chave = ChaveMutacao("agendar_consulta", args, usuario);
            RegistrarMutacaoPendente(sessao, chamada, chave);

            var profissional = string.IsNullOrWhiteSpace(opcao.Especialidade)
                ? opcao.Medico
                : $"{opcao.Medico} — {opcao.Especialidade}";

            resposta =
                $"Você escolheu **{profissional}**, em {FormatarData(opcao.Data)} às {opcao.Horario}. " +
                "Posso confirmar o agendamento? Responda **sim** para concluir.";
        }
        else
        {
            // Não escolhe automaticamente entre horários próximos ou profissionais
            // diferentes. Mostra as correspondências e pede uma escolha inequívoca.
            LimparMutacaoPendente(sessao);
            var linhas = correspondencias
                .Take(6)
                .Select(o =>
                {
                    var profissional = string.IsNullOrWhiteSpace(o.Especialidade)
                        ? o.Medico
                        : $"{o.Medico} — {o.Especialidade}";
                    return $"• **{profissional}**: {FormatarData(o.Data)} às {o.Horario}";
                });

            resposta =
                $"Encontrei mais de uma opção às {hora:00}h. Qual delas você prefere?\n" +
                string.Join("\n", linhas) +
                "\nResponda com o horário completo, por exemplo, 14:30.";

            if (correspondencias.Count > 6)
                resposta += "\nSe preferir, informe também a data ou o profissional.";
        }

        sessao.Historico.Add(ConteudoTexto("model", resposta));
        ApararHistorico(sessao.Historico);

        return new AgenteResposta
        {
            SessionId = sessionId,
            Resposta = resposta
        };
    }

    private static bool TentarLerHorario(
        string valor,
        out int hora,
        out int? minuto)
    {
        hora = 0;
        minuto = null;

        if (string.IsNullOrWhiteSpace(valor))
            return false;

        var match = Regex.Match(
            valor.Trim(),
            @"^(?:(?:às|as)\s*)?(?<hora>\d{1,2})(?:(?::|h)(?<minuto>\d{2}))?\s*(?:h|horas?)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

        if (!match.Success ||
            !int.TryParse(match.Groups["hora"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out hora) ||
            hora is < 0 or > 23)
            return false;

        if (match.Groups["minuto"].Success)
        {
            if (!int.TryParse(
                    match.Groups["minuto"].Value,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var minutoLido))
                return false;

            minuto = minutoLido;
        }

        return !minuto.HasValue || minuto.Value is >= 0 and <= 59;
    }

    private static List<OpcaoHorarioDisponivel> ExtrairOpcoesDisponibilidade(
        JsonObject resultado)
    {
        var opcoes = new List<OpcaoHorarioDisponivel>();
        if (resultado["sucesso"]?.GetValue<bool?>() != true ||
            resultado["dados"] is not JsonObject dados)
            return opcoes;

        if (dados["opcoes"] is JsonArray opcoesDiretas)
        {
            foreach (var item in opcoesDiretas.OfType<JsonObject>())
            {
                AdicionarOpcao(
                    opcoes,
                    LerInteiro(item["medicoId"]) ?? LerInteiro(item["id"]),
                    LerTexto(item["medico"]) ?? LerTexto(item["nome"]),
                    LerTexto(item["especialidade"]),
                    LerTexto(item["data"]),
                    LerTexto(item["horario"]));
            }
        }

        if (dados["resultados"] is JsonArray resultados)
        {
            foreach (var grupo in resultados.OfType<JsonObject>())
            {
                var medicoId = LerInteiro(grupo["medicoId"]) ?? LerInteiro(grupo["id"]);
                var medico = LerTexto(grupo["medico"]) ?? LerTexto(grupo["nome"]);
                var especialidade = LerTexto(grupo["especialidade"]);

                if (grupo["horarios"] is JsonArray horarios &&
                    LerTexto(grupo["data"]) is string dataGrupo)
                {
                    foreach (var horario in horarios)
                    {
                        AdicionarOpcao(
                            opcoes,
                            medicoId,
                            medico,
                            especialidade,
                            dataGrupo,
                            LerTexto(horario));
                    }
                }

                if (grupo["datas"] is JsonArray datas)
                {
                    foreach (var dataItem in datas.OfType<JsonObject>())
                    {
                        var data = LerTexto(dataItem["data"]);
                        if (dataItem["horarios"] is not JsonArray horariosData)
                            continue;

                        foreach (var horario in horariosData)
                        {
                            AdicionarOpcao(
                                opcoes,
                                medicoId,
                                medico,
                                especialidade,
                                data,
                                LerTexto(horario));
                        }
                    }
                }
            }
        }

        return opcoes
            .GroupBy(o => $"{o.MedicoId}|{o.Data}|{o.Horario}", StringComparer.Ordinal)
            .Select(g => g.First())
            .ToList();
    }

    private static void AdicionarOpcao(
        List<OpcaoHorarioDisponivel> destino,
        int? medicoId,
        string? medico,
        string? especialidade,
        string? data,
        string? horario)
    {
        if (!medicoId.HasValue ||
            medicoId.Value <= 0 ||
            string.IsNullOrWhiteSpace(medico) ||
            string.IsNullOrWhiteSpace(data) ||
            string.IsNullOrWhiteSpace(horario) ||
            !DateTime.TryParseExact(
                data,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _))
            return;

        if (!TimeSpan.TryParse(horario, CultureInfo.InvariantCulture, out var tempo) ||
            tempo < TimeSpan.Zero ||
            tempo >= TimeSpan.FromDays(1))
            return;

        destino.Add(new OpcaoHorarioDisponivel(
            medicoId.Value,
            medico.Trim(),
            especialidade?.Trim() ?? string.Empty,
            data,
            tempo.ToString(@"hh\:mm", CultureInfo.InvariantCulture)));
    }

    private static string? LerTexto(JsonNode? node)
    {
        if (node is JsonValue value && value.TryGetValue<string>(out var texto))
            return texto;

        return node?.ToString();
    }

    private static int? LerInteiro(JsonNode? node)
    {
        if (node is JsonValue value && value.TryGetValue<int>(out var numero))
            return numero;

        return int.TryParse(
            node?.ToString(),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out numero)
            ? numero
            : null;
    }
}
