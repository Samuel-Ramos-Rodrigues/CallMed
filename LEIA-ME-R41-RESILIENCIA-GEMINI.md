CALLMED R41 — RESILIÊNCIA DA IA GEMINI

Base: CallMed R40.

Modelo principal: gemini-3.1-flash-lite.
Modelo alternativo: gemini-3.5-flash-lite.

A integração continua sendo REST via HttpClient. O Gemini continua decidindo quando chamar as ferramentas do CallMed e formulando a resposta ao paciente.

Inclui retentativas exponenciais com jitter e Retry-After para 408, 429 e 5xx, seguido de fallback para o modelo 3.5 Flash-Lite quando as tentativas principais falharem por erro transitório. O payload original, inclusive function declarations e histórico, é enviado ao modelo alternativo.

No Render, mantenha Gemini__ApiKey e configure (ou confirme):
Gemini__Model=gemini-3.1-flash-lite
Gemini__FallbackModel=gemini-3.5-flash-lite
Gemini__TimeoutSeconds=90

O fallback usa a mesma API Key/projeto. O Google lista os dois modelos como estáveis e com suporte a Function Calling. O fallback pode também receber 503 em períodos de sobrecarga; não é garantia de disponibilidade absoluta.

Validação: execute scripts/teste-r41-resiliencia-gemini.py e dotnet publish no ambiente com .NET SDK. Teste no Render ainda é necessário.
