# R34 — Organização das preferências da conta

## O que mudou
- Acessibilidade: títulos e descrições agora ficam em linhas separadas, com cartões e espaçamento consistentes.
- Avisos da clínica: os canais disponíveis são apresentados como permissões independentes (WhatsApp, e-mail e SMS).
- Canal prioritário: a pessoa escolhe um dos canais habilitados para ser tentado primeiro.
- O seletor de prioridade desabilita canais que não foram autorizados e é desativado quando todos os canais estão desligados.
- Quando todos os canais estiverem desligados, o sistema informa que os avisos automáticos ficam pausados.
- Ligações telefônicas são explicadas como contato manual da equipe, não como um canal de aviso automático.
- Valores antigos de canal prioritário são normalizados para um canal digital ativo ao carregar a tela.
- O servidor corrige a prioridade antes de persistir, para impedir que o canal prioritário permaneça desabilitado.

## Arquivos principais
- `src/CallMed.Web/Views/MinhaConta/Index.cshtml`
- `src/CallMed.Web/wwwroot/js/conta/minha-conta.js`
- `src/CallMed.Web/wwwroot/css/account-preferences-r34.css`
- `src/CallMed.Web/Views/Shared/_DocumentHead.cshtml`
- `src/CallMed.Web/wwwroot/service-worker.js`
- `src/CallMed.Application/PresentationModels/Conta/ContaPaginaViewModel.cs`
- `src/CallMed.Application/Modules/Contas/Services/ContaService.cs`
- `src/CallMed.Web/Controllers/Conta/MinhaContaController.cs`

## Verificação
- JavaScript validado com `node --check`.
- Contagem estrutural de elementos Razor/HTML conferida.
- CSS com chaves balanceadas.
- O build .NET não foi executado neste ambiente porque o SDK não está instalado.
