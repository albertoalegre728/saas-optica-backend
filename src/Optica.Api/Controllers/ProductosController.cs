using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Productos;
using Optica.Application.Productos.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/productos")]
public class ProductosController : ControllerBase
{
    private readonly ProductoService _servicio;

    public ProductosController(ProductoService servicio)
    {
        _servicio = servicio;
    }

    [HttpPost("lunas")]
    public async Task<ActionResult<ProductoRegistradoDto>> RegistrarLuna(
        [FromBody] RegistrarLunaDto solicitud, CancellationToken ct)
    {
        var producto = await _servicio.RegistrarLunaAsync(solicitud, ct);

        return Created($"/api/productos/{producto.Id}", producto);
    }

    [HttpPost("monturas")]
    public async Task<ActionResult<ProductoRegistradoDto>> RegistrarMontura(
        [FromBody] RegistrarMonturaDto solicitud, CancellationToken ct)
    {
        var producto = await _servicio.RegistrarMonturaAsync(solicitud, ct);

        return Created($"/api/productos/{producto.Id}", producto);
    }

    [HttpPost("lentes-contacto")]
    public async Task<ActionResult<ProductoRegistradoDto>> RegistrarLenteContacto(
        [FromBody] RegistrarLenteContactoDto solicitud, CancellationToken ct)
    {
        var producto = await _servicio.RegistrarLenteContactoAsync(solicitud, ct);

        return Created($"/api/productos/{producto.Id}", producto);
    }

    [HttpPost("accesorios")]
    public async Task<ActionResult<ProductoRegistradoDto>> RegistrarAccesorio(
        [FromBody] RegistrarAccesorioDto solicitud, CancellationToken ct)
    {
        var producto = await _servicio.RegistrarAccesorioAsync(solicitud, ct);

        return Created($"/api/productos/{producto.Id}", producto);
    }
}
