using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MKSANCrud.Data;
using MKSANCrud.ViewModels;
using MKSANCrud.Models.Atendimento;
using MKSANCrud.Services.Clinica;
using MKSANCrud.Services.Agendamento;
using MKSANCrud.Services.Usuarios;

namespace MKSANCrud.Controllers;

[Authorize(Roles = "Paciente,Funcionario,Admin")]
public class ListaEsperaController : Controller
{
    private readonly MKSANContext _context;
    private readonly UsuarioVinculoService _vinculos;
    private readonly ListaEsperaService _service;
    private readonly AgendamentoService _agendamento;
    private readonly AuditoriaService _auditoria;
    private readonly SolicitacaoAtendimentoService _solicitacoes;

    public ListaEsperaController(
        MKSANContext context,
        UsuarioVinculoService vinculos,
        ListaEsperaService service,
        AgendamentoService agendamento,
        AuditoriaService auditoria,
        SolicitacaoAtendimentoService solicitacoes)
    {
        _context = context;
        _vinculos = vinculos;
        _service = service;
        _agendamento = agendamento;
        _auditoria = auditoria;
        _solicitacoes = solicitacoes;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var q = _context.ListasEspera
            .AsNoTracking()
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .Include(x => x.Especialidade)
            .AsQueryable();

        if (User.IsInRole("Paciente"))
        {
            var p = await _vinculos.ObterPacienteAsync(User, ct);
            if (p is null) return Forbid();
            q = q.Where(x => x.PacienteId == p.Id);
        }

        var lista = await q
            .OrderByDescending(x => x.Ativa)
            .ThenBy(x => x.CriadoEm)
            .ToListAsync(ct);

        // Somente ofertas abertas e dentro do prazo: não confundir histórico de disponibilidade
        // com vaga ainda reservada para este paciente.
        var ids = lista.Where(x => x.Ativa).Select(x => x.Id).ToArray();
        var agora = DateTime.UtcNow;
        var ofertasAtivas = ids.Length == 0
            ? new List<MKSANCrud.Models.Oferta>()
            : await _context.Ofertas.AsNoTracking()
                .Where(x => ids.Contains(x.ListaEsperaId) && x.Estado == "Aberta" && x.ExpiraEm > agora)
                .OrderByDescending(x => x.CriadoEm)
                .ToListAsync(ct);
        ViewBag.OfertasAtivas = ofertasAtivas.GroupBy(x => x.ListaEsperaId)
            .ToDictionary(x => x.Key, x => x.First());

        return View(lista);
    }

    public async Task<IActionResult> Create(CancellationToken ct) { await PrepararAsync(ct); return View(new ListaEsperaFormViewModel()); }

    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ListaEsperaFormViewModel model, CancellationToken ct)
    {
        int pacienteId;
        if(User.IsInRole("Paciente")) { var p=await _vinculos.ObterPacienteAsync(User,ct); if(p is null) return Forbid(); pacienteId=p.Id; }
        else pacienteId=model.PacienteId.GetValueOrDefault();
        if(pacienteId<=0) ModelState.AddModelError(nameof(model.PacienteId),"Selecione o paciente.");
        // No novo formulário a especialidade orienta a escolha. O pedido persistido
        // continua tendo um único alvo: especialidade OU profissional.
        var medicoId = model.MedicoId;
        var especialidadeId = model.EspecialidadeId;
        if (model.PreferenciaProfissional is not null)
        {
            if (!model.EspecialidadeId.HasValue || !await _context.Especialidades.AsNoTracking()
                    .AnyAsync(e => e.Id == model.EspecialidadeId && e.Ativo && e.Medicos.Any(m => m.Ativo), ct))
                ModelState.AddModelError(nameof(model.EspecialidadeId), "Escolha uma especialidade disponível.");

            if (model.PreferenciaProfissional == "qualquer") medicoId = null;
            else if (model.PreferenciaProfissional == "especifico")
            {
                if (!medicoId.HasValue || !await _context.Medicos.AsNoTracking().AnyAsync(m =>
                        m.Id == medicoId && m.Ativo && m.EspecialidadeId == model.EspecialidadeId, ct))
                    ModelState.AddModelError(nameof(model.MedicoId), "Escolha um profissional desta especialidade.");
                especialidadeId = null;
            }
        }
        else
        {
            // Mantém compatibilidade com integrações e formulários anteriores.
            if (!medicoId.HasValue && !especialidadeId.HasValue)
                ModelState.AddModelError(string.Empty, "Escolha um profissional ou uma especialidade.");
            if (medicoId.HasValue && especialidadeId.HasValue)
                ModelState.AddModelError(string.Empty, "Escolha um profissional específico ou uma especialidade, não os dois.");
        }
        if(!ModelState.IsValid){ await PrepararAsync(ct, model.PacienteId); return View(model); }
        try { var criado = await _service.AdicionarAsync(pacienteId, medicoId, especialidadeId, model.DataPreferida, model.Periodo, model.Observacao, ct); await _auditoria.RegistrarAsync("Criar", "Lista de espera", criado.Id, "Paciente incluído na lista de espera.", ct: ct); TempData["Sucesso"]="Você entrou na lista de espera. A CallMed avisará pelo canal preferido configurado, com alternativas de contingência quando disponíveis, quando surgir uma vaga compatível."; return RedirectToAction(nameof(Index)); }
        catch(InvalidOperationException ex){ ModelState.AddModelError(string.Empty,ex.Message); await PrepararAsync(ct, model.PacienteId); return View(model); }
    }

    [HttpPost][ValidateAntiForgeryToken]
    [Authorize(Roles = "Paciente")]
    public async Task<IActionResult> AceitarVaga(int id, string? returnUrl, CancellationToken ct, string? modalidade = null)
    {
        var paciente = await _vinculos.ObterPacienteAsync(User, ct);
        if (paciente is null) return Forbid();

        var item = await _context.ListasEspera
            .Include(x => x.Especialidade)
            .FirstOrDefaultAsync(x => x.Id == id && x.Ativa && x.PacienteId == paciente.Id, ct);
        if (item is null) return NotFound();
        if (!item.UltimaDisponibilidadeId.HasValue)
        {
            TempData["Erro"] = "Essa lista ainda não possui uma vaga disponível.";
            return RedirectToAction(nameof(Index));
        }

        var vaga = await _context.Disponibilidades.AsNoTracking()
            .Include(x => x.Medico)
            .FirstOrDefaultAsync(x => x.Id == item.UltimaDisponibilidadeId.Value && x.Ativo && x.Data.HasValue, ct);
        if (vaga is null || !vaga.Data.HasValue)
        {
            TempData["Erro"] = "A vaga não está mais disponível. A CallMed continuará procurando outra opção.";
            item.UltimaDisponibilidadeId = null; item.AtualizadoEm = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
            return RedirectToAction(nameof(Index));
        }

        var oferta=await _context.Ofertas.SingleOrDefaultAsync(x=>x.ListaEsperaId==item.Id&&x.Estado=="Aberta"&&x.ExpiraEm>DateTime.UtcNow,ct);
        if(oferta==null){TempData["Erro"]="Oferta expirada. Consulte as ofertas atuais em Acompanhar atendimento.";return RedirectToAction(nameof(Index));}
        if (modalidade is not ("Presencial" or "Online"))
        {
            TempData["Erro"] = "Escolha como deseja ser atendido para aceitar esta vaga.";
            return RedirectToAction(nameof(Index));
        }
        var resultado = await _agendamento.AgendarAsync(
            paciente.Id, vaga.MedicoId, vaga.Data.Value, vaga.Horario,
            $"Agendamento aceito pela lista de espera #{item.Id}.",
            ct: ct, ofertaId: oferta.Id, modalidade: modalidade);

        if (!resultado.Sucesso)
        {
            TempData["Erro"] = resultado.Mensagem;
        }
        else
        {
            item.Ativa = false; item.AtualizadoEm = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);

            if (resultado.Consulta is not null)
            {
                var solicitacao = await _solicitacoes.CriarAsync(
                    CanalAtendimento.Web,
                    paciente.Id,
                    vaga.Medico?.EspecialidadeId ?? item.EspecialidadeId,
                    vaga.MedicoId,
                    vaga.Data.Value,
                    item.Periodo,
                    $"Vaga aceita pela lista de espera #{item.Id}.",
                    ct: ct);
                await _solicitacoes.VincularConsultaAsync(solicitacao.Id, resultado.Consulta.Id, ct);
            }

            await _auditoria.RegistrarAsync("Aceitar vaga", "Lista de espera", item.Id, $"Vaga aceita e convertida na consulta #{resultado.Consulta?.Id}.", ct: ct);
            TempData["Sucesso"] = $"Vaga aceita. Consulta {modalidade.ToLowerInvariant()} agendada.";
        }

        if(!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id, string? returnUrl, CancellationToken ct)
    {
        var item=await _context.ListasEspera.FirstOrDefaultAsync(x=>x.Id==id,ct); if(item is null) return NotFound();
        if(User.IsInRole("Paciente")){ var p=await _vinculos.ObterPacienteAsync(User,ct); if(p is null || item.PacienteId!=p.Id) return Forbid(); }
        item.Ativa = false;
        item.AtualizadoEm = DateTime.UtcNow;
        var ofertasAbertas = await _context.Ofertas.Where(x => x.ListaEsperaId == item.Id && x.Estado == "Aberta").ToListAsync(ct);
        foreach (var oferta in ofertasAbertas) oferta.Estado = "Revogada";
        await _context.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("Cancelar", "Lista de espera", item.Id, "Pedido cancelado e reservas abertas revogadas.", ct: ct); TempData["Sucesso"]="Lista de espera cancelada."; if(!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl); return RedirectToAction(nameof(Index));
    }

    private async Task PrepararAsync(CancellationToken ct, int? pacienteId = null)
    {
        ViewBag.ProfissionaisEspera = await _context.Medicos.AsNoTracking().Include(m=>m.EspecialidadeCadastro)
            .Where(m=>m.Ativo && m.EspecialidadeId.HasValue && m.EspecialidadeCadastro!.Ativo).OrderBy(m=>m.Nome).ToListAsync(ct);
        ViewBag.Especialidades = new SelectList(await _context.Especialidades.AsNoTracking().Where(e=>e.Ativo && e.Medicos.Any(m=>m.Ativo)).OrderBy(e=>e.Nome).ToListAsync(ct),"Id","Nome");
        if(!User.IsInRole("Paciente") && pacienteId.HasValue)
        {
            var paciente = await _context.Pacientes.AsNoTracking()
                .Where(p => p.Id == pacienteId.Value && p.Ativo)
                .Select(p => new { p.Nome, p.Telefone, p.Email })
                .FirstOrDefaultAsync(ct);
            ViewBag.PacientePickerNome = paciente?.Nome;
            ViewBag.PacientePickerDetalhes = paciente is null ? null : string.Join(" · ", new[] { paciente.Telefone, paciente.Email }.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
    }
}
