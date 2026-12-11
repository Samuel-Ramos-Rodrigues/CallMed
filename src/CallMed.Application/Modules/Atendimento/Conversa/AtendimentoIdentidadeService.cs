using Microsoft.EntityFrameworkCore;
using MKSANCrud.Data;
using MKSANCrud.Models;
using MKSANCrud.Models.Atendimento;

namespace MKSANCrud.Services.Atendimento;

public sealed class AtendimentoIdentidadeService
{
    private readonly MKSANContext _context;

    public AtendimentoIdentidadeService(MKSANContext context)
    {
        _context = context;
    }

    public async Task<Paciente?> ResolverPacienteAsync(
        CanalAtendimento canal,
        string identificador,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(identificador))
            return null;

        if (canal == CanalAtendimento.Email)
        {
            var email = identificador.Trim().ToLowerInvariant();

            return await _context.Pacientes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.Ativo && p.Email != null && p.Email.ToLower() == email,
                    ct);
        }

        if (canal is CanalAtendimento.WhatsApp or CanalAtendimento.Sms)
        {
            var telefone = NormalizarTelefone(identificador);
            if (telefone.Length < 10)
                return null;

            var candidatos = await _context.Pacientes
                .AsNoTracking()
                .Where(p =>
                    p.Ativo &&
                    p.Telefone != null &&
                    p.Telefone != "")
                .ToListAsync(ct);

            return candidatos.FirstOrDefault(
                p => TelefonesEquivalentes(
                    NormalizarTelefone(p.Telefone),
                    telefone));
        }

        return null;
    }

    public static string NormalizarIdentificador(
        CanalAtendimento canal,
        string identificador)
    {
        var bruto = identificador.Trim();
        if (canal == CanalAtendimento.Email)
            return bruto.ToLowerInvariant();

        if (canal is CanalAtendimento.WhatsApp or CanalAtendimento.Sms)
        {
            var telefone = NormalizarTelefone(bruto);
            // LIDs e identificadores não telefônicos devem continuar opacos.
            // Não reduza um JID desconhecido a um conjunto parcial de dígitos.
            return telefone.Length >= 10
                ? telefone
                : bruto.ToLowerInvariant();
        }

        return bruto;
    }

    public static string NormalizarTelefone(string? valor)
    {
        var identificador = (valor ?? string.Empty).Trim();
        if (identificador.Length == 0 ||
            identificador.Contains("@lid", StringComparison.OrdinalIgnoreCase))
            return string.Empty;

        // Evolution/WhatsApp pode enviar JIDs com sufixo de dispositivo:
        // 5511999999999:12@s.whatsapp.net. O trecho após ':' não faz parte
        // do número do paciente e precisa ser removido antes dos dígitos.
        var local = identificador.Split('@', 2)[0];
        var separadorDispositivo = local.IndexOf(':');
        if (separadorDispositivo >= 0)
            local = local[..separadorDispositivo];

        var digitos = new string(local.Where(char.IsDigit).ToArray());

        // Alguns cadastros antigos ainda guardam o celular brasileiro com 8
        // dígitos locais. Para os prefixos móveis antigos 7, 8 e 9, a Anatel
        // determinou a inclusão do nono dígito 9 antes do número antigo.
        // Isso é especialmente importante no DDD 79: +55 79 9993-7768 deve
        // ser enviado como +55 79 9 9993-7768. Linhas fixas (prefixos 2 a 5)
        // e números que já possuem 9 dígitos não são alterados.
        if (digitos.StartsWith("55", StringComparison.Ordinal) && digitos.Length == 12 &&
            (digitos[4] is '7' or '8' or '9'))
            return digitos.Insert(4, "9");

        if (digitos.Length == 10 && (digitos[2] is '7' or '8' or '9'))
            return "55" + digitos[..2] + "9" + digitos[2..];

        if (digitos.StartsWith("55", StringComparison.Ordinal) && digitos.Length >= 12)
            return digitos;

        if (digitos.Length is 10 or 11)
            return "55" + digitos;

        return digitos;
    }

    public static bool TelefonesEquivalentes(string? primeiro, string? segundo)
    {
        var a = NormalizarTelefone(primeiro);
        var b = NormalizarTelefone(segundo);
        if (a.Length == 0 || b.Length == 0)
            return false;

        if (a == b)
            return true;

        var min = Math.Min(11, Math.Min(a.Length, b.Length));
        return min >= 10 && a[^min..] == b[^min..];
    }

    public static bool IdentificadorWhatsAppLegadoEquivaleTelefone(
        string? identificadorSalvo,
        string? telefoneAtual)
    {
        var salvo = NormalizarTelefone(identificadorSalvo);
        var atual = NormalizarTelefone(telefoneAtual);
        if (salvo.Length == 0 || atual.Length == 0)
            return false;
        if (salvo == atual)
            return true;

        // A versão anterior extraía todos os dígitos de um JID antes de remover
        // o sufixo :device. Assim, o número válido ficava como prefixo e o ID do
        // dispositivo era anexado no fim. Só recuperamos esse padrão legado.
        return (salvo.Length > atual.Length && salvo.Length - atual.Length <= 4 &&
                salvo.StartsWith(atual, StringComparison.Ordinal)) ||
               (atual.Length > salvo.Length && atual.Length - salvo.Length <= 4 &&
                atual.StartsWith(salvo, StringComparison.Ordinal));
    }

}
