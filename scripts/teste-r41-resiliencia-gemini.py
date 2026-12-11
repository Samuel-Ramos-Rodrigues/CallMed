from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
client = (root / "src/CallMed.Application/Modules/Assistente/Integracoes/GeminiClient.cs").read_text(encoding="utf-8")
opts = (root / "src/CallMed.Application/Modules/Assistente/Configuration/GeminiOptions.cs").read_text(encoding="utf-8")
contexto = (root / "src/CallMed.Application/Modules/Assistente/Conversa/AgenteClinicaService.Contexto.cs").read_text(encoding="utf-8")
appsettings = (root / "src/CallMed.Web/appsettings.json").read_text(encoding="utf-8")
checks = {
    "modelo principal 3.1 Flash-Lite": '"gemini-3.1-flash-lite"' in opts,
    "fallback 3.5 Flash-Lite": '"gemini-3.5-flash-lite"' in opts,
    "usa chamada REST generateContent": ":generateContent" in client,
    "retry exponencial": "Math.Pow(2, tentativa - 1)" in client,
    "jitter aleatório": "Random.Shared.Next" in client,
    "respeita Retry-After": "response.Headers.RetryAfter" in client,
    "fallback após falha transitória": "GerarComModeloAsync(" in client and "FallbackModel" in client,
    "preserva JSON de ferramentas": "JsonObject request" in client and "JsonContent.Create(request)" in client,
    "function calling AUTO mantido": '["mode"] = "AUTO"' in contexto,
    "logs registram modelo e tentativas": "Modelo={Modelo}" in client and "Tentativa={Tentativa}" in client,
    "timeout interativo comporta retentativas e fallback": '"InteractiveTimeoutSeconds": 85' in appsettings and '"TimeoutSeconds": 25' in appsettings,
    "modelo alternativo configurado no appsettings": '"FallbackModel": "gemini-3.5-flash-lite"' in appsettings,
}
for name, ok in checks.items():
    print(("OK" if ok else "FALHOU") + " - " + name)
if not all(checks.values()):
    raise SystemExit(1)
print(f"Resultado: {sum(checks.values())}/{len(checks)} verificações aprovadas")
