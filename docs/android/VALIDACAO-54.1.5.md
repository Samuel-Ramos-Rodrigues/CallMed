# Validação anterior à assinatura · CallMed 54.1.5

| Área | Verificação executada | Resultado |
|---|---|---|
| Site | 48 telas, incluindo pacientes, profissionais, recepção e administração, com perfis e dados de teste. Chromium nos temas claro e escuro, análise automática da área principal e largura móvel de 390 px com fonte normal e ampliada. | Sem erros de carregamento, violações detectadas ou transbordamento horizontal nessa amostra. |
| Agendamento e fila | 21 verificações de agendamento e 37 de fila. Inclui escolha da modalidade, criação, remarcação e cancelamento. | Aprovadas. |
| Sala web | 45 verificações com Chromium, câmera e microfone simulados, dois participantes independentes e descoberta de rede local. Conferidos quadros no vídeo remoto e faixa de áudio ativa nos dois lados. | Aprovadas, incluindo recusa de permissões, cancelamento durante a entrada, reentrada com resposta de rede atrasada, controles de mídia e larguras de 320, 390, 768 e 1280 px. |
| Backend | Suítes de teleconsulta, configuração TURN, salas, API móvel e download do instalador. | 224 verificações aprovadas. |
| Android | 93 testes locais da variante debug, incluindo permissão revogada, falha de inicialização da biblioteca de vídeo e tentativas simultâneas. | Aprovados. |
| Câmera no emulador | Android 11 x86_64 com câmera emulada e sinalização de teste. Cancelamento durante a entrada, duas novas entradas, criação dos dois renderizadores, ativação de câmera e microfone e saída. | O teste instrumentado passou. |
| Distribuição | Manifesto do candidato de produção 54.1.5, código 5415, Android mínimo 8.0. Hash conferido contra o assinador. O APK de homologação usa com.callmed.app.teste. | Candidato de produção sem assinatura. APK de teste instalável separadamente. |

Os testes locais não medem qualidade de áudio, comutação de câmera física, operadora móvel ou o serviço TURN da clínica. Para homologar esses itens, use uma consulta de teste e dois dispositivos em redes diferentes antes de executar o assinador.
