# CallMed R12 — jornada de atendimento e refatoração visual

Base: CallMed R11 completo. A identificação do frontend é `v54.1.6-interface-r12`. O escopo não substitui toda a implementação de domínio nem reescreve todas as views: o layout, os estilos compartilhados e as páginas alteradas constituem a nova camada de interface. Classes antigas que funcionam como contratos de Razor/JavaScript/testes permanecem. A Central original (view, layout e dois CSS) permanece idêntica à R11.

## Matriz da demanda SENAI/SC

| Requisito | Implementação/revisão nesta entrega | Validação necessária |
|---|---|---|
| Agendamento multicanal e confirmação automática | Interface de agendamento e confirmações, canais existentes e navegação de respostas | Fluxo autenticado; entrega real por SMS e WhatsApp com provedores configurados |
| Fila dinâmica | Lista do paciente com ofertas, modalidade e recusa de oferta separada de saída da fila; ordem determinística em empates de prioridade | Cancelamento, oferta concorrente, expiração, recusa, aceite e envio de mensagem com banco e worker reais |
| Check-in digital e triagem | Fluxo existente com pré-cadastro, confirmação de chegada e QR; orientações reorganizadas | Testar pré-cadastro, formulários, convênio/pagamento e atualização de status nos perfis |
| Gestão multiprofissional | Agenda, recepção, painéis de indicadores, salas, profissionais e módulos administrativos | Testar permissões, múltiplas agendas e reservas; confirmar indicadores com dados do piloto |
| Telemedicina | CSS dedicado a sala web, prévia, controles, estado de conexão, etapa de preparação; tema e sala nativa Android atualizados | Testar conexão, TURN/STUN, consentimento, áudio/vídeo, perda de conexão, revogação de acesso e encerramento; build Android |
| LGPD e controle de acesso | Mecanismos existentes de autorização, auditoria, privacidade e proteção de dados mantidos | Auditoria de segurança, revisão dos fluxos de dados, criptografia, retenção, contratos e conformidade; nenhuma certificação ou garantia de conformidade |
| Arquitetura aberta/PEP | Integração existente mantida | Teste com software de prontuário real e revisão dos contratos de interoperabilidade |
| Acessibilidade | Tema escuro/claro, contraste, escala de fonte, foco e controles de toque; navegação por perfil | Testes com leitor de tela, teclado, usuários idosos e contraste de todos os estados; não constitui certificação WCAG |
| CFM e ANS | Controles existentes de acesso à sala e consentimento mantidos | Revisão jurídica/regulatória atualizada e validação clínica; não constitui parecer de conformidade |

## Testes executados

- `tests/browser/check-r12-layout.py`: 60 combinações de HTML representativo dos quatro perfis, três temas/modos e cinco larguras.
- `tests/browser/check-r12-tele.py`: 45 estados representativos de sala, três temas/modos, cinco larguras e três estados. Sem WebRTC real.
- Sintaxe JavaScript (`node --check`) e análise sintática de folhas CSS não centrais.
- Comparação binária dos quatro arquivos da Central contra R11.
- Inventário das views em `R12-validacao.json`.

## Antes de publicar

1. Extraia em uma pasta nova. Não substitua arquivos de produção sem revisão. Use primeiro `callmed-teste.onrender.com`.
2. Mantenha as variáveis de ambiente e credenciais no Render. Os hosts de produção e teste estão autorizados em appsettings; configurações de ambiente podem sobrescrever o valor.
3. Execute `dotnet restore CallMed.sln` e `dotnet build CallMed.sln -c Release` usando o SDK indicado em `global.json`. Execute a suíte de testes do projeto e testes de integração com banco de teste.
4. Percorra as páginas reais dos quatro perfis, especialmente agendamento, confirmação, cancelamento, fila e check-in. Confira o rodapé `CallMed · Interface R12`.
5. Compile e assine um novo APK antes de atualizar o download do site. Os APKs já presentes no projeto são binários anteriores e NÃO contêm as alterações de código-fonte Android R12.
6. Teste uma chamada real com duas contas e dispositivos, incluindo permissões de câmera/microfone, interrupções e saída. Não use dados de pacientes reais em demonstrações e testes.
