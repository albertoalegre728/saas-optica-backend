using Optica.Application.PlatformAuthentication.DTOs;
using Optica.Application.PlatformUsers;

namespace Optica.Application.PlatformAuthentication;

public class PlatformAuthenticationService
{
    private readonly IPlatformUserRepository _repositorio;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenGenerator _tokenGenerator;

    public PlatformAuthenticationService(
        IPlatformUserRepository repositorio,
        IPasswordHasher passwordHasher,
        ITokenGenerator tokenGenerator)
    {
        _repositorio = repositorio;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
    }

    public async Task<TokenAcceso?> AutenticarAsync(LoginPlatformUserDto solicitud, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(solicitud.Username) || string.IsNullOrWhiteSpace(solicitud.Password))
        {
            return null;
        }

        var usuario = await _repositorio.ObtenerPorUsernameAsync(solicitud.Username.Trim(), ct);

        if (usuario is null || !usuario.Activo)
        {
            return null;
        }

        if (!_passwordHasher.Verificar(solicitud.Password, usuario.PasswordHash))
        {
            return null;
        }

        return _tokenGenerator.Generar(usuario);
    }
}
