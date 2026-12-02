using Optica.Application.PlatformAuthentication;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class FakeTokenGenerator : ITokenGenerator
{
    public PlatformUser? UltimoUsuario { get; private set; }

    public Usuario? UltimoUsuarioOrganizacion { get; private set; }

    public int? UltimaTiendaId { get; private set; }

    public TokenAcceso Generar(PlatformUser usuario)
    {
        UltimoUsuario = usuario;
        return new TokenAcceso($"token-{usuario.Id}", 3600);
    }

    public TokenAcceso Generar(Usuario usuario)
    {
        UltimoUsuarioOrganizacion = usuario;
        return new TokenAcceso($"token-org-{usuario.Id}", 3600);
    }

    public TokenAcceso Generar(Usuario usuario, int tiendaId)
    {
        UltimoUsuarioOrganizacion = usuario;
        UltimaTiendaId = tiendaId;
        return new TokenAcceso($"token-org-{usuario.Id}", 3600);
    }
}
