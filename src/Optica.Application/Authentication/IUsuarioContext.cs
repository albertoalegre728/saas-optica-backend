namespace Optica.Application.Authentication;

public interface IUsuarioContext
{
    int? UsuarioId { get; }

    int? OrganizacionId { get; }

    int? TiendaId { get; }

    string? Scope { get; }
}
