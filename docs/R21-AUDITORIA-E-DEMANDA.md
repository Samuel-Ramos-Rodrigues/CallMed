# CallMed R21 — Refinamento e coerência funcional

Base: ZIP R20 fornecido pelo usuário. Mantém Razor, .NET 10, PostgreSQL e Android, a identidade visual existente e a organização dos quatro perfis. Não migra para React nem substitui o frontend.

## Alterações prioritárias

- Reserva do horário e confirmação de comparecimento independentes. Remarcar grava o novo horário com estado Confirmada, reinicia presença, preparação, lembretes e consentimento da Jornada, e oferece o horário anterior à fila após o commit. Registros legados Remarcada continuam válidos como agendados e deixam de exigir confirmação da recepção. Não há migração destrutiva dos dados antigos.
- Confirmações da equipe restringem-se às reservas pendentes e solicitações em aberto. Confirmação administrativa não registra intenção de comparecimento do paciente. A Jornada, detalhes, aplicativo e assistente distinguem presença de reserva. A lista de ofertas no sino só considera reservas abertas, válidas e correspondentes à vaga.
- Jornada/Consulta: componentes compactos, estados visuais das etapas, cabeçalho para sessão normal, próximo passo legível e distinção entre check-in futuro e expirado. A sessão clínica temporária mantém o foco e não ganha a bolha da IA.
- Lembretes: janela de recuperação até 24h/2h antes, inclusive para agendamentos recentes e recuperação de indisponibilidade do worker; continuam dependentes dos provedores de comunicação.
- Interface compartilhada: confirmação/notificações, menus, acessibilidade, disponibilidade, avaliações, aplicativo, telas de jornada, navegação e formulários. Cadastro com visibilidade correta das etapas e dos campos de convênio; reaproveita o JS existente. Cache PWA atualizado.

## Mapeamento por perfil (áreas verificadas no inventário, correções direcionadas)

| Perfil | Áreas e fluxos | Pontos da revisão |
|---|---|---|
| Paciente | Início, consulta/criação/detalhe/remarcação, Jornada, fila, check-in, teleconsulta, conta, exames, privacidade, login/cadastro e Android | autonomia, presença, etapas, ofertas, ações e dados próprios |
| Médico/psicólogo | Painel, agenda, disponibilidades, Jornada, teleconsulta, exames, formulários e registros clínicos | acesso ao profissional vinculado, início e conclusão, bloqueios de agenda e estados |
| Atendente | Painel, solicitações, pendências, Central, consulta/equipe, agenda, fila, cadastro de pacientes, salas, check-in | sem aprovação redundante, exceções, status, validação de chegada, convênio e notificações |
| Administrador | Painel, organização, cadastros, acessos, relatórios, auditoria, integrações, convênios, salas, avaliações, piloto e privacidade | navegação, controles compartilhados, métricas, configuração e restrições |

O inventário CSV lista todos os arquivos Razor, incluindo parciais e Identity. A análise de referências é abrangente; não equivale a executar todas as combinações de dados, permissões e ações no navegador. A lista acima não certifica cada operação desses módulos.

## Aderência à demanda SENAI

| Requisito | Evidência / situação |
|---|---|
| Agendamento e remarcação 24/7 | Implementação web/Android, verificação de conflito, bloqueios e confirmação de reserva automática; validação real concorrente pendente |
| Confirmações ativas e lembretes WhatsApp/SMS | Worker, links seguros, escolha de canal, contingência e envio implementados; configuração e entrega reais pendentes |
| Cancelamento e fila dinâmica | Encaixe após cancelamento/remarcação, prioridade, reserva temporária, expiração e aceite; teste real com banco/worker pendente |
| Pré-cadastro, check-in, triagem | Jornada e formulários clínicos protegidos implementados; validação de fluxos completos pendente |
| Múltiplos profissionais, salas e teleconsulta | Agenda, salas, modalidade, autorização e atendimento online existentes; conexão real com dois clientes pendente |
| Integração PEP | Existem serviços e contratos de integração clínica/FHIR; não equivale a homologação com prontuários comerciais |
| Segurança e LGPD | Há controle de acesso e mecanismos de proteção clínica; não é certificação de LGPD, criptografia de ponta a ponta de todos os dados nem auditoria independente de segurança |
| Acessibilidade | Tema, contraste, fonte, simplificação e ajustes de componentes; avaliação WCAG completa, teclado e leitor de tela pendentes |
| CFM/ANS | Fluxos de registro profissional, consentimento e elegibilidade existentes; conformidade normativa e profissional requer revisão específica/homologação |

## Evidências e limitações

- `python scripts/auditar-views-callmed.py`: 118 arquivos Razor, 51 controllers, 481 referências MVC e 53 recursos estáticos, zero referências ausentes no conjunto estático.
- `python scripts/check-css.py`: OK (arquivos, ordem, cache e seletores atuais).
- `python scripts/check-architecture.py`: zero problemas estruturais detectados após atualização do contrato de CSS.
- `python scripts/check-flows-v54-1-4.py`: 21 contratos estáticos passaram, adaptados ao R20/R21.
- `python scripts/validar-demanda-senai.py`: 14 verificações estáticas e verificação de chaves de assinatura passaram; não é homologação da demanda.
- `python scripts/auditar-ux-paginas.py`: 132 formulários, 16 tabelas, 9 imagens, zero críticos; 17 ocorrências (15 informativas e 2 para revisão, principalmente IDs condicionais e estilos dinâmicos). Consulte JSON.
- `python tests/ui-representative/test_r21.py`: 64 cenários em Chromium usando HTML representativo e CSS do projeto; não renderiza views Razor através do servidor. Inclui quatro perfis, larguras 320/390/768/1440, tema claro/escuro/alto contraste e componentes de cadastro/confirmação.
- SDK .NET 10 indisponível no ambiente; build, testes C#, PostgreSQL, execução E2E autenticada, entrega por canais reais e compilação Android não executados. Testes históricos não adaptados ainda podem referenciar CSS antigo. Não foi executada análise de dependências vulneráveis (o script requer relatório do SDK).

## Validação local antes de publicar

Na raiz, com SDK 10.0.401 compatível: `dotnet restore CallMed.sln`, `dotnet build CallMed.sln -c Release`, `dotnet run --project tests/CallMed.Checks` (consulte a documentação de testes para dependências/variáveis). Use ambiente de teste com PostgreSQL, contas dos quatro perfis e worker ativo. Confira os fluxos de agendar, remarcar, cancelar, aceitar/recusar oferta, expirar oferta, confirmar presença, pré-cadastro, check-in, chegada, vídeo, conclusão, auditoria, permissões cruzadas e notificações reais antes do deploy. Não usar dados clínicos reais em testes.
