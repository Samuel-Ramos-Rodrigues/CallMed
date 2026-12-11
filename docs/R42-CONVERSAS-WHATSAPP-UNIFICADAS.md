# R42 — Conversas WhatsApp unificadas

## Objetivo
Evitar que o mesmo paciente apareça em várias conversas WhatsApp por diferenças de formato no identificador recebido pela Evolution API ou por históricos duplicados criados anteriormente.

## Alterações
- Normaliza JIDs com sufixo de dispositivo (`numero:dispositivo@s.whatsapp.net`) removendo a parte `:dispositivo` antes de comparar e persistir o telefone.
- Mantém LIDs (`@lid`) como identificadores opacos quando não há um telefone público/PN disponível; não transforma esses valores em números de telefone falsos.
- Resolve o paciente pelo telefone normalizado e reutiliza conversas WhatsApp já vinculadas ao mesmo `PacienteId`.
- Procura conversas antigas sem vínculo que tenham sido gravadas com até quatro dígitos extras no final do número pela falha histórica de parsing de JID.
- Consolida conversas duplicadas do mesmo paciente e canal WhatsApp, preservando mensagens, avaliações, solicitações de atendimento e estado de responsável.
- Deduplica mensagens repetidas pelo `MensagemExternaId` antes de mover o histórico.
- Preserva o modo humano e o responsável quando alguma conversa consolidada já estava sob atendimento da equipe.
- Não mistura WhatsApp com Site, SMS ou e-mail.
- Não consolida conversas que estejam com lease ativo de processamento da IA; nesse caso, usa a conversa em processamento (ou a conversa humana, quando existir) e deixa a consolidação para a próxima entrada após a liberação do lease.
- Não mescla conversas quando identifica conflito entre `PacienteId` distintos; esse caso continua exigindo revisão da equipe.

## Dados preservados
As mensagens mantêm seus IDs, timestamps, IDs externos e conteúdo. Avaliações e solicitações são reatribuídas à conversa principal. Leases das conversas duplicadas são removidos após a migração dos registros associados. Não há alteração de schema nem migração SQL.

## Testes adicionados
O conjunto `CallMed.Checks` ganhou verificações para:
- Normalização de JIDs com sufixo de dispositivo.
- Tratamento opaco de LIDs.
- Reconciliação de identificadores legados.
- Consolidação de duas conversas WhatsApp do mesmo paciente.
- Preservação do responsável humano.
- Deduplicação de eventos externos repetidos.
- Preservação das conversas do Site e de registros de avaliação/solicitação.

## Validação pendente
O SDK .NET 10 não está instalado neste ambiente. Execute no ambiente de desenvolvimento ou CI:

```bash
dotnet run --project tests/CallMed.Checks/CallMed.Checks.csproj

dotnet publish src/CallMed.Web/CallMed.Web.csproj -c Release
```

Depois do deploy no Render, envie duas mensagens do mesmo número pelo WhatsApp e confirme que elas aparecem na mesma conversa. Se houver duas conversas históricas, a próxima mensagem recebida dispara a consolidação segura, desde que não exista processamento ativo ou conflito de cadastro.
