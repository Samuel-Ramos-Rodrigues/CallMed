# R32 — Link direto para ofertas da lista de espera

## Problema observado
A notificação apontava para `/Jornada#ofertas`. A rota `/Jornada` está protegida por autenticação e o fragmento `#ofertas` apenas posiciona a página depois que ela carrega; ele não identifica a vaga. Em navegador embutido do RCS, o paciente podia não ter uma sessão CallMed ativa, e não existia um destino direto para a oferta específica.

## Correção
- Nova rota pública `GET /oferta-encaixe/{id:guid}` que apresenta somente data, horário, profissional e prazo da oferta. O GUID aleatório funciona como link de capacidade enviado ao contato do paciente; não são expostos nome, CPF ou outros dados pessoais.
- `POST /oferta-encaixe/{id:guid}` com antiforgery para aceitar ou recusar explicitamente. Aceitar exige escolher modalidade Presencial ou Online.
- O servidor valida novamente estado, prazo e disponibilidade no serviço de agendamento. Abrir a página por GET não modifica a oferta.
- Nova notificação aponta diretamente para a oferta e tem texto curto para reduzir a chance de fragmentação em SMS. A chave idempotente existente `encaixe:{id}` foi mantida para reduzir envios duplicados em reprocessamentos.

## Limitações de homologação
Foi feita inspeção estática do caminho gerado, das rotas, da autorização anônima pontual, da validação antiforgery e da validação de prazo. Não foi possível executar compilação .NET nem teste real no Render/RCS neste ambiente. As mensagens antigas já enviadas não são reescritas; somente novas ofertas recebem o novo endereço.
