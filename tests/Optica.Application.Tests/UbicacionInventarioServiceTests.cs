using Optica.Application.Common.Exceptions;
using Optica.Application.UbicacionesInventario;
using Optica.Application.UbicacionesInventario.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class UbicacionInventarioServiceTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly UbicacionInventarioRepositorioFake _ubicaciones = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly UsuarioTiendaRepositorioFake _usuarioTiendas = new();
    private readonly UsuarioContextFake _contexto = new();
    private readonly UbicacionInventarioService _servicio;

    private int _siguienteTienda;

    public UbicacionInventarioServiceTests()
    {
        _contexto.UsuarioId = 10;
        _contexto.OrganizacionId = 1;
        _servicio = new UbicacionInventarioService(
            _ubicaciones, _tiendas, _usuarioTiendas, _contexto);
    }

    private Tienda SembrarTienda(int organizacionId = 1)
    {
        _siguienteTienda++;
        var tienda = Tienda.Crear(
            organizacionId,
            $"Tienda {_siguienteTienda}",
            "Dirección",
            null,
            null,
            Fecha);

        _tiendas.Sembrar(tienda);
        return tienda;
    }

    private void Asignar(int organizacionId, int usuarioId, int tiendaId)
    {
        _usuarioTiendas.Sembrar(UsuarioTienda.Crear(
            organizacionId, usuarioId, tiendaId, Fecha));
    }

    private static CrearUbicacionInventarioDto Solicitud(string nombre = "Vitrina Principal")
    {
        return new CrearUbicacionInventarioDto(nombre);
    }

    [Fact]
    public async Task Crear_ConDatosValidos_NormalizaYActiva()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);

        var dto = await _servicio.CrearAsync(tienda.Id, Solicitud("  Vitrina Principal  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("VITRINA PRINCIPAL", dto.Nombre);
        Assert.Equal(tienda.Id, dto.TiendaId);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConTiendaInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.CrearAsync(999, Solicitud()));
    }

    [Fact]
    public async Task Crear_SinAsignacionDeTienda_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.CrearAsync(tienda.Id, Solicitud()));
    }

    [Fact]
    public async Task Crear_ConTiendaDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda(organizacionId: 2);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.CrearAsync(tienda.Id, Solicitud()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException(string nombre)
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(tienda.Id, Solicitud(nombre)));
    }

    [Fact]
    public async Task Crear_NombreDuplicadoEnLaTienda_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        await _servicio.CrearAsync(tienda.Id, Solicitud());

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(tienda.Id, Solicitud("  vitrina principal ")));
    }

    [Fact]
    public async Task Crear_MismoNombreEnOtraTienda_EsPermitido()
    {
        var tiendaA = SembrarTienda();
        var tiendaB = SembrarTienda();
        Asignar(1, 10, tiendaA.Id);
        Asignar(1, 10, tiendaB.Id);
        await _servicio.CrearAsync(tiendaA.Id, Solicitud());

        var dto = await _servicio.CrearAsync(tiendaB.Id, Solicitud());

        Assert.Equal("VITRINA PRINCIPAL", dto.Nombre);
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        _ubicaciones.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(tienda.Id, Solicitud()));
    }

    [Fact]
    public async Task Listar_DevuelveSoloLasUbicacionesDeLaTiendaYFiltraPorEstado()
    {
        var tiendaA = SembrarTienda();
        var tiendaB = SembrarTienda();
        Asignar(1, 10, tiendaA.Id);
        Asignar(1, 10, tiendaB.Id);
        var activa = await _servicio.CrearAsync(tiendaA.Id, Solicitud("ESTANTE 01"));
        var inactiva = await _servicio.CrearAsync(tiendaA.Id, Solicitud("ESTANTE 02"));
        await _servicio.CrearAsync(tiendaB.Id, Solicitud("ESTANTE 03"));
        await _servicio.DesactivarAsync(tiendaA.Id, inactiva.Id);

        Assert.Equal(2, (await _servicio.ListarAsync(tiendaA.Id, null)).Count);
        Assert.Single(await _servicio.ListarAsync(tiendaA.Id, true));
        var inactivas = await _servicio.ListarAsync(tiendaA.Id, false);
        Assert.Single(inactivas);
        Assert.Equal(inactiva.Id, inactivas[0].Id);
        Assert.Equal(activa.Id, (await _servicio.ListarAsync(tiendaA.Id, true))[0].Id);
    }

    [Fact]
    public async Task Obtener_ExistenteEInexistente()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creada = await _servicio.CrearAsync(tienda.Id, Solicitud());

        var dto = await _servicio.ObtenerAsync(tienda.Id, creada.Id);
        Assert.Equal(creada.Id, dto.Id);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ObtenerAsync(tienda.Id, 999));
    }

    [Fact]
    public async Task Editar_NormalizaYConservaTiendaEstadoYFecha()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creada = await _servicio.CrearAsync(tienda.Id, Solicitud());
        await _servicio.DesactivarAsync(tienda.Id, creada.Id);

        var editada = await _servicio.EditarAsync(
            tienda.Id, creada.Id, new EditarUbicacionInventarioDto("  modulo de lunas  "));

        Assert.Equal("MODULO DE LUNAS", editada.Nombre);
        Assert.Equal(tienda.Id, editada.TiendaId);
        Assert.False(editada.Activo);
        Assert.Equal(creada.FechaCreacion, editada.FechaCreacion);
    }

    [Fact]
    public async Task Editar_ConNombreDuplicado_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        await _servicio.CrearAsync(tienda.Id, Solicitud("ESTANTE 01"));
        var segunda = await _servicio.CrearAsync(tienda.Id, Solicitud("ESTANTE 02"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(
                tienda.Id, segunda.Id, new EditarUbicacionInventarioDto("estante 01")));
    }

    [Fact]
    public async Task Editar_ConservandoElMismoNombre_EsPermitido()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creada = await _servicio.CrearAsync(tienda.Id, Solicitud("ESTANTE 01"));

        var editada = await _servicio.EditarAsync(
            tienda.Id, creada.Id, new EditarUbicacionInventarioDto("ESTANTE 01"));

        Assert.Equal("ESTANTE 01", editada.Nombre);
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(
                tienda.Id, 999, new EditarUbicacionInventarioDto("ESTANTE 01")));
    }

    [Fact]
    public async Task DesactivarYReactivar_SonIdempotentesYSinCambiarFecha()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creada = await _servicio.CrearAsync(tienda.Id, Solicitud());

        await _servicio.DesactivarAsync(tienda.Id, creada.Id);
        await _servicio.DesactivarAsync(tienda.Id, creada.Id);
        var desactivada = await _servicio.ObtenerAsync(tienda.Id, creada.Id);
        Assert.False(desactivada.Activo);
        Assert.Equal(creada.FechaCreacion, desactivada.FechaCreacion);

        await _servicio.ReactivarAsync(tienda.Id, creada.Id);
        await _servicio.ReactivarAsync(tienda.Id, creada.Id);
        Assert.True((await _servicio.ObtenerAsync(tienda.Id, creada.Id)).Activo);
    }

    [Fact]
    public async Task Listar_SinAsignacion_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.ListarAsync(tienda.Id, null));
    }

    [Fact]
    public async Task OperacionesDeOtraTienda_LanzanNoEncontradoException()
    {
        var tienda = SembrarTienda();
        Asignar(1, 10, tienda.Id);
        var creada = await _servicio.CrearAsync(tienda.Id, Solicitud());
        var otraTienda = SembrarTienda();
        Asignar(1, 10, otraTienda.Id);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ObtenerAsync(otraTienda.Id, creada.Id));
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.DesactivarAsync(otraTienda.Id, creada.Id));
    }
}
