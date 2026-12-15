namespace Fiap.Users.Domain.Entity
{
  public class FiltroEventoUsuario
  {
    public string? Tipo { get; set; }
    public int? UsuarioId { get; set; }
    public string? Email { get; set; }
    public DateTime? De { get; set; }
    public DateTime? Ate { get; set; }
  }
}
