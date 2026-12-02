using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Application.ProfesionalesSalud.DTOs;
using Optica.Application.Trabajadores;
using Optica.Domain.Entities;

namespace Optica.Application.ProfesionalesSalud;

public class ProfesionalSaludService
{
    private readonly IProfesionalSaludRepository _repositorio;
    private readonly IOrganizacionRepository _organizaciones;
    private readonly ITrabajadorRepository _trabajadores;

    public ProfesionalSaludService(
        IProfesionalSaludRepository repositorio,
        IOrganizacionRepository organizaciones,
        ITrabajadorRepository trabajadores)
    {
        _repositorio = repositorio;
        _organizaciones = organizaciones;
        _trabajadores = trabajadores;
    }

    public async Task<IReadOnlyList<ProfesionalSaludDto>> ListarAsync(
        int organizacionId, bool incluirInactivos, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var profesionales = await _repositorio.ListarAsync(organizacionId, incluirInactivos, ct);

        return profesionales.Select(AMapear).ToList();
    }

    public async Task<ProfesionalSaludDto> ObtenerAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var profesional = await ObtenerProfesionalAsync(organizacionId, id, ct);

        return AMapear(profesional);
    }

    public async Task<ProfesionalSaludDto> CrearAsync(
        int organizacionId, int trabajadorId, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var trabajador = await _trabajadores.ObtenerPorIdAsync(organizacionId, trabajadorId, ct);

        if (trabajador is null)
        {
            throw new NoEncontradoException($"No se encontró el trabajador con id {trabajadorId}.");
        }

        if (await _repositorio.ExisteTrabajadorAsync(organizacionId, trabajadorId, ct))
        {
            throw new ConflictoException("El trabajador ya está registrado como profesional de salud.");
        }

        var profesional = ProfesionalSalud.Crear(organizacionId, trabajadorId, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(profesional, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(profesional);
    }

    public async Task DesactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var profesional = await ObtenerProfesionalAsync(organizacionId, id, ct);
        profesional.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var profesional = await ObtenerProfesionalAsync(organizacionId, id, ct);
        profesional.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task AsegurarOrganizacionAsync(int organizacionId, CancellationToken ct)
    {
        var organizacion = await _organizaciones.ObtenerPorIdAsync(organizacionId, ct);

        if (organizacion is null)
        {
            throw new NoEncontradoException($"No se encontró la organización con id {organizacionId}.");
        }
    }

    private async Task<ProfesionalSalud> ObtenerProfesionalAsync(
        int organizacionId, int id, CancellationToken ct)
    {
        var profesional = await _repositorio.ObtenerPorIdAsync(organizacionId, id, ct);

        if (profesional is null)
        {
            throw new NoEncontradoException($"No se encontró el profesional de salud con id {id}.");
        }

        return profesional;
    }

    private static ProfesionalSaludDto AMapear(ProfesionalSalud profesional)
    {
        return new ProfesionalSaludDto(
            profesional.Id,
            profesional.OrganizacionId,
            profesional.TrabajadorId,
            profesional.Activo,
            profesional.FechaCreacion);
    }
}
