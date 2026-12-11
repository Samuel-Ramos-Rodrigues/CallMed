#!/usr/bin/env python3
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
VIEW = (ROOT / "src/CallMed.Web/Views/Consulta/Index.cshtml").read_text(encoding="utf-8")
CSS = (ROOT / "src/CallMed.Web/wwwroot/css/refinamento-r23.css").read_text(encoding="utf-8")
HEAD = (ROOT / "src/CallMed.Web/Views/Shared/_DocumentHead.cshtml").read_text(encoding="utf-8")
WORKER = (ROOT / "src/CallMed.Web/wwwroot/service-worker.js").read_text(encoding="utf-8")

checks = {
    "Patient portal has a dedicated no-horizontal-scroll table class": "cm-record-table--patient" in VIEW and "patient-context .cm-record-table--patient" in CSS,
    "Patient table defines proportional columns": "<colgroup>" in VIEW and VIEW.count("<col style=\"width:") >= 17,
    "Actions remain in normal table flow": "position: sticky" not in CSS and "right: 0" not in CSS,
    "No forced 1380px width remains for patient table": "min-width: 1380px" not in CSS,
    "Team table can scroll without sticky overlay": "staff-context .cm-record-table--team" in CSS and "consultations-table-scroll" in VIEW,
    "Vertical nested scrolling is removed": ".consultations-table-scroll" in CSS and "max-height: none" in CSS,
    "Validation and action columns have responsive labels": 'data-label="Validação do convênio"' in VIEW and 'data-label="Ações"' in VIEW,
    "Mobile consultation rows become labeled cards": "@media (max-width: 980px)" in CSS and 'content: attr(data-label)' in CSS,
    "PWA and visual version are updated": "visual-r24" in WORKER and "v54.1.17-visual-r24" in HEAD,
}

for label, passed in checks.items():
    print(f"{'PASS' if passed else 'FAIL'} {label}")
if not all(checks.values()):
    raise SystemExit(1)
print(f"{len(checks)}/{len(checks)} verificações aprovadas")
