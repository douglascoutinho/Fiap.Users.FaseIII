namespace Fiap.Users.Domain.Entity
{
  public class EventoUsuario
  {
    protected EventoUsuario() { }

    public EventoUsuario(string tipo, string? email)
    {
      Tipo = tipo;
      Email = email;
    }

    public EventoUsuario(string tipo, int? usuarioId, string? email)
    {
      Tipo = tipo;
      UsuarioId = usuarioId;
      Email = email;
    }

    public EventoUsuario(string tipo, int? usuarioId, string? email, Dictionary<string, string> detalhes)
    {
      Tipo = tipo;
      UsuarioId = usuarioId;
      Email = email;
      DataHora = DateTime.UtcNow;
      Detalhes = detalhes;
    }

    public string? Id { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public int? UsuarioId { get; private set; }
    public string? Email { get; private set; }
    public DateTime DataHora { get; private set; } = DateTime.UtcNow;
    public Dictionary<string, string> Detalhes { get; private set; } = new();
  }
}
