#!/usr/bin/env python3
"""Verificações estáticas da seleção direta de horários R38."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
service = (ROOT / "src/CallMed.Application/Modules/Assistente/Conversa/AgenteClinicaService.cs").read_text(encoding="utf-8")
confirm = (ROOT / "src/CallMed.Application/Modules/Assistente/Conversa/AgenteClinicaService.Confirmacao.cs").read_text(encoding="utf-8")
selection = (ROOT / "src/CallMed.Application/Modules/Assistente/Conversa/AgenteClinicaService.SelecaoHorario.cs").read_text(encoding="utf-8")

checks = {
    "captura consultar_horarios_data": '"consultar_horarios_data"' in confirm,
    "timestamp da última disponibilidade": "UltimoResultadoAgendamentoUtc" in service and "UltimoResultadoAgendamentoUtc" in confirm,
    "reconhecimento de hora curta": 'TentarLerHorario(textoUsuario' in selection,
    "extração de opções planas": 'dados["opcoes"]' in selection,
    "extração de horários por data": 'grupo["horarios"]' in selection,
    "extração de próximas datas": 'grupo["datas"]' in selection,
    "desambiguação quando há mais de uma opção": "Encontrei mais de uma opção" in selection,
    "confirmação explícita antes de gravar": "ConfirmarAgendamentoSelecionadoAsync" in service and "EhConfirmacaoDireta" in service,
    "execução pelo backend de agendamento": '_tools.ExecutarAsync(\n            "agendar_consulta"' in selection,
    "opções expiradas não são reutilizadas": "AddMinutes(-15)" in selection,
    "minutos opcionais são anuláveis": "out int? minuto" in selection and "minuto = null;" in selection,
    "comparação de minutos respeita ausência de minutos": "(!minuto.HasValue || m == minuto.Value)" in selection,
}
failed = [name for name, ok in checks.items() if not ok]
for name, ok in checks.items():
    print(("OK" if ok else "FALHOU") + " — " + name)
print(f"Resultado: {len(checks)-len(failed)}/{len(checks)} verificações")
raise SystemExit(1 if failed else 0)
