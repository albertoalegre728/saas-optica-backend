using Optica.Application.Common.Exceptions;
using Optica.Application.SesionesCaja;
using Optica.Application.SesionesCaja.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class SesionCajaServiceTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly SesionCajaRepositorioFake _sesiones = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly TrabajadorRepositorioFake _trabajadores = new();
    private readonly UsuarioTiendaRepositorioFake _usuarioTiendas = new();
    private readonly UsuarioContextFake _contexto = new();
    private readonly SesionCajaService _servicio;

    private int _siguienteTienda;

    public SesionCajaServiceTests()
    {
        _contexto.UsuarioId = 10;
        _contexto.OrganizacionId = 1;
        _servicio = new SesionCajaService(
            _sesiones, _tiendas, _trabajadores, _usuarioTiendas, _contexto);
    }

    private Tienda SembrarTienda(int organizacionId = 1)
    {
        _siguienteTienda++;
        var tienda = Tienda.Crear(
            organizacionId, $"Tienda {_siguienteTienda}", "Dirección", null, null, Fecha);
        _tiendas.Sembrar(tienda);
        return tienda;
    }

    private void Asignar(int organizacionId, int usuarioId, int tiendaId)
    {
        _usuarioTiendas.Sembrar(UsuarioTienda.Crear(
            organizacionId, usuarioId, tiendaId, Fecha));
    }

    private Trabajador SembrarTrabajador(int organizacionId = 1, bool activo = true)
    {
        var trabajador = Trabajador.Crear(
            organizacionId,
            TipoDocumentoTrabajador.DNI,
            "12345678",
            "Juan",
            "Pérez",
            "Gómez",
            null,
            null,
            null,
            null,
            null,
            "Cajero",
            null,
            new DateOnly(2024, 1, 1),
            Fecha);

        if (!activo)
        {
            trabajador.Desactivar(new DateOnly(2026, 1, 1));
        }

        _trabajadores.Sembrar(trabajador);
        return trabajador;
    }

    private static AbrirSesionCajaDto Solicitud(
        int tiendaId, int trabajadorId, decimal efectivo = 100m)
    {
        return new AbrirSesionCajaDto(tiendaId, trabajadorId, efectivo, "  turno mañana  ");
    }

    [Fact]
    public async Task Abrir_ConDatosValidos_CreaSesionAbierta()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();

        var dto = await _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id));

        Assert.True(dto.Id > 0);
        Assert.Equal(tienda.Id, dto.TiendaId);
        Assert.Equal(trabajador.Id, dto.TrabajadorId);
        Assert.Equal(10, dto.UsuarioAperturaId);
        Assert.Equal(100m, dto.EfectivoApertura);
        Assert.Equal("turno mañana", dto.Observacion);
        Assert.Null(dto.FechaCierre);
        Assert.Null(dto.EfectivoContado);
        Assert.Null(dto.UsuarioCierreId);
    }

    [Fact]
    public async Task Abrir_ConTiendaInexistente_LanzaNoEncontradoException()
    {
        var trabajador = SembrarTrabajador();

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AbrirAsync(Solicitud(999, trabajador.Id)));
    }

    [Fact]
    public async Task Abrir_ConTiendaDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda(organizacionId: 2);
        var trabajador = SembrarTrabajador();

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id)));
    }

    [Fact]
    public async Task Abrir_SinAsignacionDeTienda_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();
        var trabajador = SembrarTrabajador();

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id)));
    }

    [Fact]
    public async Task Abrir_ConTrabajadorInexistente_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AbrirAsync(Solicitud(tienda.Id, 999)));
    }

    [Fact]
    public async Task Abrir_ConTrabajadorInactivo_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador(activo: false);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id)));
    }

    [Fact]
    public async Task Abrir_ConEfectivoNegativo_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id, -1m)));
    }

    [Fact]
    public async Task Abrir_CuandoYaHaySesionAbierta_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        await _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id)));
    }

    [Fact]
    public async Task Abrir_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        _sesiones.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id)));
    }

    [Fact]
    public async Task Listar_SoloDevuelveSesionesDeTiendasAutorizadas()
    {
        var tiendaA = SembrarTienda();
        var tiendaB = SembrarTienda();
        var tiendaC = SembrarTienda();
        Asignar(1, 10, tiendaA.Id);
        Asignar(1, 10, tiendaB.Id);
        var trabajador = SembrarTrabajador();
        await _servicio.AbrirAsync(Solicitud(tiendaA.Id, trabajador.Id, 10m));
        await _servicio.AbrirAsync(Solicitud(tiendaB.Id, trabajador.Id, 20m));
        _sesiones.Sembrar(SesionCaja.Abrir(
            tiendaC.Id, trabajador.Id, 99, 30m, null, Fecha));

        var todas = await _servicio.ListarAsync(null, null, null, null);
        Assert.Equal(2, todas.Count);
        Assert.DoesNotContain(todas, s => s.TiendaId == tiendaC.Id);

        var porTienda = await _servicio.ListarAsync(tiendaA.Id, null, null, null);
        Assert.Single(porTienda);
        Assert.Equal(tiendaA.Id, porTienda[0].TiendaId);

        var abiertas = await _servicio.ListarAsync(null, null, null, true);
        Assert.Equal(2, abiertas.Count);
        var cerradas = await _servicio.ListarAsync(null, null, null, false);
        Assert.Empty(cerradas);
    }

    [Fact]
    public async Task Listar_ConTiendaNoAutorizada_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.ListarAsync(tienda.Id, null, null, null));
    }

    [Fact]
    public async Task Listar_SinAsignaciones_DevuelveListaVacia()
    {
        Assert.Empty(await _servicio.ListarAsync(null, null, null, null));
    }

    [Fact]
    public async Task Obtener_ExistenteDeTiendaAutorizada_DevuelveLaSesion()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var creada = await _servicio.AbrirAsync(Solicitud(tienda.Id, trabajador.Id));

        var dto = await _servicio.ObtenerAsync(creada.Id);

        Assert.Equal(creada.Id, dto.Id);
        Assert.Empty(dto.Detalles);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Obtener_DeTiendaNoAutorizada_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda();
        var trabajador = SembrarTrabajador();
        _sesiones.Sembrar(SesionCaja.Abrir(
            tienda.Id, trabajador.Id, 99, 10m, null, Fecha));

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ObtenerAsync(_sesiones.Sesiones.Single().Id));
    }
}
