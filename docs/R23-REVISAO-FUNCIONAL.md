# R23 — Revisão de funções e microfunções

Base: R22. Mantidos Razor, serviços .NET, API, banco, app e identidade visual. Não há migração ou alteração de esquema de banco nesta revisão. O comprovante é um documento de agendamento, não uma declaração de comparecimento nem recibo financeiro.

## Achados tratados

| Área | Achado | Alteração | Evidência |
|---|---|---|---|
| Consulta/Details | `window.print()` imprimia interface inteira; estilos de jornada restritos a `screen` | Partial exclusivo de impressão, dados mínimos, A4, contraste preto, sem ações, observações ou informações financeiras | Teste Chromium e extração do PDF sintético |
| Consulta/Details | Rótulos e dados encostados; cartões sem grade | Espaçamento e grid responsivo | Teste de overflow com CSS real |
| Consulta/Details | Ações de realização/ausência apareciam antes do horário do dia | Checagem da hora clínica; confirmação antes de concluir | Revisão estática; backend pendente |
| AgendamentoService | Realizar e Ausente não usavam o lock de jornada das demais transições | Mesmo lock transacional no PostgreSQL, proteção contra marcar ausência/realização administrativa durante atendimento ativo | Revisão estática; concorrência a testar em PostgreSQL |
| Consulta/Remarcar | O horário atual aparecia pré-selecionado, permitindo POST inútil | Seleção explícita e exclusão do horário atual; validação do servidor já o rejeita | Revisão estática |
| Agenda/Relatórios | Relatório mensal não incluía remarcações legadas nas reservas confirmadas | Inclusão em Confirmadas, consistente com a listagem de consultas; não equivale a presença | Revisão estática |
| Consultas da equipe | Resumo, filtros, tabela, mais ações e paginação sem seletores específicos | Composição responsiva e rolagem limitada à tabela | Revisão estática |
| Solicitações/Detalhes | Etapas e cartão pós-agendamento sem regras específicas | Estilo e separação visual das ações e etapas | Revisão estática |
| Atendimento/Nova | Assunto permanecia ativo para canais não e-mail; opção inicial tinha valor 0 válido para required | Ocultar/desabilitar assunto quando não aplicável; opção vazia | Teste JS Chromium com opções sintéticas |
| Datas compostas | Dia inicial ressurgia após mês incompatível | Não restaurar seleção antiga após invalidar data | Teste JS Chromium |
| Sino e menu móvel | Estado/relacionamento ARIA incompleto | aria-controls e aria-expanded | Revisão estática |
| Convênio | Data de auditoria convertida pelo fuso do servidor em vez do relógio clínico | ConverterUtc do IClinicaClock | Revisão estática |
| PWA | Nova folha precisa integrar ordem e cache | Versão R23, manifest de assets e verificadores estruturais | Scripts estáticos |

## Inventário integral de superfície

Os arquivos CSV registram cada elemento de interação, views públicas e autenticadas, classes candidatas sem seletor literal, hooks e métodos públicos candidatos. Incluem código e linha para auditoria. Regex pode truncar atributos com expressões Razor complexas; não resolve permissões, branches, ações herdadas nem controles montados em tempo de execução. Classe sem seletor direto pode ser intencional, herdada, manipulada por JS ou parte de expressão, portanto não é automaticamente defeito. Os 286 candidatos ainda não foram todos verificados visualmente em execução. Não se declara homologação integral.

## Matriz para execução autenticada antes do deploy

| Área | Perfis | Cenários obrigatórios | Estado R23 |
|---|---|---|---|
| Público, identidade, privacidade | Público/todos | Home, navegação, login por portal, cadastro em etapas, recuperação, expiração, logout, PWA/APK, termos, retorno de links | Layout público 45 verificações estáticas no Chromium; autenticação pendente |
| Agenda e consulta | Paciente, recepção, admin, profissional nas rotas próprias | Escolher especialidade/profissional/data/horário; conflito; remarcação; cancelamento; confirmação separada de presença; impressão; voltar; filtros; vazio; paginação; concorrência | Correções dirigidas; integração pendente |
| Jornada, check-in e triagem | Paciente, profissional, recepção, admin | Antes/durante/depois da janela; menor/responsável; modalidade; autorização; pagamento; chegada; check-in; iniciar/finalizar; status em tempo real | Contratos estáticos e revisão prévia R21; execução pendente |
| Lista de espera | Paciente, recepção, admin | Prioridade, oferta, expiração, aceitar/rejeitar, vaga liberada por remarcação e cancelamento, concorrência, reprocessamento, notificações | Contratos estáticos; PostgreSQL e envio real pendentes |
| Central e IA | Paciente, recepção, admin | Busca, abertura, canais, envio/recepção, anexos, rascunho, aprovação, devolver à IA, indicador, erros e retry, encerrar/reabrir, bolha | Sintaxe JS verificada, parte do formulário testada; integração pendente |
| Confirmações | Paciente, recepção, admin | Sino, contagem, abrir/fechar, atalhos, retorno, expiração e confirmação após remarcação | Revisão estática; teste autenticado pendente |
| Profissionais | Médico/psicólogo | Agenda, disponibilidade, bloqueio, atendimento, documentos, histórico, teleconsulta, salas, chaves, formulários cifrados | Inventário; teste autenticado e de privacidade pendente |
| Recepção | Atendente, admin | Paciente, prontidão, salas, check-in, convênio, solicitações, abrir/editar/confirmar/encerrar, encaminhar, filtros e permissões | Inventário, correções de consultas/solicitações; teste autenticado pendente |
| Gestão | Admin, recepção conforme permissão | Usuários, profissionais, especialidades, cadastros, relatório, operação, indicadores, auditoria, integrações, avaliações, configurações | Inventário; homologação pendente |
| Documentos | Perfis autorizados | Histórico de exames, uploads/downloads, comprovante, impressão, FHIR, registros clínicos, escopo reservado, exportações | Comprovante testado em fixture; demais operações pendentes |
| Conta e acessibilidade | Todos | Avatar, preferências, teclado, Ctrl+K, escape, contraste, texto maior, simplificado, leitura, dados pessoais, validação, senha | Inventário, regressões públicas e datas; testes reais pendentes |
| Erros e segurança | Todos | CSRF, IDs de terceiros, funções de outro perfil, sessão expirada, falhas de rede, duplo envio, erros de banco, auditoria, vazamento em cache/print | Revisão estática parcial; sem pentest ou auditoria LGPD |
| Integrações e app | Perfis autorizados | WhatsApp Evolution, SMS, Gmail/Brevo, worker, APK assinado, câmera/microfone, FHIR, rede real | Não homologado; não houve alteração ou recompilação do APK |

## Resultados

- 119 arquivos Razor, 51 controllers, 481 referências MVC e 55 recursos estáticos: 0 referências ausentes no verificador estático.
- 1269 elementos de markup interativo, 290 métodos públicos candidatos, 128 hooks `data-*`, 30 arquivos JS verificados pelo Node (incluindo service worker), sem erro de sintaxe.
- 60 verificações no Chromium de impressão, detalhes, datas e canal de atendimento; 45 regressões públicas, todas aprovadas. São verificações, não 105 fluxos fim a fim. O comprovante foi gerado com dados sintéticos em tema claro/escuro; inspecionado PDF em uma página.
- 14 contratos estáticos da demanda SENAI; arquitetura e CSS sem falhas reportadas.
- Não há SDK .NET neste ambiente. Não foram executados build, suíte C#, PostgreSQL, testes de navegação autenticada, auditoria de vulnerabilidades de dependências, chamadas de provedores ou homologação regulatória. A nova transação de conclusão/ausência precisa especialmente de testes concorrentes.

## Reproduzir

Na raiz, com Python e Node, execute `python scripts/auditoria-r23.py`, `python scripts/auditar-views-callmed.py`, `python scripts/check-architecture.py`, `python scripts/check-css.py` e `python scripts/validar-demanda-senai.py`. Para Chromium: instale Playwright, PyMuPDF e Chromium, execute `python scripts/teste-microfuncoes-r23.py` e `python scripts/teste-layout-publico-r22.py`. O teste busca Chromium instalado no PATH; a imagem de inspeção usa /tmp no ambiente Linux.

No ambiente .NET compatível com `global.json`, restaure/compile a solução e execute as suítes conforme `tests/README.md`, com banco de testes isolado. Execute o navegador autenticado para cada perfil e percorra a matriz, registrando estado anterior/posterior e falhas. Não usar dados reais de saúde nos testes. Não publicar presumindo que os testes estáticos substituem essa etapa.

## Correção visual R23.1

Após a revisão funcional, foram corrigidos três pontos visuais identificados em capturas da tela de consultas:

- A ação destrutiva **Cancelar** agora mantém o texto branco sobre o fundo vermelho, sem herdar a cor do estilo genérico `.danger`.
- A tabela de consultas preserva a largura mínima das colunas e não quebra nomes, datas, horários, situações ou rótulos de ação no meio das palavras. Em janelas menores, a rolagem horizontal permanece restrita ao contêiner da tabela.
- O logotipo do botão flutuante do assistente recebe dimensões e alinhamento explícitos para permanecer centralizado dentro do botão.

A versão da interface e o nome do cache estático do service worker foram atualizados para `v54.1.11-refinamento-r23.1` / `callmed-static-v54111-refinamento-r231`, garantindo a substituição dos estilos antigos após a atualização do PWA.

Validação desta correção: revisão estática dos seletores, da ordem de carregamento do CSS e dos pontos de cache. O build .NET e a suíte Chromium autenticada não foram executados neste ambiente porque o SDK .NET e o pacote Playwright não estão disponíveis.
