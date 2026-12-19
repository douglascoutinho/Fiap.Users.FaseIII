using Fiap.Users.Domain.Entity;
using Fiap.Users.Domain.Entity.Enum;
using Fiap.Users.Domain.Repositories;
using Fiap.Users.Domain.Services.Interface;
using System.Security.Authentication;

namespace Fiap.Users.Domain.Services
{
  public class AuthService
  {
    IUsuarioRepository _usuarioRepository;
    IGenerateToken _generateToken;
    IEventoUsuarioRepository  _eventoUsuarioRepository;

    public AuthService(IUsuarioRepository usuarioRepository, IGenerateToken generateToken, IEventoUsuarioRepository  eventoUsuarioRepository)
    {
      _usuarioRepository = usuarioRepository;
      _generateToken = generateToken;
      _eventoUsuarioRepository = eventoUsuarioRepository;
    }

    public string Autenticar(string? login, string? senha, string? Key, string? issuer)
    {
      var usuarioExistente =  _usuarioRepository.Get(x => x.Email == login && x.Senha == senha).FirstOrDefault();

      if (usuarioExistente == null)
      {
        _eventoUsuarioRepository.Registrar(new EventoUsuario
        (
          tipo :TipoEventoUsuarioEnum.LoginFalha.ToString(),
          email : login?.Trim().ToLowerInvariant()
        ));

        throw new InvalidCredentialException("Usuário e/ou senha invalido(s).");
      }

      var token = _generateToken.Autenticar(usuarioExistente, Key, issuer);

      _eventoUsuarioRepository.Registrar(new EventoUsuario
      (
        tipo : TipoEventoUsuarioEnum.LoginSucesso.ToString(),
        usuarioId  : usuarioExistente.Id,
        email : usuarioExistente.Email?.ToLowerInvariant()
      ));

      return token.ToString();
    }
  }
}
