using Optica.Application.Common.Exceptions;
using Optica.Application.UsuarioTiendas;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class UsuarioTiendaServiceTests
{
    private readonly UsuarioTiendaRepositorioFake _asignaciones = new();
    private readonly UsuarioRepositorioFake _usuarios = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly UsuarioTiendaService _servicio;

    private int _contadorUsuario;
    private int _contadorTienda;

    public UsuarioTiendaServiceTests()
    {
        _servicio = new UsuarioTiendaService(_asignaciones, _usuarios, _tiendas);
    }

    private Usuario SembrarUsuario(int organizacionId, bool activo = true)
    {
        _contadorUsuario++;
        var usuario = Usuario.Crear(
            organizacionId,
            $"user{_contadorUsuario}",
            $"user{_contadorUsuario}@optica.test",
            "hash",
            "Nombre",
            DateTimeOffset.UtcNow);

        if (!activo)
        {
            usuario.Desactivar();
        }

        _usuarios.Sembrar(usuario);
        return usuario;
    }

    private Tienda SembrarTienda(int organizacionId, bool activo = true)
    {
        _contadorTienda++;
        var tienda = Tienda.Crear(
            organizacionId,
            $"Tienda {_contadorTienda}",
            "Dirección",
            null,
            null,
            DateTimeOffset.UtcNow);

        if (!activo)
        {
            tienda.Desactivar();
        }

        _tiendas.Sembrar(tienda);
        return tienda;
    }

    [Fact]
    public async Task Asignar_ConUsuarioYTiendaValidos_CreaLaAsignacion()
    {
        var usuario = SembrarUsuario(1);
        var tienda = SembrarTienda(1);

        var dto = await _servicio.AsignarAsync(1, usuario.Id, tienda.Id);

        Assert.True(dto.Id > 0);
        Assert.Equal(usuario.Id, dto.UsuarioId);
        Assert.Equal(tienda.Id, dto.TiendaId);
    }

    [Fact]
    public async Task Asignar_ConUsuarioInexistente_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda(1);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.AsignarAsync(1, 999, tienda.Id));
    }

    [Fact]
    public async Task Asignar_ConTiendaInexistente_LanzaNoEncontradoException()
    {
        var usuario = SembrarUsuario(1);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.AsignarAsync(1, usuario.Id, 999));
    }

    [Fact]
    public async Task Asignar_ConUsuarioDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var usuario = SembrarUsuario(2);
        var tienda = SembrarTienda(1);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AsignarAsync(1, usuario.Id, tienda.Id));
    }

    [Fact]
    public async Task Asignar_ConTiendaDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var usuario = SembrarUsuario(1);
        var tienda = SembrarTienda(2);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AsignarAsync(1, usuario.Id, tienda.Id));
    }

    [Fact]
    public async Task Asignar_ConUsuarioInactivo_LanzaReglaDeDominioException()
    {
        var usuario = SembrarUsuario(1, activo: false);
        var tienda = SembrarTienda(1);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.AsignarAsync(1, usuario.Id, tienda.Id));
    }

    [Fact]
    public async Task Asignar_ConTiendaInactiva_LanzaReglaDeDominioException()
    {
        var usuario = SembrarUsuario(1);
        var tienda = SembrarTienda(1, activo: false);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.AsignarAsync(1, usuario.Id, tienda.Id));
    }

    [Fact]
    public async Task Asignar_AsignacionDuplicada_LanzaConflictoException()
    {
        var usuario = SembrarUsuario(1);
        var tienda = SembrarTienda(1);
        await _servicio.AsignarAsync(1, usuario.Id, tienda.Id);

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.AsignarAsync(1, usuario.Id, tienda.Id));
    }

    [Fact]
    public async Task Asignar_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var usuario = SembrarUsuario(1);
        var tienda = SembrarTienda(1);
        _asignaciones.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.AsignarAsync(1, usuario.Id, tienda.Id));
    }

    [Fact]
    public async Task Listar_DevuelveSoloLasTiendasDelUsuarioYOrganizacion()
    {
        var usuarioA = SembrarUsuario(1);
        var usuarioB = SembrarUsuario(1);
        var tiendaA = SembrarTienda(1);
        var tiendaB = SembrarTienda(1);
        await _servicio.AsignarAsync(1, usuarioA.Id, tiendaA.Id);
        await _servicio.AsignarAsync(1, usuarioB.Id, tiendaB.Id);

        var resultado = await _servicio.ListarAsync(1, usuarioA.Id);

        Assert.Single(resultado);
        Assert.Equal(tiendaA.Id, resultado[0].TiendaId);
    }

    [Fact]
    public async Task Listar_UsuarioSinTiendas_DevuelveListaVacia()
    {
        var usuario = SembrarUsuario(1);

        Assert.Empty(await _servicio.ListarAsync(1, usuario.Id));
    }

    [Fact]
    public async Task Listar_ConUsuarioInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ListarAsync(1, 999));
    }

    [Fact]
    public async Task Retirar_EliminaSoloLaAsignacion()
    {
        var usuario = SembrarUsuario(1);
        var tienda = SembrarTienda(1);
        await _servicio.AsignarAsync(1, usuario.Id, tienda.Id);

        await _servicio.RetirarAsync(1, usuario.Id, tienda.Id);

        Assert.Empty(await _servicio.ListarAsync(1, usuario.Id));
        Assert.Single(_usuarios.Todos);
        Assert.Single(_tiendas.Todos);
    }

    [Fact]
    public async Task Retirar_AsignacionInexistente_LanzaNoEncontradoException()
    {
        var usuario = SembrarUsuario(1);
        var tienda = SembrarTienda(1);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.RetirarAsync(1, usuario.Id, tienda.Id));
    }

    [Fact]
    public async Task Retirar_AsignacionDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var usuario = SembrarUsuario(1);
        var tienda = SembrarTienda(1);
        await _servicio.AsignarAsync(1, usuario.Id, tienda.Id);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.RetirarAsync(2, usuario.Id, tienda.Id));
    }
}
