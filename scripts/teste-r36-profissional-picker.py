#!/usr/bin/env python3
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
view = (ROOT / "src/CallMed.Web/Views/Disponibilidade/Create.cshtml").read_text()
controller = (ROOT / "src/CallMed.Web/Controllers/Agenda/DisponibilidadeController.cs").read_text()
partial = (ROOT / "src/CallMed.Web/Views/Shared/_ProfissionalPicker.cshtml").read_text()
js = (ROOT / "src/CallMed.Web/wwwroot/js/shared/profissional-picker.js").read_text()
layout = (ROOT / "src/CallMed.Web/Views/Shared/_Layout.cshtml").read_text()
sw = (ROOT / "src/CallMed.Web/wwwroot/service-worker.js").read_text()
css = (ROOT / "src/CallMed.Web/wwwroot/css/refinamento-r23.css").read_text()

checks = {
    "Nova exceção usa o componente pesquisável": "_ProfissionalPicker" in view and '<select asp-for="MedicoId"' not in view,
    "Campo mantém o contrato MedicoId": 'name="@fieldName"' in partial and 'FieldName' in view,
    "Endpoint BuscarProfissionais existe": "BuscarProfissionais(string? termo" in controller,
    "Endpoint restringe a profissionais ativos": ".Where(m => m.Ativo)" in controller,
    "Endpoint limita a 15 resultados": ".Take(15)" in controller,
    "Busca por nome, especialidade e registros": all(x in controller for x in ["m.Nome.ToLower().Contains", "m.Especialidade.ToLower().Contains", "m.Crm", "m.Crp", "m.RegistroNumero"]),
    "Seleção é restaurada após erro de validação": "CarregarProfissionalSelecionado(model.MedicoId, ct)" in controller,
    "Campo oculto envia o ID selecionado": 'name="@fieldName"' in partial and "data-professional-value" in partial,
    "Combobox e lista de resultados são acessíveis": all(x in partial for x in ['role="combobox"', 'role="listbox"', "aria-expanded"]),
    "Pesquisa tem debounce e ignora resposta antiga": "setTimeout(runSearch, 250)" in js and "current !== sequence" in js,
    "Envio é bloqueado sem profissional obrigatório": "root.dataset.required === 'true' && !value.value" in js,
    "JavaScript está incluído no layout": "profissional-picker.js" in layout,
    "PWA registra o novo script e invalida cache": "professional-picker-r36" in sw and "/js/shared/profissional-picker.js" in sw,
    "CSS possui chaves balanceadas": css.count("{") == css.count("}"),
}

for label, ok in checks.items():
    print(("OK" if ok else "FALHOU") + " — " + label)

print(f"Resultado: {sum(checks.values())}/{len(checks)} verificações")
if not all(checks.values()):
    raise SystemExit(1)
