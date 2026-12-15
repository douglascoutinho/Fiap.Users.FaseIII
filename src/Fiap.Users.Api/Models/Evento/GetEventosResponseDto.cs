namespace Fiap.Users.Api.Models.Evento
{
  public class GetEventosResponseDto
  {
    /// <summary>
    /// Identificador do usuário
    /// </summary>
    public string? Id { get; set; }

    /// <summary>
    /// Tipo do evento: UsuarioCriado, UsuarioAlterado, LoginSucesso ou LoginFalha
    /// </summary>
    public string Tipo { get; set; } = string.Empty;

    /// <summary>
    /// Identificador do usuário (quando aplicável)
    /// </summary>
    public int? UsuarioId { get; set; }

    /// <summary>
    /// Email do usuário (quando aplicável)
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Data e hora do evento (UTC)
    /// </summary>
    public DateTime DataHora { get; set; }

    /// <summary>
    /// Detalhes do evento (quando aplicável)
    /// </summary>
    public Dictionary<string, string> Detalhes { get; set; } = new();
  }
}
