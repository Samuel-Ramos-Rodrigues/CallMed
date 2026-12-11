using Microsoft.EntityFrameworkCore;
using MKSANCrud.Data;
using MKSANCrud.Models;
using MKSANCrud.Models.Atendimento;
using MKSANCrud.Services.Atendimento;

internal static class AtendimentoIdentidadeChecks
{
    private const string Email = "paciente@example.test";

    public static async Task RunAsync(Action<bool, string> check)
    {
        check(
            AtendimentoIdentidadeService.NormalizarTelefone("5511999999999:12@s.whatsapp.net") == "5511999999999",
            "JID WhatsApp remove o sufixo de dispositivo antes de normalizar o telefone");
        check(
            AtendimentoIdentidadeService.NormalizarTelefone("+557999937768") == "5579999937768",
            "Celular legado do DDD 79 recebe o nono dígito obrigatório antes do envio");
        check(
            AtendimentoIdentidadeService.NormalizarTelefone("7999937768") == "5579999937768",
            "Celular legado sem DDI é convertido para o E.164 brasileiro com nono dígito");
        check(
            AtendimentoIdentidadeService.NormalizarTelefone("+557932223344") == "557932223344",
            "Telefone fixo brasileiro não recebe o nono dígito de celular");
        check(
            AtendimentoIdentidadeService.NormalizarTelefone("+5579999937768") == "5579999937768",
            "Celular brasileiro que já possui nove dígitos permanece inalterado");
        check(
            AtendimentoIdentidadeService.NormalizarIdentificador(CanalAtendimento.WhatsApp, "5511999999999:12@s.whatsapp.net") == "5511999999999",
            "Identificador WhatsApp com sufixo de dispositivo usa o telefone canônico");
        check(
            AtendimentoIdentidadeService.NormalizarIdentificador(CanalAtendimento.WhatsApp, "123456789012345@lid") == "123456789012345@lid",
            "LID do WhatsApp permanece opaco e não é confundido com telefone");
        check(
            AtendimentoIdentidadeService.IdentificadorWhatsAppLegadoEquivaleTelefone("551199999999912", "5511999999999"),
            "Reconciliação encontra registro legado com dígitos de dispositivo anexados");

        await using (var db = await CriarCenarioWhatsAppDuplicadoAsync())
        {
            var service = CriarService(db);
            var conversa = await service.ObterOuCriarAsync(
                CanalAtendimento.WhatsApp,
                "5511999999999:12@s.whatsapp.net",
                assunto: "WhatsApp CallMed");

            check(conversa.Id == 22,
                "Consolidação preserva a conversa WhatsApp que já estava assumida por atendente");
            check(conversa.Modo == ModoAtendimento.Humano && conversa.ResponsavelUsuarioId == "atendente-1",
                "Consolidação não devolve para IA uma conversa assumida por pessoa");
            check(conversa.IdentificadorExterno == "5511999999999" && conversa.PacienteId == 1,
                "Conversa consolidada fica vinculada ao paciente e ao telefone normalizado");
            check(await db.ConversasAtendimento.CountAsync(c => c.Canal == CanalAtendimento.WhatsApp) == 1,
                "Consolidação mantém apenas uma conversa WhatsApp para o paciente");
            check(await db.ConversasAtendimento.CountAsync(c => c.Canal == CanalAtendimento.Web) == 1,
                "Consolidação do WhatsApp não mistura nem remove a conversa do Site");
            check(await db.MensagensAtendimento.CountAsync(m => m.ConversaAtendimentoId == conversa.Id) == 2,
                "Histórico é preservado e evento externo repetido é deduplicado");
            check(await db.AvaliacoesAtendimento.CountAsync(a => a.ConversaAtendimentoId == conversa.Id) == 1,
                "Avaliações antigas continuam vinculadas após consolidação");
            check(await db.SolicitacoesAtendimento.CountAsync(s => s.ConversaAtendimentoId == conversa.Id) == 1,
                "Solicitações antigas continuam vinculadas após consolidação");
            check(!await db.AtendimentoLeases.AnyAsync(l => l.ConversaId == 21),
                "Lease da conversa duplicada é removida durante a consolidação");
        }
        // Dois cadastros podem representar o mesmo paciente quando um contato
        // de WhatsApp foi criado antes do vínculo correto. A escolha manual do
        // cadastro é a confirmação para unificar as conversas e o histórico.
        await using (var db = await CriarCenarioVinculoWhatsAppDuplicadoAsync())
        {
            var service = CriarService(db);
            var contatoTeste = await db.ConversasAtendimento
                .Include(c => c.Paciente)
                .SingleAsync(c => c.Id == 32);

            var conversaPrincipalId = await service.VincularPacienteEConsolidarAsync(
                contatoTeste,
                pacienteId: 2);

            check(conversaPrincipalId == 31,
                "Vínculo manual de contato WhatsApp redireciona para a conversa principal existente");
            var principal = await db.ConversasAtendimento
                .Include(c => c.Paciente)
                .SingleAsync(c => c.Id == 31);
            check(principal.PacienteId == 2 && principal.Paciente?.Nome == "Kaio David",
                "Vínculo manual associa o contato duplicado ao cadastro confirmado do paciente");
            check(principal.Modo == ModoAtendimento.Humano &&
                  principal.ResponsavelUsuarioId == "atendente-kaio",
                "Consolidação preserva a conversa que já estava assumida pela equipe");
            check(principal.IdentificadorExterno == "5511999999999",
                "Conversa principal adota o identificador do contato recém-vinculado");
            check(await db.ConversasAtendimento.CountAsync(c => c.Canal == CanalAtendimento.WhatsApp) == 1,
                "Vincular contato consolida as conversas WhatsApp do paciente em um único atendimento");
            check(await db.MensagensAtendimento.CountAsync(m => m.ConversaAtendimentoId == 31) == 2,
                "Histórico das duas conversas é preservado após o vínculo");

            var proximaEntrada = await service.ObterOuCriarAsync(
                CanalAtendimento.WhatsApp,
                "5511999999999");
            check(proximaEntrada.Id == 31 &&
                  await db.ConversasAtendimento.CountAsync(c => c.Canal == CanalAtendimento.WhatsApp) == 1,
                "Mensagem seguinte reutiliza a conversa vinculada mesmo com dois cadastros candidatos ao telefone");
        }

        // O Gmail desliga a identificação automática: a regra precisa valer
        // tanto na criação como na reabertura de uma conversa existente.
        await using (var db = await CriarCenarioAsync(conversaExistente: true))
        {
            var service = CriarService(db);
            var conversa = await service.ObterOuCriarAsync(
                CanalAtendimento.Email, Email, resolverIdentidade: false);

            check(conversa.PacienteId is null && conversa.Paciente is null &&
                  conversa.SessionId == "sessao-anonima",
                "E-mail existente não vincula paciente automaticamente quando resolverIdentidade=false");
            check((await db.ConversasAtendimento.SingleAsync()).PacienteId is null,
                "Conversa existente permanece sem vínculo no banco de dados");
        }

        await using (var db = await CriarCenarioAsync(conversaExistente: false))
        {
            var conversa = await CriarService(db).ObterOuCriarAsync(
                CanalAtendimento.Email, Email, resolverIdentidade: false);
            check(conversa.PacienteId is null && conversa.Paciente is null,
                "E-mail novo também não vincula paciente automaticamente");
        }

        await using (var db = await CriarCenarioAsync(conversaExistente: true))
        {
            var conversa = await CriarService(db).ObterOuCriarAsync(
                CanalAtendimento.Email, Email, resolverIdentidade: true);
            check(conversa.PacienteId == 1 && conversa.Paciente is not null,
                "Identificação automática continua funcionando quando explicitamente habilitada");
        }

        await using (var db = await CriarCenarioAsync(conversaExistente: true))
        {
            var conversa = await CriarService(db).ObterOuCriarAsync(
                CanalAtendimento.Email, Email, pacienteId: 1, resolverIdentidade: false);
            check(conversa.PacienteId == 1,
                "Vínculo explícito de paciente permanece permitido com identificação automática desativada");
        }

        await using (var db = await CriarCenarioAsync(conversaExistente: true, vinculoExistente: true))
        {
            var conversa = await CriarService(db).ObterOuCriarAsync(
                CanalAtendimento.Email, Email, resolverIdentidade: false);
            check(conversa.PacienteId == 1,
                "Vínculo existente e já confirmado é preservado");
        }
    }

    private static async Task<MKSANContext> CriarCenarioWhatsAppDuplicadoAsync()
    {
        var options = new DbContextOptionsBuilder<MKSANContext>()
            .UseInMemoryDatabase("atendimento-whatsapp-merge-" + Guid.NewGuid())
            .Options;
        var db = new MKSANContext(options);
        db.Pacientes.Add(new Paciente
        {
            Id = 1,
            Nome = "Samuel de teste",
            Cpf = "52998224725",
            Telefone = "11999999999",
            Ativo = true
        });
        db.ConversasAtendimento.AddRange(
            new ConversaAtendimento
            {
                Id = 21,
                Canal = CanalAtendimento.WhatsApp,
                IdentificadorExterno = "5511999999999",
                SessionId = "whatsapp-paciente-1-ia",
                PacienteId = 1,
                Modo = ModoAtendimento.IA,
                Ativa = true,
                UltimaInteracaoEm = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc)
            },
            new ConversaAtendimento
            {
                Id = 22,
                Canal = CanalAtendimento.WhatsApp,
                IdentificadorExterno = "551199999999912",
                SessionId = "whatsapp-paciente-1-humano",
                PacienteId = 1,
                Modo = ModoAtendimento.Humano,
                ResponsavelUsuarioId = "atendente-1",
                AssumidaEm = new DateTime(2026, 12, 9, 11, 0, 0, DateTimeKind.Utc),
                Ativa = true,
                UltimaInteracaoEm = new DateTime(2026, 12, 9, 11, 0, 0, DateTimeKind.Utc)
            },
            new ConversaAtendimento
            {
                Id = 23,
                Canal = CanalAtendimento.Web,
                IdentificadorExterno = "site-user-1",
                SessionId = "web-paciente-1",
                PacienteId = 1,
                Modo = ModoAtendimento.IA,
                Ativa = true
            });
        db.MensagensAtendimento.AddRange(
            new MensagemAtendimento
            {
                Id = 101,
                ConversaAtendimentoId = 21,
                Direcao = DirecaoMensagemAtendimento.Entrada,
                Autor = AutorMensagemAtendimento.Paciente,
                Status = StatusMensagemAtendimento.Recebida,
                MensagemExternaId = "wamid-101",
                Texto = "Oi",
                CriadoEm = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc)
            },
            new MensagemAtendimento
            {
                Id = 102,
                ConversaAtendimentoId = 22,
                Direcao = DirecaoMensagemAtendimento.Entrada,
                Autor = AutorMensagemAtendimento.Paciente,
                Status = StatusMensagemAtendimento.Recebida,
                MensagemExternaId = "wamid-101",
                Texto = "Oi",
                CriadoEm = new DateTime(2026, 12, 9, 11, 0, 0, DateTimeKind.Utc)
            },
            new MensagemAtendimento
            {
                Id = 103,
                ConversaAtendimentoId = 22,
                Direcao = DirecaoMensagemAtendimento.Entrada,
                Autor = AutorMensagemAtendimento.Paciente,
                Status = StatusMensagemAtendimento.Recebida,
                MensagemExternaId = "wamid-102",
                Texto = "Quero marcar consulta",
                CriadoEm = new DateTime(2026, 12, 9, 11, 1, 0, DateTimeKind.Utc)
            });
        db.AvaliacoesAtendimento.Add(new AvaliacaoAtendimento
        {
            Id = Guid.NewGuid(),
            ConversaAtendimentoId = 21,
            UltimaEntradaId = 101,
            Canal = CanalAtendimento.WhatsApp
        });
        db.SolicitacoesAtendimento.Add(new SolicitacaoAtendimento
        {
            Id = 301,
            PacienteId = 1,
            ConversaAtendimentoId = 21,
            Canal = CanalAtendimento.WhatsApp
        });
        db.AtendimentoLeases.Add(new AtendimentoLeaseRow
        {
            ConversaId = 21,
            Token = Guid.NewGuid(),
            Ate = DateTime.UtcNow.AddMinutes(-2)
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return db;
    }

    private static async Task<MKSANContext> CriarCenarioVinculoWhatsAppDuplicadoAsync()
    {
        var options = new DbContextOptionsBuilder<MKSANContext>()
            .UseInMemoryDatabase("atendimento-whatsapp-vinculo-" + Guid.NewGuid())
            .Options;
        var db = new MKSANContext(options);

        // O contato temporário entra primeiro de propósito: antes do vínculo,
        // a busca simplista por primeiro telefone poderia retornar o cadastro errado.
        db.Pacientes.AddRange(
            new Paciente
            {
                Id = 1,
                Nome = "PacienteTeste02",
                Cpf = "11144477735",
                Telefone = "11999999999",
                Email = "teste02@example.test",
                Ativo = true
            },
            new Paciente
            {
                Id = 2,
                Nome = "Kaio David",
                Cpf = "52998224725",
                Telefone = "11999999999",
                Email = "kaio@example.test",
                Ativo = true
            });

        db.ConversasAtendimento.AddRange(
            new ConversaAtendimento
            {
                Id = 31,
                Canal = CanalAtendimento.WhatsApp,
                IdentificadorExterno = "5511999999999:12@s.whatsapp.net",
                SessionId = "whatsapp-kaio-human",
                PacienteId = 2,
                Modo = ModoAtendimento.Humano,
                ResponsavelUsuarioId = "atendente-kaio",
                AssumidaEm = new DateTime(2026, 12, 11, 1, 0, 0, DateTimeKind.Utc),
                Ativa = true,
                UltimaInteracaoEm = new DateTime(2026, 12, 11, 1, 0, 0, DateTimeKind.Utc)
            },
            new ConversaAtendimento
            {
                Id = 32,
                Canal = CanalAtendimento.WhatsApp,
                IdentificadorExterno = "5511999999999",
                SessionId = "whatsapp-teste02-ia",
                PacienteId = 1,
                Modo = ModoAtendimento.IA,
                Ativa = true,
                UltimaInteracaoEm = new DateTime(2026, 12, 11, 1, 2, 0, DateTimeKind.Utc)
            });

        db.MensagensAtendimento.AddRange(
            new MensagemAtendimento
            {
                Id = 201,
                ConversaAtendimentoId = 31,
                Direcao = DirecaoMensagemAtendimento.Entrada,
                Autor = AutorMensagemAtendimento.Paciente,
                Status = StatusMensagemAtendimento.Recebida,
                MensagemExternaId = "kaio-msg-1",
                Texto = "Oi",
                CriadoEm = new DateTime(2026, 12, 11, 1, 0, 0, DateTimeKind.Utc)
            },
            new MensagemAtendimento
            {
                Id = 202,
                ConversaAtendimentoId = 32,
                Direcao = DirecaoMensagemAtendimento.Entrada,
                Autor = AutorMensagemAtendimento.Paciente,
                Status = StatusMensagemAtendimento.Recebida,
                MensagemExternaId = "teste-msg-2",
                Texto = "Preciso de ajuda",
                CriadoEm = new DateTime(2026, 12, 11, 1, 2, 0, DateTimeKind.Utc)
            });

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return db;
    }

    private static AtendimentoConversaService CriarService(MKSANContext db) =>
        new(db, new AtendimentoIdentidadeService(db));

    private static async Task<MKSANContext> CriarCenarioAsync(
        bool conversaExistente,
        bool vinculoExistente = false)
    {
        var options = new DbContextOptionsBuilder<MKSANContext>()
            .UseInMemoryDatabase("atendimento-identidade-" + Guid.NewGuid())
            .Options;
        var db = new MKSANContext(options);
        db.Pacientes.Add(new Paciente
        {
            Id = 1,
            Nome = "Paciente de teste",
            Cpf = "52998224725",
            Email = Email,
            Ativo = true
        });

        if (conversaExistente)
        {
            db.ConversasAtendimento.Add(new ConversaAtendimento
            {
                Id = 11,
                Canal = CanalAtendimento.Email,
                IdentificadorExterno = Email,
                SessionId = "sessao-anonima",
                PacienteId = vinculoExistente ? 1 : null,
                Ativa = true,
                Modo = ModoAtendimento.IA
            });
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear(); // Simula outro ciclo do leitor Gmail, com contexto novo.
        return db;
    }
}
