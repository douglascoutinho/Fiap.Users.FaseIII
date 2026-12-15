using Fiap.Users.Domain.Entity;
using Fiap.Users.Domain.Repositories;

namespace Fiap.Users.Domain.Services
{
  public class EventoUsuarioService
  {
    IEventoUsuarioRepository _eventoUsuarioRepository;

    public EventoUsuarioService(IEventoUsuarioRepository eventoUsuarioRepository)
    {
      _eventoUsuarioRepository = eventoUsuarioRepository;
    }

    public Task<IReadOnlyList<EventoUsuario>> BuscarAsync(FiltroEventoUsuario filtro, int offSet, int limit, CancellationToken cancellationToken = default)
    {
      return _eventoUsuarioRepository.BuscarAsync(filtro, offSet, limit, cancellationToken);
    }
  }
}
