using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net.Mail;
using MKSANCrud.Options;
using MKSANCrud.Data;
using MKSANCrud.DTOs.Atendimento;
using MKSANCrud.Models.Atendimento;
using MKSANCrud.Services.Atendimento.Canais.Email;
using Npgsql;

namespace MKSANCrud.Services.Atendimento;

public sealed class AtendimentoEnvioService(
    IEnumerable<ICanalAtendimentoSender> senders,
    MKSANContext context,
    TimeProvider clock,
    ILogger<AtendimentoEnvioService> logger,
    IOptions<GmailInboxOptions> gmailInboxOptions)
{
    private readonly GmailInboxOptions _gmailInboxOptions = gmailInboxOptions.Value;
    private readonly IReadOnlyDictionary<CanalAtendimento, ICanalAtendimentoSender> _senders =
        senders.ToDictionary(s => s.Canal);

    public bool CanalConfigurado(CanalAtendimento canal) => canal == CanalAtendimento.Web ||
        (_senders.TryGetValue(canal, out var sender) && sender.Configurado);

    public async Task<MensagemAtendimento> EnviarAsync(
        ConversaAtendimento conversa, string texto, AutorMensagemAtendimento autor,
        string? autorUsuarioId = null, string? assunto = null, CancellationToken ct = default)
    {
        var mensagem = NovaMensagem(conversa, texto, autor, autorUsuarioId);
        context.MensagensAtendimento.Add(mensagem);
        await context.SaveChangesAsync(ct);
        return await EnviarReservadaAsync(mensagem, conversa, assunto, ct);
    }

    // Uma chave representa um evento de negócio, não uma tentativa de transporte.
    public Task<MensagemAtendimento> EnviarAvisoAsync(
        ConversaAtendimento conversa, string texto, string chave, CancellationToken ct = default) =>
        EnviarComChaveAsync(conversa, texto, chave, AutorMensagemAtendimento.Sistema, ct);

    public Task<MensagemAtendimento> EnviarRespostaIaAsync(
        ConversaAtendimento conversa, string texto, long entradaId, CancellationToken ct = default) =>
        EnviarComChaveAsync(conversa, texto, $"ia:resposta:{conversa.Id}:{entradaId}", AutorMensagemAtendimento.Assistente, ct);

    private async Task<MensagemAtendimento> EnviarComChaveAsync(
        ConversaAtendimento conversa, string texto, string chave, AutorMensagemAtendimento autor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(chave) || chave.Length > 160)
            throw new ArgumentException("Chave de aviso inválida.", nameof(chave));
        var existente = await context.MensagensAtendimento.Include(m => m.Conversa).FirstOrDefaultAsync(m => m.ChaveEnvio == chave, ct);
        if (existente is not null)
            return await TentarExistenteAsync(existente, existente.Conversa ?? conversa, true, ct);

        // Aproveita um aviso equivalente da versão anterior sem apagar o histórico.
        var conteudo = NormalizarTexto(texto);
        var anterior = autor == AutorMensagemAtendimento.Sistema
            ? await context.MensagensAtendimento
                .Where(m => m.ConversaAtendimentoId == conversa.Id && m.ChaveEnvio == null &&
                    m.Direcao == DirecaoMensagemAtendimento.Saida && m.Autor == autor && m.Texto == conteudo)
                .OrderByDescending(m => m.Status == StatusMensagemAtendimento.Enviada)
                .ThenBy(m => m.Id).FirstOrDefaultAsync(ct)
            : null; // Respostas de entradas diferentes podem ter o mesmo texto legitimamente.
        var mensagem = anterior ?? NovaMensagem(conversa, conteudo, autor, null);
        mensagem.ChaveEnvio = chave;
        mensagem.VersaoEnvio = Guid.NewGuid();
        if (anterior is null) context.MensagensAtendimento.Add(mensagem);
        else if (mensagem.Status == StatusMensagemAtendimento.Falhou &&
                 mensagem.Erro?.Contains("HTTP 429", StringComparison.OrdinalIgnoreCase) == true)
            mensagem.ProximaTentativaEm = clock.GetUtcNow().UtcDateTime;
        try { await context.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException ||
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_MensagensAtendimento_ChaveEnvio" })
        {
            context.Entry(mensagem).State = EntityState.Detached;
            var reservada = await context.MensagensAtendimento.Include(m => m.Conversa).FirstOrDefaultAsync(m => m.ChaveEnvio == chave, ct);
            if (reservada is null) throw;
            return await TentarExistenteAsync(reservada, reservada.Conversa ?? conversa, true, ct);
        }
        return anterior is null
            ? await EnviarReservadaAsync(mensagem, conversa, null, ct)
            : await TentarExistenteAsync(mensagem, conversa, true, ct);
    }

    public async Task<MensagemAtendimento?> AprovarRascunhoAsync(
        long mensagemId,
        string usuarioId,
        CancellationToken ct = default)
    {
        var mensagem = await context.MensagensAtendimento.Include(m => m.Conversa)
            .FirstOrDefaultAsync(m => m.Id == mensagemId &&
                m.Direcao == DirecaoMensagemAtendimento.Saida &&
                m.Autor == AutorMensagemAtendimento.Assistente &&
                m.Status == StatusMensagemAtendimento.AguardandoAprovacao, ct);
        if (mensagem?.Conversa is null || mensagem.Conversa.Canal != CanalAtendimento.Email)
            return null;

        mensagem.Status = StatusMensagemAtendimento.Processando;
        mensagem.AutorUsuarioId = usuarioId;
        mensagem.VersaoEnvio = Guid.NewGuid();
        try { await context.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            await context.Entry(mensagem).ReloadAsync(ct);
            return mensagem.Status == StatusMensagemAtendimento.Enviada ? mensagem : null;
        }

        return await EnviarReservadaAsync(mensagem, mensagem.Conversa, mensagem.Conversa.Assunto, ct);
    }

    public async Task<bool> DescartarRascunhoAsync(
        long mensagemId,
        string usuarioId,
        CancellationToken ct = default)
    {
        var mensagem = await context.MensagensAtendimento.FirstOrDefaultAsync(m =>
            m.Id == mensagemId &&
            m.Direcao == DirecaoMensagemAtendimento.Saida &&
            m.Autor == AutorMensagemAtendimento.Assistente &&
            m.Status == StatusMensagemAtendimento.AguardandoAprovacao, ct);
        if (mensagem is null) return false;

        mensagem.Status = StatusMensagemAtendimento.Ignorada;
        mensagem.AutorUsuarioId = usuarioId;
        mensagem.Erro = "Rascunho descartado pela equipe.";
        mensagem.VersaoEnvio = Guid.NewGuid();
        try { await context.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return false; }
        return true;
    }

    public async Task<MensagemAtendimento?> ReenviarAsync(long mensagemId, CancellationToken ct = default)
    {
        var mensagem = await context.MensagensAtendimento.Include(m => m.Conversa)
            .FirstOrDefaultAsync(m => m.Id == mensagemId && m.Direcao == DirecaoMensagemAtendimento.Saida, ct);
        return mensagem?.Conversa is null ? null
            : await TentarExistenteAsync(mensagem, mensagem.Conversa, false, ct);
    }

    private async Task<MensagemAtendimento> TentarExistenteAsync(
        MensagemAtendimento mensagem, ConversaAtendimento conversa, bool automatico, CancellationToken ct)
    {
        await context.Entry(mensagem).ReloadAsync(ct);
        if (mensagem.Status != StatusMensagemAtendimento.Falhou || mensagem.ReenvioBloqueado ||
            mensagem.ProximaTentativaEm > clock.GetUtcNow().UtcDateTime ||
            (automatico && mensagem.ProximaTentativaEm is null))
            return mensagem;

        mensagem.Status = StatusMensagemAtendimento.Processando;
        mensagem.VersaoEnvio = Guid.NewGuid();
        try { await context.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            await context.Entry(mensagem).ReloadAsync(ct);
            return mensagem;
        }
        return await EnviarReservadaAsync(mensagem, conversa, null, ct);
    }

    private async Task<MensagemAtendimento> EnviarReservadaAsync(
        MensagemAtendimento mensagem, ConversaAtendimento conversa, string? assunto, CancellationToken ct)
    {
        CanalEnvioResultado resultado;
        try
        {
            if (conversa.Canal == CanalAtendimento.Web) resultado = CanalEnvioResultado.Ok();
            else if (!_senders.TryGetValue(conversa.Canal, out var sender))
                resultado = CanalEnvioResultado.Falha("Canal sem provedor registrado.");
            else if (!sender.Configurado)
                resultado = CanalEnvioResultado.Falha("Canal ainda não foi configurado.");
            else
            {
                var replyTo = conversa.Canal == CanalAtendimento.Email
                    ? (_gmailInboxOptions.Enabled &&
                       MailAddress.TryCreate(_gmailInboxOptions.MailboxEmail?.Trim(), out var gmailMailbox)
                        ? gmailMailbox.Address
                        : null)
                    : null;
                var destinatario = conversa.IdentificadorExterno;
                string? telefonePacienteNormalizado = null;
                if (conversa.Canal == CanalAtendimento.WhatsApp && conversa.PacienteId is int pacienteId)
                {
                    telefonePacienteNormalizado = AtendimentoIdentidadeService.NormalizarTelefone(
                        await context.Pacientes.AsNoTracking()
                            .Where(p => p.Id == pacienteId && p.Ativo)
                            .Select(p => p.Telefone)
                            .FirstOrDefaultAsync(ct));

                    var numeroDaConversa = AtendimentoIdentidadeService.NormalizarTelefone(
                        conversa.IdentificadorExterno);

                    // Conversas recebidas como LID não possuem um número de telefone
                    // utilizável no IdentificadorExterno. Quando a equipe já vinculou
                    // a conversa ao paciente, usamos o telefone real do cadastro.
                    if (!EhTelefoneWhatsApp(numeroDaConversa) &&
                        EhTelefoneWhatsApp(telefonePacienteNormalizado))
                        destinatario = telefonePacienteNormalizado!;
                }

                resultado = await sender.EnviarAsync(
                    destinatario,
                    mensagem.Texto,
                    assunto ?? conversa.Assunto,
                    ct,
                    replyTo);

                // Alguns eventos antigos da Evolution persistem um telefone que já
                // não está registrado no WhatsApp. Só quando o provedor confirma
                // explicitamente "exists=false" tentamos, uma única vez, o telefone
                // principal do paciente vinculado. Nunca fazemos fallback em timeout,
                // 429 ou HTTP 400 genérico, para evitar mensagens duplicadas.
                if (!resultado.Sucesso && resultado.DestinatarioNaoEncontrado &&
                    conversa.Canal == CanalAtendimento.WhatsApp &&
                    EhTelefoneWhatsApp(telefonePacienteNormalizado) &&
                    !string.Equals(
                        AtendimentoIdentidadeService.NormalizarTelefone(destinatario),
                        telefonePacienteNormalizado,
                        StringComparison.Ordinal))
                {
                    logger.LogWarning(
                        "Evolution não reconheceu o destinatário original da conversa {ConversaId}; tentando uma vez o telefone do paciente vinculado {PacienteId}.",
                        conversa.Id,
                        conversa.PacienteId);

                    resultado = await sender.EnviarAsync(
                        telefonePacienteNormalizado!,
                        mensagem.Texto,
                        assunto ?? conversa.Assunto,
                        ct,
                        replyTo);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Resultado de envio não confirmado na conversa {ConversaId}.", conversa.Id);
            resultado = new CanalEnvioResultado
            {
                Erro = "O provedor não confirmou o envio. Confira o canal antes de enviar outra mensagem.",
                ReenvioBloqueado = true
            };
        }
        mensagem.Status = resultado.Sucesso
            ? resultado.StatusConfirmado ?? StatusMensagemAtendimento.Enviada
            : StatusMensagemAtendimento.Falhou;
        mensagem.MensagemExternaId = resultado.MensagemExternaId;
        mensagem.Erro = resultado.Erro;
        mensagem.ProximaTentativaEm = resultado.ProximaTentativaEm;
        mensagem.ReenvioBloqueado = resultado.ReenvioBloqueado;
        mensagem.EnviadoEm = resultado.Sucesso ? clock.GetUtcNow().UtcDateTime : null;
        mensagem.VersaoEnvio = Guid.NewGuid();
        conversa.AtualizadoEm = clock.GetUtcNow().UtcDateTime;
        conversa.UltimaInteracaoEm = conversa.AtualizadoEm;
        // Guarda o resultado mesmo se o navegador fechar/cancelar a requisição.
        using var gravacao = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await context.SaveChangesAsync(gravacao.Token);
        return mensagem;
    }

    private static bool EhTelefoneWhatsApp(string? telefoneNormalizado) =>
        !string.IsNullOrWhiteSpace(telefoneNormalizado) &&
        telefoneNormalizado.Length is >= 12 and <= 15 &&
        telefoneNormalizado.All(char.IsDigit);

    private MensagemAtendimento NovaMensagem(ConversaAtendimento conversa, string texto,
        AutorMensagemAtendimento autor, string? usuarioId) => new()
    {
        ConversaAtendimentoId = conversa.Id,
        Direcao = DirecaoMensagemAtendimento.Saida,
        Autor = autor,
        AutorUsuarioId = usuarioId,
        Texto = NormalizarTexto(texto),
        Status = StatusMensagemAtendimento.Processando,
        CriadoEm = clock.GetUtcNow().UtcDateTime
    };

    private static string NormalizarTexto(string texto)
    {
        var valor = texto.Trim();
        if (valor.Length is 0 or > 5000)
            throw new ArgumentException("A mensagem deve ter entre 1 e 5000 caracteres.", nameof(texto));
        return valor;
    }
}
