
## R36 — seletor de profissional pesquisável

Na tela **Agenda → Nova exceção**, o campo Profissional agora oferece pesquisa por nome, especialidade e registro, retornando até 15 profissionais ativos. O formulário mantém o contrato `MedicoId` e restaura a seleção quando precisa mostrar erros de validação. Consulte [as notas da R36](docs/R36-SELECT-PROFISSIONAL.md).

## Busca padronizada de pacientes R33

A R33 introduz um seletor compartilhado com busca remota por nome, CPF, telefone ou e-mail nas telas operacionais que ainda usavam listas extensas. A pesquisa retorna até 15 cadastros ativos, mantém a seleção no reenvio do formulário e evita carregar o cadastro completo no HTML. Consulte [as notas da R33](docs/R33-BUSCA-PADRONIZADA-PACIENTES.md).

<p align="center"><img src="src/CallMed.Web/wwwroot/images/logo-callmed-horizontal.png" alt="CallMed" width="240"></p>

# CallMed

Plataforma de clínicas multiprofissionais. O site atende pacientes, profissionais, recepção e administração. O aplicativo Android atende o paciente e usa a mesma API de agenda, atendimento e teleconsulta.

## Elementos visuais R28

A R28 inclui a assinatura gráfica própria da CallMed (C, cruz médica e linha de pulso), recupera a foto de acolhimento do portal do paciente e adiciona uma ilustração discreta à página pública. Os elementos decorativos se adaptam a telas pequenas e respeitam alto contraste. Consulte [as notas da R28](LEIA-ME-R28.txt).

## Identidade visual R27

A R27 substitui a paleta azul/turquesa por verde oliva, sálvia e creme, com tema escuro em verde-carvão. A mudança é visual e preserva os fluxos dos quatro perfis, as rotas e os contratos existentes. Consulte [as notas da R27](LEIA-ME-R27.txt).

A folha de estilos da R27 está em `src/CallMed.Web/wwwroot/css/refinamento-r27.css` e é carregada após as camadas visuais anteriores.

## Refinamento R25

A R25 reduziu efeitos decorativos, gradientes e sombras para uma apresentação mais sóbria. O painel da recepção lista as consultas ainda previstas para o dia, por horário, com paciente, profissional, situação e acesso direto à consulta. Consulte [as notas da R25](LEIA-ME-R25.txt).

## Refinamento visual R24

A R24 harmoniza a apresentação do CallMed em todo o portal: paletas clara/escura, tipografia, navegação, cartões, formulários, botões, tabelas, estados e camadas de diálogo. Mantém as rotas e os fluxos funcionais das versões anteriores. Consulte [as notas da R24](LEIA-ME-R24.txt).

## Revisão R23.3

A R23.3 diferencia a lista “Minhas consultas” da tela “Minha jornada” e centraliza a marca do assistente flutuante. Consulte [as notas da R23.3](LEIA-ME-R23.3.txt).

Veja [revisão funcional e inventários](docs/R23-REVISAO-FUNCIONAL.md). O R23 mantém a interface e separa o comprovante de agendamento da página interativa. Testes autenticados e de backend continuam necessários antes da homologação.

## Por onde começar

| Quero | Onde abrir | Primeiro passo |
|---|---|---|
| Trabalhar no site ou na API | [CallMed.sln](CallMed.sln) no Visual Studio ou Rider | Execute o projeto CallMed.Web a partir da raiz. |
| Alterar o aplicativo | [mobile/android](mobile/android) no Android Studio | Abra a pasta que contém settings.gradle. Consulte o [guia do Android](mobile/android/README-ANDROID.md). |
| Atualizar o APK do site | [Guia de distribuição](docs/android/APLICATIVO-DOWNLOAD-DIRETO.md) | Para a migração aprovada da versão 50, abra [ASSINAR-CALLMED.bat](ASSINAR-CALLMED.bat) e siga o [guia da nova assinatura](mobile/android/NOVA-ASSINATURA.md). |
| Publicar no Render | [Guia de implantação](docs/IMPLANTACAO.md) | Use o diretório que contém esta solução como contexto do [Dockerfile](Dockerfile). |
| Encontrar o código de uma funcionalidade | [Mapa de funcionalidades e dependências](docs/ARQUITETURA.md) | Selecione a área, por exemplo, fila de espera, Central ou chamada de vídeo. |
| Testar uma alteração | [Testes](tests/README.md) | Escolha a suíte correspondente à funcionalidade. |
| Configurar um canal ou consultar a demanda | [Índice da documentação](docs/README.md) | Há guias específicos para httpSMS, WhatsApp, e-mail, teleconsulta e SENAI. |

## Abrir o ZIP e executar o site

Extraia o ZIP em uma pasta nova. Ao abri-la, você deve ver este README, CallMed.sln, Dockerfile, src e mobile no mesmo nível. Se for atualizar um repositório existente, compare as alterações nessa raiz antes de substituir arquivos. Mantenha configurações locais e chaves de assinatura em seus locais privados.

Use a versão do .NET SDK indicada em [global.json](global.json). Configure a variável de ambiente `ConnectionStrings__MKSANContextConnection` com a conexão do PostgreSQL de desenvolvimento. Para preparar um banco novo, execute na raiz:

```sh
dotnet restore CallMed.sln
dotnet build CallMed.sln -c Release
dotnet run --no-build --project src/CallMed.Web -c Release -- --migrate
```

Com o banco preparado, inicie o site com `dotnet run --project src/CallMed.Web -c Release`. Os nomes de configuração estão em [.env.example](.env.example). O aplicativo lê a configuração do ambiente do processo. O modelo de produção para o Render fica em [infra/render](infra/render).

## Pastas do repositório

| Pasta | Conteúdo |
|---|---|
| [src](src) | Backend .NET em cinco projetos, telas Razor, API, arquivos públicos e instalador servido pelo site. |
| [mobile/android](mobile/android) | Projeto Gradle nativo, fontes Kotlin, testes e candidato de produção para assinatura. |
| [infra](infra) | Modelos de configuração do Render e implantação da Evolution API. |
| [scripts](scripts) | Verificações de arquitetura, interface e auxiliares de configuração. |
| [tests](tests) | Suítes .NET, testes de contratos e testes de navegador. |
| [docs](docs) | Guias de operação e desenvolvimento. Auditorias, notas de versão e prévias anteriores ficam em [histórico](docs/historico/README.md). |

## Versões incluídas

A R9.3.17 revisa a interface e a consulta por vídeo antes da assinatura no computador da clínica. O instalador que acompanha o site é o **50.0.0**, identificado pelo [manifesto de distribuição](src/CallMed.Web/App_Data/Aplicativo/release.json). O código Android e o [candidato para assinatura](mobile/android/precompilado) são **54.1.5**. Para publicar a atualização, o APK assinado e seu release.json seguem juntos. O aplicativo de teste distribuído separadamente tem outro identificador e pode coexistir no aparelho.


## Revisar a videochamada antes da assinatura

A edição **CallMed Teste 54.1.5** pode ser instalada ao lado do aplicativo oficial. A edição de teste 54.1.4 usava outro certificado de desenvolvimento. Se ela já estiver instalada e você precisar manter os dados locais desse teste, use outro aparelho para testar a 54.1.5. Use uma consulta de teste online, com uma conta de paciente no celular e a conta do profissional no navegador. Confira a imagem e o som em ambos os sentidos, alterne a câmera, desligue o microfone, saia e entre de novo. Para verificar redes diferentes, mantenha um participante no Wi-Fi e outro nos dados móveis.

A sala web oferece teste local de câmera e microfone e cancelamento durante a entrada. O aplicativo Android permite voltar às permissões do sistema e cancelar a preparação. O relatório dos testes desta edição está em [Validação da R9.3.17](docs/android/VALIDACAO-54.1.5.md).


## Histórico visual R26

A R26 introduziu a paleta azul e turquesa. A R27 mantém essa camada no histórico e aplica a nova paleta oliva/sálvia por cima, em `src/CallMed.Web/wwwroot/css/refinamento-r27.css`.
\n\n## R30 — identidade preta\n\nA versão R30 adota carvão/preto como tema inicial, com superfícies grafite, detalhes metálicos discretos e efeitos de brilho controlados. O tema claro continua disponível nas preferências. CSS global novo: `wwwroot/css/refinamento-r30.css`. Cache PWA: `callmed-static-v54118-visual-r30`.\n

## R40 — Assistente IA com Function Calling

A R40 mantém o Gemini como agente conversacional: a IA interpreta perguntas sobre médicos e especialidades, seleciona a ferramenta `listar_medicos`, escolhe filtros opcionais e redige a resposta com base no resultado real do PostgreSQL. O backend executa e valida a ferramenta, mas não substitui a interpretação do modelo por atalhos de palavras-chave. A configuração do Gemini usa Function Calling em modo `AUTO`, temperatura padrão e diagnóstico de ferramentas. Consulte [as notas da R40](docs/R40-ASSISTENTE-IA-COM-FERRAMENTAS.md).

## R42 — Conversas WhatsApp unificadas

A R42 corrige a identificação de remetentes Evolution com sufixos de dispositivo e reaproveita a conversa WhatsApp já vinculada ao mesmo paciente. Duplicatas antigas do mesmo paciente/canal são consolidadas com preservação de mensagens, solicitações, avaliações e atendimento humano; mensagens externas repetidas são deduplicadas. LIDs sem telefone público permanecem opacos, conversas de outros canais não são misturadas e conversas com processamento de IA em andamento aguardam a liberação do lease. Não há mudança de schema. Consulte [as notas da R42](docs/R42-CONVERSAS-WHATSAPP-UNIFICADAS.md).
