using Fiap.Users.Domain.Entity;
using Fiap.Users.Domain.Repositories;
using Fiap.Users.Infra.NoSql;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace Fiap.Users.Infra.Repositories
{
  public class EventoUsuarioRepository : IEventoUsuarioRepository
  {
    private readonly MongoContext _context;
    private readonly ILogger<EventoUsuarioRepository> _logger;

    public EventoUsuarioRepository(MongoContext context, ILogger<EventoUsuarioRepository> logger)
    {
      _context = context;
      _logger = logger;
    }

    public void Registrar(EventoUsuario evento)
    {
      // Dispara sem esperar (fire-and-forget): o log não pode deixar o cadastro/login mais lento.
      _ = GravarAsync(evento);
    }

    private async Task GravarAsync(EventoUsuario evento)
    {
      try
      {
        await _context.GarantirIndicesAsync();
        await _context.EventosUsuario.InsertOneAsync(evento);
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Falha ao gravar o evento {Tipo} no MongoDB.", evento.Tipo);
      }
    }

    public async Task<IReadOnlyList<EventoUsuario>> BuscarAsync(
      FiltroEventoUsuario filtro, int offSet, int limit, CancellationToken cancellationToken = default)
    {
      var builder = Builders<EventoUsuario>.Filter;
      var filtros = new List<FilterDefinition<EventoUsuario>>();

      if (!string.IsNullOrWhiteSpace(filtro.Tipo))
        filtros.Add(builder.Eq(x => x.Tipo, filtro.Tipo));

      if (filtro.UsuarioId.HasValue)
        filtros.Add(builder.Eq(x => x.UsuarioId, filtro.UsuarioId));

      if (!string.IsNullOrWhiteSpace(filtro.Email))
        filtros.Add(builder.Eq(x => x.Email, filtro.Email.Trim().ToLowerInvariant()));

      if (filtro.De.HasValue)
        filtros.Add(builder.Gte(x => x.DataHora, ParaUtc(filtro.De.Value)));

      if (filtro.Ate.HasValue)
        filtros.Add(builder.Lte(x => x.DataHora, ParaUtc(filtro.Ate.Value)));

      var filtroFinal = filtros.Count == 0 ? builder.Empty : builder.And(filtros);

      return await _context.EventosUsuario
        .Find(filtroFinal)
        .SortByDescending(x => x.DataHora)
        .Skip(offSet)
        .Limit(limit)
        .ToListAsync(cancellationToken);
    }

    private static DateTime ParaUtc(DateTime data) =>
      data.Kind == DateTimeKind.Unspecified
        ? DateTime.SpecifyKind(data, DateTimeKind.Utc)
        : data.ToUniversalTime();
  }
}
