using Optica.Application.Authentication.DTOs;
using Optica.Application.Organizaciones;
using Optica.Application.PlatformAuthentication;
using Optica.Application.PlatformUsers;
using Optica.Application.Usuarios;

namespace Optica.Application.Authentication;

public class OrganizacionAuthenticationService
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IOrganizacionRepository _organizaciones;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenGenerator _tokenGenerator;
    private readonly TiendaSeleccionService _tiendaSeleccion;

    public OrganizacionAuthenticationService(
        IUsuarioRepository usuarios,
        IOrganizacionRepository organizaciones,
        IPasswordHasher passwordHasher,
        ITokenGenerator tokenGenerator,
        TiendaSeleccionService tiendaSeleccion)
    {
        _usuarios = usuarios;
        _organizaciones = organizaciones;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
        _tiendaSeleccion = tiendaSeleccion;
    }

    public async Task<TokenAcceso?> AutenticarAsync(
        LoginUsuarioDto solicitud, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(solicitud.Username) || string.IsNullOrWhiteSpace(solicitud.Password))
        {
            return null;
        }

        var usuario = await _usuarios.ObtenerPorUsernameAsync(solicitud.Username.Trim(), ct);

        if (usuario is null || !usuario.Activo)
        {
            return null;
        }

        if (!_passwordHasher.Verificar(solicitud.Password, usuario.PasswordHash))
        {
            return null;
        }

        var organizacion = await _organizaciones.ObtenerPorIdAsync(usuario.OrganizacionId, ct);

        if (organizacion is null || !organizacion.Activo)
        {
            return null;
        }

        var tienda = await _tiendaSeleccion.ObtenerTiendaPorDefectoAsync(
            usuario.OrganizacionId, usuario.Id, ct);

        return _tokenGenerator.Generar(usuario, tienda.Id);
    }
}
