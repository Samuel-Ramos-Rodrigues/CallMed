#!/usr/bin/env python3
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WEB = ROOT / "src/CallMed.Web"
APP = ROOT / "src/CallMed.Application"
controller = (WEB / "Controllers/Paineis/FuncionarioPainelController.cs").read_text(encoding="utf-8")
view = (WEB / "Views/FuncionarioPainel/Index.cshtml").read_text(encoding="utf-8")
model = (APP / "PresentationModels/Paineis/FuncionarioPainelViewModel.cs").read_text(encoding="utf-8")
query = (APP / "Modules/Consultas/Queries/AgendaDoPainel.cs").read_text(encoding="utf-8")
css = (WEB / "wwwroot/css/refinamento-r25.css").read_text(encoding="utf-8")
head = (WEB / "Views/Shared/_DocumentHead.cshtml").read_text(encoding="utf-8")
worker = (WEB / "wwwroot/service-worker.js").read_text(encoding="utf-8")
checks = {
    "Painel da recepção carrega uma lista exclusiva do dia": "AgendaDoPainel.ProximasDoDiaAsync" in controller and "ProximasConsultasHoje" in controller,
    "View model separa a agenda diária das próximas consultas gerais": "ProximasConsultasHoje" in model,
    "Consulta diária usa o relógio da clínica e o dia local da clínica": "var agora = _clock.Agora" in controller and "var inicioDia = agora.Date" in query and "x.Inicio.Value.AddMinutes(Math.Max(1, x.Duracao)) > agora" in query,
    "Consulta diária considera somente pendentes, confirmadas ou remarcadas": all(x in query for x in ["ConsultaStatus.Pendente", "ConsultaStatus.Confirmada", "ConsultaStatus.Remarcada"]),
    "Recepção apresenta horário, paciente, profissional e situação sem expor telefone": all(x in view for x in ["r25-agenda-time", "r25-agenda-patient", "r25-agenda-professional", "r25-agenda-status"]) and "c.Paciente?.Telefone" not in view,
    "Agenda diária aparece antes dos atalhos operacionais": view.index("r25-today-agenda") < view.index("r11-reception-desk role-reception-workspace"),
    "A recepção possui acesso para abrir a consulta e agenda completa": all(x in view for x in ['asp-controller="Jornada" asp-action="Consulta"', 'asp-controller="Agenda" asp-action="Index"']),
    "Texto do painel usa linguagem direta e não destaca IA": "Equipe + assistente IA" not in view and "Mensagens recebidas" in view and "Confira os horários, as confirmações" in view,
    "R25 CSS remove fundo radial, grafismos e sombras exageradas": "background-image: none" in css and "portal-hero:not(.patient-hero)::after" in css and "box-shadow: none" in css,
    "R25 mantém os modos de redução de movimento": "prefers-reduced-motion: reduce" in css,
    "Fonte decorativa antiga não é mais baixada à toa": "/fonts/Manrope.ttf" not in head and "'/fonts/Manrope.ttf'" not in worker,
    "Há cenário de regressão para ordenar consultas do dia": "Recepção lista apenas consultas restantes do dia" in (ROOT / "tests/CallMed.Checks/Jornada/SalasChecks.cs").read_text(encoding="utf-8"),
    "R25 stylesheet é carregado depois do R24": head.index("refinamento-r24.css") < head.index("refinamento-r25.css"),
    "Versão visual e cache PWA foram atualizados": "v54.1.17-visual-r25" in head and "callmed-static-v54117-visual-r25" in worker,
    "Service worker pré-carrega o CSS R25": "'/css/refinamento-r25.css'" in worker,
}
for label, passed in checks.items():
    print(f"{'PASS' if passed else 'FAIL'} {label}")
if not all(checks.values()):
    raise SystemExit(1)
print(f"{sum(checks.values())}/{len(checks)} verificações aprovadas")
