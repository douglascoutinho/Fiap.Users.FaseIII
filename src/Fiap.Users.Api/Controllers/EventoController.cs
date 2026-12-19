using Fiap.Users.Api.Models.Evento;
using Fiap.Users.Domain.Entity;
using Fiap.Users.Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fiap.Users.Api.Controllers
{
  [ApiController]
  [Route("api/[controller]")]
  [Authorize(Roles = "Administrador")]
  public class EventoController : ControllerBase
  {
    readonly EventoUsuarioService  _eventoUsuarioService;

    public EventoController(EventoUsuarioService eventoUsuarioService)
    {
      _eventoUsuarioService = eventoUsuarioService;
    }

    /// <summary>
    /// Consulta os eventos de usuários gravados no MongoDB (cadastro, alteração, login com sucesso e falha).
    /// </summary>
    /// <param name="tipo">UsuarioCriado, UsuarioAlterado, LoginSucesso ou LoginFalha</param>
    /// <param name="idUsuario">Identificador do usuário</param>
    /// <param name="email">E-mail do usuário</param>
    /// <param name="de">Data inicial (UTC)</param>
    /// <param name="ate">Data final (UTC)</param>
    /// <param name="offSet">Quantidade de registros a pular</param>
    /// <param name="limit">Quantidade máxima de registros (1 a 200)</param>
    /// <response code="200">Eventos encontrados, do mais recente para o mais antigo</response>
    [HttpGet("")]
    [ProducesResponseType(typeof(GetEventosResponseDto[]), 200)]
    public async Task<IActionResult> Get(
      [FromQuery] string? tipo,
      [FromQuery] int? idUsuario,
      [FromQuery] string? email,
      [FromQuery] DateTime? de,
      [FromQuery] DateTime? ate,
      [FromQuery] int offSet = 0,
      [FromQuery] int limit = 50,
      CancellationToken cancellationToken = default)
    {
      var filtro = new FiltroEventoUsuario
      (
        tipo : tipo,
        usuarioId: idUsuario,
        email : email,
        dataInicio : de,
        dataFim: ate
      );

      var eventos = await _eventoUsuarioService.BuscarAsync(filtro, Math.Max(offSet, 0), Math.Clamp(limit, 1, 200), cancellationToken);

      var dto = eventos.Select(x => new GetEventosResponseDto
      {
        Id = x.Id,
        Tipo = x.Tipo,
        UsuarioId = x.UsuarioId,
        Email = x.Email,
        DataHora = x.DataHora,
        Detalhes = x.Detalhes
      }).ToArray();

      return Ok(dto);
    }
  }
}
