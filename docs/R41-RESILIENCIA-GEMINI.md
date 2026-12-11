# R41 — Resiliência da integração Gemini

## Diagnóstico
O painel de uso enviado em 10/12/2026 mostra predominância de HTTP 503 `ServiceUnavailable` para `gemini-3.1-flash-lite`. A documentação oficial do Google descreve 503 como sobrecarga temporária do serviço e recomenda backoff exponencial. O 404 do painel é tratado separadamente, pois indica rota/modelo não encontrado e não deve disparar fallback indiscriminado.

## Alterações
- Mantém `gemini-3.1-flash-lite` como modelo principal.
- Configura `gemini-3.5-flash-lite` como modelo alternativo; ambos suportam Function Calling conforme as páginas oficiais de modelos.
- Continua usando a API REST `generateContent` por `HttpClient` (não usa SDK Google GenAI).
- Repete erros temporários (429, 408 e 5xx) até três vezes no modelo principal, com backoff exponencial, jitter e respeito ao cabeçalho Retry-After.
- Se as tentativas do modelo principal falharem com erro transitório, reenvia a mesma solicitação e as mesmas declarações de ferramentas ao modelo alternativo, até duas tentativas. A IA segue decidindo quando chamar as ferramentas e redigindo as respostas.
- Registra modelo, status HTTP, tentativas, duração e um resumo da resposta de erro; não registra API key.
- Apresenta mensagem de indisponibilidade mais específica ao paciente depois que o modelo principal e o alternativo falharem.

## Variáveis Render
`Gemini__Model=gemini-3.1-flash-lite`
`Gemini__FallbackModel=gemini-3.5-flash-lite`
`Gemini__TimeoutSeconds=90`

`Gemini__ApiKey` permanece a mesma. Não é necessário trocar a chave apenas por causa de HTTP 503.

## Limites de validação
Verificações estáticas e integridade do pacote realizadas. `dotnet publish` precisa ser executado no ambiente com .NET SDK; teste real no Render ainda necessário.
