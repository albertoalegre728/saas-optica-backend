using Optica.Application.Common.Exceptions;
using Optica.Application.CorrelativosVenta;
using Optica.Application.CorrelativosVenta.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class CorrelativoVentaServiceTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly CorrelativoVentaRepositorioFake _correlativos = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly UsuarioTiendaRepositorioFake _usuarioTiendas = new();
    private readonly UsuarioContextFake _contexto = new();
    private readonly CorrelativoVentaService _servicio;

    private int _siguienteTienda;

    public CorrelativoVentaServiceTests()
    {
        _contexto.UsuarioId = 10;
        _contexto.OrganizacionId = 1;
        _servicio = new CorrelativoVentaService(
            _correlativos, _tiendas, _usuarioTiendas, _contexto);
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

    private static CrearCorrelativoVentaDto Solicitud(
        int tiendaId, string serie = "V001", long numeroInicial = 100)
    {
        return new CrearCorrelativoVentaDto(tiendaId, serie, numeroInicial);
    }

    [Fact]
    public async Task Crear_ConDatosValidos_CreaConfiguracionActiva()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);

        var dto = await _servicio.CrearAsync(Solicitud(tienda.Id));

        Assert.True(dto.Id > 0);
        Assert.Equal(tienda.Id, dto.TiendaId);
        Assert.Equal("V001", dto.Serie);
        Assert.Equal(99, dto.UltimoNumero);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConTiendaInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.CrearAsync(Solicitud(999)));
    }

    [Fact]
    public async Task Crear_ConTiendaDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda(organizacionId: 2);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.CrearAsync(Solicitud(tienda.Id)));
    }

    [Fact]
    public async Task Crear_SinAsignacionDeTienda_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.CrearAsync(Solicitud(tienda.Id)));
    }

    [Fact]
    public async Task Crear_SegundaConfiguracionParaLaMismaTienda_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        await _servicio.CrearAsync(Solicitud(tienda.Id));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud(tienda.Id, "V002", 1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Crear_ConSerieVacia_LanzaReglaDeDominioException(string serie)
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(Solicitud(tienda.Id, serie)));
    }

    [Fact]
    public async Task Crear_ConSerieDemasiadoLarga_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(Solicitud(tienda.Id, new string('V', 21))));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Crear_ConNumeroInicialInvalido_LanzaReglaDeDominioException(long numero)
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(Solicitud(tienda.Id, "V001", numero)));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        _correlativos.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud(tienda.Id)));
    }

    [Fact]
    public async Task ObtenerPorTienda_ExistenteEInexistente()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creado = await _servicio.CrearAsync(Solicitud(tienda.Id));

        Assert.Equal(creado.Id, (await _servicio.ObtenerPorTiendaAsync(tienda.Id)).Id);

        var otraTienda = SembrarTienda();
        Asignar(1, 10, otraTienda.Id);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ObtenerPorTiendaAsync(otraTienda.Id));
    }

    [Fact]
    public async Task ObtenerPorTienda_SinAsignacion_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.ObtenerPorTiendaAsync(tienda.Id));
    }

    [Fact]
    public async Task EditarSerie_ConservaUltimoNumeroEstadoYFecha()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creado = await _servicio.CrearAsync(Solicitud(tienda.Id));
        await _servicio.DesactivarAsync(creado.Id);

        var editado = await _servicio.EditarSerieAsync(
            creado.Id, new EditarCorrelativoVentaDto("  V002  "));

        Assert.Equal("V002", editado.Serie);
        Assert.Equal(creado.UltimoNumero, editado.UltimoNumero);
        Assert.False(editado.Activo);
        Assert.Equal(creado.FechaCreacion, editado.FechaCreacion);
    }

    [Fact]
    public async Task EditarSerie_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarSerieAsync(
                999, new EditarCorrelativoVentaDto("V002")));
    }

    [Fact]
    public async Task EditarSerie_SinAsignacion_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creado = await _servicio.CrearAsync(Solicitud(tienda.Id));
        _contexto.UsuarioId = 11;

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.EditarSerieAsync(
                creado.Id, new EditarCorrelativoVentaDto("V002")));
    }

    [Fact]
    public async Task DesactivarYReactivar_ConservanUltimoNumero()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creado = await _servicio.CrearAsync(Solicitud(tienda.Id));

        await _servicio.DesactivarAsync(creado.Id);
        var desactivado = await _servicio.ObtenerPorTiendaAsync(tienda.Id);
        Assert.False(desactivado.Activo);
        Assert.Equal(creado.UltimoNumero, desactivado.UltimoNumero);

        await _servicio.ReactivarAsync(creado.Id);
        var reactivado = await _servicio.ObtenerPorTiendaAsync(tienda.Id);
        Assert.True(reactivado.Activo);
        Assert.Equal(creado.UltimoNumero, reactivado.UltimoNumero);
    }
}
