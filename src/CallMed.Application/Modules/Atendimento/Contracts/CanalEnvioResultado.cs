namespace MKSANCrud.DTOs.Atendimento;

public sealed class CanalEnvioResultado
{
    public bool Sucesso { get; init; }
    public string? MensagemExternaId { get; init; }
    public string? Erro { get; init; }
    public DateTime? ProximaTentativaEm { get; init; }
    public bool ReenvioBloqueado { get; init; }
    /// <summary>True only when the provider explicitly confirms that this WhatsApp recipient does not exist.</summary>
    public bool DestinatarioNaoEncontrado { get; init; }
    public MKSANCrud.Models.Atendimento.StatusMensagemAtendimento? StatusConfirmado { get; init; }

    public static CanalEnvioResultado Ok(string? id = null) =>
        new() { Sucesso = true, MensagemExternaId = id };

    public static CanalEnvioResultado Falha(string erro) =>
        new() { Sucesso = false, Erro = erro };
}
