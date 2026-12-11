# CallMed R33 — Busca padronizada de pacientes

## O que mudou

- Criado o componente compartilhado `Views/Shared/_PacientePicker.cshtml`.
- Criado o script global `wwwroot/js/shared/paciente-picker.js`, com debounce, teclado, estado de carregamento, mensagem vazia e troca de seleção.
- A busca usa o endpoint autenticado `/Consulta/BuscarPacientes`, limitado a pacientes ativos, com pesquisa por nome, CPF, telefone e e-mail e retorno de até 15 resultados.
- A Central de Atendimento, o registro de solicitações, os detalhes da solicitação e a lista de espera passaram a usar o mesmo seletor.
- Os formulários de consulta e de início de conversa, que já tinham pesquisa, mantiveram a experiência visual. Cada fluxo preserva seu endpoint autenticado próprio.
- Removido o carregamento de listas completas de pacientes em telas que passaram a usar pesquisa remota.
- O campo oculto preserva o nome esperado pelo model binder e a validação de seleção obrigatória é exibida junto ao componente.

## Segurança e comportamento

- O endpoint permanece restrito a `Funcionario` e `Admin`.
- Somente cadastros ativos são retornados.
- O HTML contém apenas o identificador do paciente já selecionado, não a lista completa de cadastros.
- A busca exige pelo menos dois caracteres e limita a resposta a 15 registros.
- O formulário continua validando o identificador no servidor; a validação JavaScript é apenas um auxílio de interface.

## Validação feita

- `node --check` no novo script compartilhado.
- Busca estática em todas as views para identificar seletores nativos de paciente restantes.
- Verificação das rotas e dos nomes dos campos de formulário.

A compilação .NET e o teste integrado com banco de dados precisam ser executados no ambiente de implantação com o SDK correspondente.
