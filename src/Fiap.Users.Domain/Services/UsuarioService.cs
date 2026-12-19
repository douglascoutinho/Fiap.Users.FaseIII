using Fiap.Users.Domain.Entity;
using Fiap.Users.Domain.Entity.Enum;
using Fiap.Users.Domain.Event;
using Fiap.Users.Domain.Repositories;
using Fiap.Users.Domain.Services.Extensions;
using Fiap.Users.Domain.Services.Interface;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace Fiap.Users.Domain.Services
{
  public class UsuarioService
  {
    IUsuarioRepository _usuarioRepository;
    IQueueService _queue;
    IEventoUsuarioRepository  _eventoUsuarioRepository;

    public UsuarioService(IUsuarioRepository usuarioRepository, IQueueService queue, IEventoUsuarioRepository  eventoUsuarioRepository)
    {
      _usuarioRepository = usuarioRepository;
      _queue = queue;
      _eventoUsuarioRepository = eventoUsuarioRepository;
    }

    public ICollection<Usuario> Buscar(bool? ativo, int offSet, int limit)
    {
      var query = _usuarioRepository.Get();

      if (ativo != null)
        query = query.Where(a => a.Ativo == ativo);

      query = query.Skip(offSet).Take(limit);

      return query.ToList();
    }

    public Usuario BuscarPorId(int id)
    {
      var usuario = _usuarioRepository.GetById(id);

      if (usuario == null)
        throw new ValidationException("Informado identificador que não existe.");

      return usuario;
    }

    public void Incluir(Usuario usuario)
    {
      var usuarioExistente = _usuarioRepository.GetById(usuario.Id);

      if (usuarioExistente != null)
        throw new ApplicationException("Informado identificador já existe.");

      if (!usuario.ValidarEmail())
        throw new ApplicationException("Email inválido.");

      if (!usuario.ValidarSenha())
        throw new ApplicationException("Senha deve ter no mínimo de 8 caracteres com números, letras e caracteres especiais");

      _usuarioRepository.Add(usuario);

      _usuarioRepository.Commit();

      var result = new EventResult<UsuarioEvent>
      {
        Key = Guid.NewGuid(),
        Event = "UserCreatedEvent",
        Data = new UsuarioEvent(usuario.Nome, usuario.Email)
      };

      _queue.SendMessageAsync("user-created-event", result);


      _eventoUsuarioRepository.Registrar(new EventoUsuario
      (
        tipo: TipoEventoUsuarioEnum.UsuarioCriado.ToString(),
        usuarioId: usuario.Id,
        email: usuario.Email?.ToLowerInvariant(),
        detalhes: new Dictionary<string, string>
        {
          ["nome"] = usuario.Nome ?? string.Empty,
          ["perfil"] = usuario.Perfil ?? string.Empty
        }
      ));
    }

    public void Alterar(Usuario usuarioExistente, string? nome, string? email, string? senha, bool ativo)
    {

      if (usuarioExistente == null)
        throw new ValidationException("Informado identificador que não existe.");

      usuarioExistente.Atualizar
      (
          nome,
          email,
          senha,
          ativo
      );

      _usuarioRepository.Update(usuarioExistente);

      _usuarioRepository.Commit();

      _eventoUsuarioRepository.Registrar(new EventoUsuario
      (
        tipo : TipoEventoUsuarioEnum.UsuarioAlterado.ToString(),
        usuarioId: usuarioExistente.Id,
        email: usuarioExistente.Email?.ToLowerInvariant(),
        detalhes: new Dictionary<string, string>
        {
          ["ativo"] = ativo.ToString()
        }
      ));
    }
  }
}
