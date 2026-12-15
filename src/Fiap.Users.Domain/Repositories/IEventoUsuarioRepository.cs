using Fiap.Users.Domain.Entity;

namespace Fiap.Users.Domain.Repositories
{
  public interface IEventoUsuarioRepository
  {
    void Registrar(EventoUsuario evento);
    Task<IReadOnlyList<EventoUsuario>> BuscarAsync(FiltroEventoUsuario filtro, int offSet, int limit, CancellationToken cancellationToken = default);
  }
}
