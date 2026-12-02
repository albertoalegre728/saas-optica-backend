using Optica.Application.Authentication;

namespace Optica.Api.Security;

public class HttpUsuarioContext : IUsuarioContext
{
    private readonly IHttpContextAccessor _accessor;

    public HttpUsuarioContext(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public int? UsuarioId => ObtenerEntero("sub");

    public int? OrganizacionId => ObtenerEntero("organizacion_id");

    public int? TiendaId => ObtenerEntero("tienda_id");

    public string? Scope => _accessor.HttpContext?.User.FindFirst("scope")?.Value;

    private int? ObtenerEntero(string claim)
    {
        var valor = _accessor.HttpContext?.User.FindFirst(claim)?.Value;

        return int.TryParse(valor, out var id) ? id : null;
    }
}
