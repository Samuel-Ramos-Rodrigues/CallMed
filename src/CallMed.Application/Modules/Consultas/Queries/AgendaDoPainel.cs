using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MKSANCrud.Data;
using MKSANCrud.Models;

namespace MKSANCrud.Services.Clinica;

public static class AgendaDoPainel
{
    public static DateTime? Inicio(Consulta consulta) =>
        TimeOnly.TryParse(consulta.Horario, CultureInfo.InvariantCulture, out var hora)
            ? consulta.Data.Date.Add(hora.ToTimeSpan()) : null;

    // Usa o horário local da clínica e mantém apenas consultas ainda em andamento ou por começar.
    public static async Task<List<Consulta>> ProximasDoDiaAsync(MKSANContext db,
        IQueryable<Consulta> consultas, DateTime agora, CancellationToken ct)
    {
        var inicioDia = agora.Date;
        var fimDia = inicioDia.AddDays(1);
        var agendadas = consultas.Where(c => c.Data >= inicioDia && c.Data < fimDia &&
            (c.Status == ConsultaStatus.Pendente || c.Status == ConsultaStatus.Confirmada ||
             c.Status == ConsultaStatus.Remarcada));

        var registros = await agendadas
            .Select(c => new
            {
                Consulta = c,
                Duracao = db.Jornadas.Where(j => j.ConsultaId == c.Id)
                    .Select(j => (int?)j.Duracao).FirstOrDefault() ?? c.DuracaoMinutos
            })
            .ToListAsync(ct);

        return registros
            .Select(x => new { x.Consulta, Inicio = Inicio(x.Consulta), x.Duracao })
            .Where(x => x.Inicio.HasValue &&
                x.Inicio.Value.AddMinutes(Math.Max(1, x.Duracao)) > agora)
            .OrderBy(x => x.Inicio)
            .ThenBy(x => x.Consulta.Id)
            .Select(x => x.Consulta)
            .ToList();
    }

    public static async Task<List<Consulta>> ProximasAsync(MKSANContext db,
        IQueryable<Consulta> consultas, DateTime agora, int limite, CancellationToken ct)
    {
        var abertas = consultas.Where(c => c.Status == ConsultaStatus.Pendente ||
            c.Status == ConsultaStatus.Confirmada || c.Status == ConsultaStatus.Remarcada);
        var ontem = agora.Date.AddDays(-1);
        var amanha = agora.Date.AddDays(1);
        var recentes = await abertas.Where(c => c.Data >= ontem && c.Data < amanha)
            .Select(c => new { Consulta = c, Duracao = db.Jornadas.Where(j => j.ConsultaId == c.Id)
                .Select(j => (int?)j.Duracao).FirstOrDefault() ?? c.DuracaoMinutos })
            .ToListAsync(ct);
        var proximas = recentes.Select(c => new { c.Consulta, Inicio = Inicio(c.Consulta), c.Duracao })
            .Where(c => c.Inicio.HasValue && c.Inicio.Value.AddMinutes(Math.Max(1, c.Duracao)) > agora)
            .OrderBy(c => c.Inicio).ThenBy(c => c.Consulta.Id)
            .Take(limite).Select(c => c.Consulta).ToList();
        if (proximas.Count < limite)
        {
            var futuras = await abertas.Where(c => c.Data >= amanha).OrderBy(c => c.Data)
                .ThenBy(c => c.Horario).ThenBy(c => c.Id).Take(limite - proximas.Count).ToListAsync(ct);
            proximas.AddRange(futuras);
        }
        return proximas;
    }
}
