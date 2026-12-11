# R36 — Busca de profissionais na criação de exceções

A tela **Agenda → Nova exceção** substitui o select extenso de profissionais por um campo de pesquisa no mesmo padrão visual dos seletores pesquisáveis já usados no CallMed.

## Como funciona

- Pesquise por nome, especialidade ou registro profissional (CRM/CRP).
- A pesquisa começa com dois caracteres e retorna no máximo 15 profissionais ativos.
- O resultado mostra nome, especialidade e registro para ajudar a equipe a confirmar a escolha.
- Depois da escolha, o formulário mostra o profissional selecionado e permite trocá-lo.
- O campo oculto continua enviando `MedicoId`; a regra de validação e a gravação da exceção não mudam.
- Se houver erro de validação no formulário, o profissional anteriormente escolhido é carregado novamente.
- O seletor oferece estados de carregamento, ausência de resultados e erro de rede, além de navegação por teclado.

A pesquisa é protegida pela autorização `Funcionario,Admin` já aplicada ao controlador `DisponibilidadeController`.

## Validação

A suíte estática `scripts/teste-r36-profissional-picker.py` verifica o endpoint, limite de resultados, campos de pesquisa, contrato `MedicoId`, preservação de seleção, acessibilidade, carregamento do JavaScript e atualização do cache PWA. O JavaScript foi verificado com `node --check`. A compilação `dotnet publish` deve ser executada no ambiente com SDK .NET 10 instalado.
