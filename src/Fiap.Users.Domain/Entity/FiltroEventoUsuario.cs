namespace Fiap.Users.Domain.Entity
{
  public class FiltroEventoUsuario
  {
    protected FiltroEventoUsuario() { }

    public FiltroEventoUsuario(string? tipo, int? usuarioId, string? email, DateTime? dataInicio, DateTime? dataFim)
    {
      Tipo = tipo;
      UsuarioId = usuarioId;
      Email = email;
      De = dataInicio;
      Ate = dataFim;
    }

    public string? Tipo { get; private set; }
    public int? UsuarioId { get; private set; }
    public string? Email { get; private set; }
    public DateTime? De { get; private set; }
    public DateTime? Ate { get; private set; }
  }
}
