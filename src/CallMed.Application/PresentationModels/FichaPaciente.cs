using Microsoft.EntityFrameworkCore;
using MKSANCrud.Models;

namespace MKSANCrud.ViewModels;

public static class Paginacao
{
    public const int PorPagina = 10;
    public static int Paginas(int total) => total <= 0 ? 1 : 1 + (total - 1) / PorPagina;
}

public sealed record PaginaFicha<T>(IReadOnlyList<T> Itens, int Numero, int Total)
{
    public static async Task<PaginaFicha<T>> CarregarAsync(IOrderedQueryable<T> consulta, int pagina, CancellationToken ct)
    {
        var total = await consulta.CountAsync(ct);
        pagina = Math.Clamp(pagina, 1, Paginacao.Paginas(total));
        var itens = await consulta.Skip((pagina - 1) * Paginacao.PorPagina).Take(Paginacao.PorPagina).ToListAsync(ct);
        return new(itens, pagina, total);
    }
}

public sealed record FichaPaciente(Paciente Paciente, PaginaFicha<Consulta> Consultas,
    PaginaFicha<SolicitacaoAtendimento> Solicitacoes, PaginaFicha<ListaEspera> Espera);
