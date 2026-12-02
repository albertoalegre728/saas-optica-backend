using Optica.Application.Authentication;

namespace Optica.Application.Tests;

internal sealed class UsuarioContextFake : IUsuarioContext
{
    public int? UsuarioId { get; set; } = 1;
    public int? OrganizacionId { get; set; } = 1;
    public int? TiendaId { get; set; }
    public string? Scope { get; set; } = "organizacion";
}
