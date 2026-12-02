using Optica.Domain.Entities;

namespace Optica.Application.PlatformAuthentication;

public interface ITokenGenerator
{
    TokenAcceso Generar(PlatformUser usuario);

    TokenAcceso Generar(Usuario usuario);

    TokenAcceso Generar(Usuario usuario, int tiendaId);
}
