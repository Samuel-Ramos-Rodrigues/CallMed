# R40 — Assistente IA com Function Calling

## Objetivo

Manter a IA como responsável por interpretar o pedido, escolher a ferramenta, avaliar o resultado e redigir a resposta. O backend executa as ferramentas autorizadas e valida regras de negócio; ele não intercepta palavras-chave para responder perguntas no lugar do modelo.

## Alterações

- `AgenteToolDefinitions`: `listar_medicos` foi descrita como ferramenta obrigatória para perguntas sobre médicos, profissionais e especialidades. A IA escolhe `especialidade` e/ou `nomeMedico` como filtros opcionais.
- `AgenteToolsService`: `listar_medicos` usa `EspecialidadeService.BuscarMedicosAsync`, a mesma fonte de dados de domínio usada pelos fluxos de agendamento, e retorna somente profissionais ativos.
- `AgenteRegrasCanais` e prompt administrativo: instruem a IA a não responder de memória sobre profissionais; deve chamar `listar_medicos` e compor a resposta a partir do resultado real.
- `CriarRequest`: declara explicitamente `functionCallingConfig.mode = AUTO`. A escolha da ferramenta continua sendo do Gemini.
- `CriarRequest`: remove `temperature = 0.02` e define `thinkingLevel = MINIMAL` para o Gemini 3.1 Flash-Lite.
- `AgenteClinicaService`: registra o nome da ferramenta escolhida pela IA e o resultado técnico (sem dados pessoais) para facilitar diagnóstico. Também registra motivo quando a resposta do Gemini não contém candidate utilizável.
- Histórico de function calling: preserva o ID da chamada quando fornecido pelo Gemini e o devolve no `functionResponse`.

## Fluxo esperado

1. Paciente pergunta: “Tem cardiologista?”
2. Gemini interpreta a intenção e chama `listar_medicos` com `especialidade = Cardiologia`.
3. O backend consulta os profissionais ativos no PostgreSQL através do `EspecialidadeService`.
4. O resultado é devolvido ao Gemini como `functionResponse`.
5. Gemini formula a resposta em linguagem natural usando apenas os profissionais retornados.

Para “Quais médicos tem?”, o Gemini chama a mesma função sem filtros.

## Segurança e limites

- A IA não lê diretamente o banco de dados.
- A IA não inventa nomes ou especialidades: depende do resultado da ferramenta.
- O backend continua controlando autenticação, autorização e execução das ferramentas.
- Agendamentos continuam exigindo confirmação explícita e validação final de disponibilidade.

## Validação

- Verificação estática dos caminhos de chamada, declaração e execução da ferramenta.
- Verificação de que não existe interceptação por palavras-chave de pergunta sobre profissionais.
- Verificação da montagem do request Gemini e da devolução do resultado ao modelo.
- ZIP validado estruturalmente.
- `dotnet publish` precisa ser executado no Render ou em ambiente com SDK .NET 10; este ambiente não possui o SDK instalado.
