using Optica.Application.Common.Exceptions;
using Optica.Application.UsuarioRoles;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class UsuarioRolServiceTests
{
    private readonly UsuarioRolRepositorioFake _asignaciones = new();
    private readonly UsuarioRepositorioFake _usuarios = new();
    private readonly RolRepositorioFake _roles = new();
    private readonly UsuarioRolService _servicio;

    private int _contador;

    public UsuarioRolServiceTests()
    {
        _servicio = new UsuarioRolService(_asignaciones, _usuarios, _roles);
    }

    private Usuario SembrarUsuario(int organizacionId, bool activo = true)
    {
        _contador++;
        var usuario = Usuario.Crear(
            organizacionId, $"user{_contador}", $"user{_contador}@optica.test", "hash", "Nombre", DateTimeOffset.UtcNow);

        if (!activo)
        {
            usuario.Desactivar();
        }

        _usuarios.Sembrar(usuario);
        return usuario;
    }

    private Rol SembrarRol(int organizacionId, bool activo = true, string nombre = "Vendedor")
    {
        var rol = Rol.Crear(organizacionId, nombre, null, DateTimeOffset.UtcNow);
        if (!activo)
        {
            rol.Desactivar();
        }

        _roles.Sembrar(rol);
        return rol;
    }

    [Fact]
    public async Task Asignar_ConUsuarioYRolValidos_CreaLaAsignacion()
    {
        var usuario = SembrarUsuario(1);
        var rol = SembrarRol(1);

        var dto = await _servicio.AsignarAsync(1, usuario.Id, rol.Id);

        Assert.True(dto.Id > 0);
        Assert.Equal(usuario.Id, dto.UsuarioId);
        Assert.Equal(rol.Id, dto.RolId);
    }

    [Fact]
    public async Task Asignar_ConUsuarioInexistente_LanzaNoEncontradoException()
    {
        var rol = SembrarRol(1);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.AsignarAsync(1, 999, rol.Id));
    }

    [Fact]
    public async Task Asignar_ConRolInexistente_LanzaNoEncontradoException()
    {
        var usuario = SembrarUsuario(1);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.AsignarAsync(1, usuario.Id, 999));
    }

    [Fact]
    public async Task Asignar_UsuarioDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var usuario = SembrarUsuario(1);
        var rol = SembrarRol(2);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.AsignarAsync(1, usuario.Id, rol.Id));
    }

    [Fact]
    public async Task Asignar_ConUsuarioInactivo_LanzaReglaDeDominioException()
    {
        var usuario = SembrarUsuario(1, activo: false);
        var rol = SembrarRol(1);

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.AsignarAsync(1, usuario.Id, rol.Id));
    }

    [Fact]
    public async Task Asignar_ConRolInactivo_LanzaReglaDeDominioException()
    {
        var usuario = SembrarUsuario(1);
        var rol = SembrarRol(1, activo: false);

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.AsignarAsync(1, usuario.Id, rol.Id));
    }

    [Fact]
    public async Task Asignar_AsignacionDuplicada_LanzaConflictoException()
    {
        var usuario = SembrarUsuario(1);
        var rol = SembrarRol(1);
        await _servicio.AsignarAsync(1, usuario.Id, rol.Id);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.AsignarAsync(1, usuario.Id, rol.Id));
    }

    [Fact]
    public async Task ListarRolesDeUsuario_DevuelveSoloLosEfectivosPorDefecto()
    {
        var usuario = SembrarUsuario(1);
        var activo = SembrarRol(1, nombre: "Vendedor");
        var inactivo = SembrarRol(1, nombre: "Supervisor");
        await _servicio.AsignarAsync(1, usuario.Id, activo.Id);
        await _servicio.AsignarAsync(1, usuario.Id, inactivo.Id);
        inactivo.Desactivar();

        var efectivos = await _servicio.ListarRolesDeUsuarioAsync(1, usuario.Id, incluirInactivos: false);
        var todos = await _servicio.ListarRolesDeUsuarioAsync(1, usuario.Id, incluirInactivos: true);

        Assert.Single(efectivos);
        Assert.Equal(activo.Id, efectivos[0].RolId);
        Assert.Equal(2, todos.Count);
    }

    [Fact]
    public async Task ListarRolesDeUsuario_ConUsuarioInactivo_NoDevuelveEfectivos()
    {
        var usuario = SembrarUsuario(1);
        var rol = SembrarRol(1);
        await _servicio.AsignarAsync(1, usuario.Id, rol.Id);
        usuario.Desactivar();

        var efectivos = await _servicio.ListarRolesDeUsuarioAsync(1, usuario.Id, incluirInactivos: false);
        var todos = await _servicio.ListarRolesDeUsuarioAsync(1, usuario.Id, incluirInactivos: true);

        Assert.Empty(efectivos);
        Assert.Single(todos);
    }

    [Fact]
    public async Task ListarRolesDeUsuario_ConUsuarioInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ListarRolesDeUsuarioAsync(1, 999, incluirInactivos: false));
    }

    [Fact]
    public async Task ListarUsuariosDeRol_DevuelveLosUsuariosAsignados()
    {
        var rol = SembrarRol(1);
        var usuarioA = SembrarUsuario(1);
        var usuarioB = SembrarUsuario(1);
        await _servicio.AsignarAsync(1, usuarioA.Id, rol.Id);
        await _servicio.AsignarAsync(1, usuarioB.Id, rol.Id);

        var resultado = await _servicio.ListarUsuariosDeRolAsync(1, rol.Id);

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task ListarUsuariosDeRol_ConRolInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ListarUsuariosDeRolAsync(1, 999));
    }

    [Fact]
    public async Task Retirar_EliminaLaAsignacionSinEliminarUsuarioNiRol()
    {
        var usuario = SembrarUsuario(1);
        var rol = SembrarRol(1);
        await _servicio.AsignarAsync(1, usuario.Id, rol.Id);

        await _servicio.RetirarAsync(1, usuario.Id, rol.Id);

        Assert.Empty(await _servicio.ListarRolesDeUsuarioAsync(1, usuario.Id, incluirInactivos: true));
        Assert.Single(_usuarios.Todos);
        Assert.Single(_roles.Todos);
    }

    [Fact]
    public async Task Retirar_AsignacionInexistente_LanzaNoEncontradoException()
    {
        var usuario = SembrarUsuario(1);
        var rol = SembrarRol(1);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.RetirarAsync(1, usuario.Id, rol.Id));
    }
}
