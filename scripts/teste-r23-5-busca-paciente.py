#!/usr/bin/env python3
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
view = (ROOT / 'src/CallMed.Web/Views/Consulta/_Form.cshtml').read_text(encoding='utf-8')
controller = (ROOT / 'src/CallMed.Web/Controllers/Agenda/ConsultaController.Acoes.cs').read_text(encoding='utf-8')
consulta = (ROOT / 'src/CallMed.Web/Views/Consulta/Index.cshtml').read_text(encoding='utf-8')
jornada = (ROOT / 'src/CallMed.Web/Views/Jornada/Index.cshtml').read_text(encoding='utf-8')
layout = (ROOT / 'src/CallMed.Web/Views/Shared/_Layout.cshtml').read_text(encoding='utf-8')
worker = (ROOT / 'src/CallMed.Web/wwwroot/service-worker.js').read_text(encoding='utf-8')
css = (ROOT / 'src/CallMed.Web/wwwroot/css/refinamento-r23.css').read_text(encoding='utf-8')

checks = {
    'PatientId is bound by a hidden input rather than a long select':
        'name="PacienteId" id="pacienteSelect"' in view and '<select asp-for="PacienteId"' not in view,
    'Staff patient search is present and accessible':
        'id="pacienteBusca"' in view and 'aria-autocomplete="list"' in view and 'role="listbox"' in view,
    'Selected patient can be changed':
        'id="pacienteTrocar"' in view and "patientChange?.addEventListener('click'" in view,
    'Search endpoint is restricted to staff and administrators':
        '[Authorize(Roles = "Funcionario,Admin")]' in controller and 'BuscarPacientes' in controller,
    'Search only returns active patients and is capped at 15':
        'Where(p => p.Ativo)' in controller and '.Take(15)' in controller,
    'Search supports name, CPF, email and phone':
        'p.Nome.ToLower().Contains(nomeBusca)' in controller and 'p.Cpf.Contains(cpfBusca)' in controller and 'p.Telefone.Replace' in controller,
    'Patient details are hydrated when the form is rerendered':
        'ViewBag.PacienteSelecionado' in controller,
    'Insurance lookup still follows the selected PatientId':
        "patient?.addEventListener('change',()=>{loadInsurance();updateSteps();})" in view,
    'Consultas and Jornada pages are distinct and cross-linked':
        'asp-controller="Jornada" asp-action="Index"' in consulta and 'asp-controller="Consulta" asp-action="Index"' in jornada,
    'Mobile navigation labels distinguish Consultas from Jornada':
        '<span>Minhas consultas</span>' in layout and '<span>Minha jornada</span>' in layout,
    'Patient picker styling exists':
        '.cm-patient-picker' in css and '.cm-patient-results' in css and '.cm-patient-selected' in css,
    'PWA cache is bumped for R24':
        'visual-r24' in worker,
}

for label, passed in checks.items():
    print(f"{'PASS' if passed else 'FAIL'} {label}")

if not all(checks.values()):
    raise SystemExit(1)
print(f"{len(checks)}/{len(checks)} verificações aprovadas")
