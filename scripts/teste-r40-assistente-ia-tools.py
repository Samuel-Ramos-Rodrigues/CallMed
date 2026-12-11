#!/usr/bin/env python3
"""Verificações estáticas do fluxo Gemini Function Calling da R40."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
def read(rel: str) -> str:
    return (ROOT / rel).read_text(encoding="utf-8")

context = read("src/CallMed.Application/Modules/Assistente/Conversa/AgenteClinicaService.Contexto.cs")
agent = read("src/CallMed.Application/Modules/Assistente/Conversa/AgenteClinicaService.cs")
session = read("src/CallMed.Application/Modules/Assistente/Conversa/AgenteClinicaService.Sessao.cs")
tools = read("src/CallMed.Application/Modules/Assistente/Ferramentas/AgenteToolsService.cs")
medics = read("src/CallMed.Application/Modules/Assistente/Ferramentas/AgenteToolsService.Pacientes.cs")
defs = read("src/CallMed.Application/Modules/Assistente/Ferramentas/AgenteToolDefinitions.cs")
rules = read("src/CallMed.Application/Modules/Assistente/Prompts/AgenteRegrasCanais.cs")
prompt = read("src/CallMed.Application/Modules/Assistente/Prompts/administrativo.pt-BR.md")

checks = {
    "Gemini decide o uso de ferramentas em modo AUTO": '"mode"] = "AUTO"' in context,
    "Temperatura fixa removida para usar o padrão do Gemini 3": '"temperature"]' not in context,
    "Ferramenta listar_medicos declarada com filtros opcionais": 'Funcao("listar_medicos"' in defs and '"especialidade"' in defs and '"nomeMedico"' in defs,
    "Prompt exige consultar profissionais pela ferramenta": "chame" in rules and "listar_medicos" in rules and "Não responda de memória" in rules,
    "Prompt administrativo especifica perguntas sobre médicos": "FERRAMENTA OBRIGATÓRIA" in prompt and "listar_medicos" in prompt,
    "Backend despacha a função para o serviço de profissionais": '"listar_medicos" => await ListarMedicos(Texto(args, "especialidade"), Texto(args, "nomeMedico"), cancellationToken)' in tools,
    "Tool consulta o serviço de domínio e profissionais ativos": "_especialidades.BuscarMedicosAsync" in medics,
    "Resposta da ferramenta volta ao histórico e ao Gemini": 'sessao.Historico.Add(' in agent and '["functionResponse"] = functionResponse' in agent and 'functionResponse' in agent,
    "ID de function call é preservado no function response": 'call["id"]?.GetValue<string?>()' in session and 'functionResponse["id"] = call.Id' in agent,
    "Há logs da ferramenta escolhida pela IA": "Gemini solicitou ferramenta {ToolName}" in agent,
    "Não há interceptação direta de perguntas por palavras-chave": "TentarResponderConsultaProfissionaisAsync" not in agent and not (ROOT / "src/CallMed.Application/Modules/Assistente/Conversa/AgenteClinicaService.ConsultaProfissionais.cs").exists(),
}

failed = [name for name, ok in checks.items() if not ok]
for name, ok in checks.items():
    print(("PASS" if ok else "FAIL") + " - " + name)
print(f"\nResultado: {len(checks)-len(failed)}/{len(checks)} verificações aprovadas")
raise SystemExit(1 if failed else 0)
