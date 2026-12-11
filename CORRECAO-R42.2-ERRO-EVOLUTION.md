# CallMed R42.2 — correção de diagnóstico do WhatsApp Evolution

## O que foi alterado

- Envio de texto somente no formato `number` + `text` no nível principal, compatível com a validação usada pela Evolution API 2.3.7.
- Removido o fallback automático para `textMessage.text` em HTTP 400/422. Esse fallback era incompatível com a validação atual e mascarava a primeira resposta de erro.
- Diagnóstico HTTP 400/422 melhorado para classificar erros de destinatário, número, instância e campo de texto sem exibir telefone, conteúdo da mensagem ou chave de API.
- Leitura das mensagens de erro aninhadas na estrutura JSON usada pela Evolution.
- Removida a variável/localidade duplicada que causou o erro de compilação CS0136 na versão R42.1 anterior; os nomes locais agora são distintos.
- Atualizados `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.InMemory` e a referência explícita `Microsoft.Bcl.Cryptography` para 10.0.16.

## Validação e limites

- ZIP e estrutura do projeto foram verificados.
- Foram feitas verificações estáticas do arquivo C# e das versões de pacotes.
- `dotnet publish` não foi executado neste ambiente porque o SDK .NET não está instalado. A compilação precisa ser confirmada no Render.
- HTTP 400 só poderá ser identificado definitivamente com a mensagem JSON original emitida pela instância Evolution; esta versão agora classifica causas comuns e evita mascarar o erro com uma segunda tentativa.

## Deploy

Extraia todo o conteúdo mantendo `Dockerfile`, `global.json`, `src/` e `tests/` na raiz do repositório conectado ao Render. Não envie apenas a pasta `src`.
