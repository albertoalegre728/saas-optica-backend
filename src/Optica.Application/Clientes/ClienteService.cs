using Optica.Application.Clientes.DTOs;
using Optica.Application.Common.Exceptions;
using Optica.Application.Ocupaciones;
using Optica.Application.Organizaciones;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Clientes;

public class ClienteService
{
    private readonly IClienteRepository _repositorio;
    private readonly IOrganizacionRepository _organizaciones;
    private readonly IOcupacionRepository _ocupaciones;

    public ClienteService(
        IClienteRepository repositorio,
        IOrganizacionRepository organizaciones,
        IOcupacionRepository ocupaciones)
    {
        _repositorio = repositorio;
        _organizaciones = organizaciones;
        _ocupaciones = ocupaciones;
    }

    public async Task<IReadOnlyList<ClienteDto>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var clientes = await _repositorio.ListarAsync(organizacionId, activo, ct);

        return clientes.Select(AMapear).ToList();
    }

    public async Task<ClienteDto> ObtenerAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var cliente = await ObtenerClienteAsync(organizacionId, id, ct);

        return AMapear(cliente);
    }

    public async Task<ClienteDto> CrearAsync(
        int organizacionId, CrearClienteDto solicitud, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var tipoCliente = solicitud.TipoCliente
            ?? throw new ReglaDeDominioException("El tipo de cliente es obligatorio.");
        var tipoDocumento = solicitud.TipoDocumento
            ?? throw new ReglaDeDominioException("El tipo de documento es obligatorio.");

        var numeroDocumento = Cliente.NormalizarNumeroDocumento(tipoDocumento, solicitud.NumeroDocumento);

        await AsegurarDocumentoDisponibleAsync(organizacionId, tipoDocumento, numeroDocumento, null, ct);
        await AsegurarOcupacionAsync(tipoCliente, solicitud.OcupacionId, ct);

        var cliente = Cliente.Crear(
            organizacionId,
            tipoCliente,
            tipoDocumento,
            numeroDocumento,
            solicitud.Nombres,
            solicitud.ApellidoPaterno,
            solicitud.ApellidoMaterno,
            solicitud.FechaNacimiento,
            solicitud.OcupacionId,
            solicitud.Sexo,
            solicitud.RazonSocial,
            solicitud.Direccion,
            solicitud.Telefono,
            solicitud.Celular,
            solicitud.Email,
            DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(cliente, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(cliente);
    }

    public async Task<ClienteDto> EditarAsync(
        int organizacionId, int id, EditarClienteDto solicitud, CancellationToken ct = default)
    {
        var cliente = await ObtenerClienteAsync(organizacionId, id, ct);

        var tipoCliente = solicitud.TipoCliente
            ?? throw new ReglaDeDominioException("El tipo de cliente es obligatorio.");
        var tipoDocumento = solicitud.TipoDocumento
            ?? throw new ReglaDeDominioException("El tipo de documento es obligatorio.");

        var numeroDocumento = Cliente.NormalizarNumeroDocumento(tipoDocumento, solicitud.NumeroDocumento);

        await AsegurarDocumentoDisponibleAsync(organizacionId, tipoDocumento, numeroDocumento, id, ct);
        await AsegurarOcupacionAsync(tipoCliente, solicitud.OcupacionId, ct);

        cliente.Editar(
            tipoCliente,
            tipoDocumento,
            numeroDocumento,
            solicitud.Nombres,
            solicitud.ApellidoPaterno,
            solicitud.ApellidoMaterno,
            solicitud.FechaNacimiento,
            solicitud.OcupacionId,
            solicitud.Sexo,
            solicitud.RazonSocial,
            solicitud.Direccion,
            solicitud.Telefono,
            solicitud.Celular,
            solicitud.Email);

        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(cliente);
    }

    public async Task DesactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var cliente = await ObtenerClienteAsync(organizacionId, id, ct);
        cliente.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var cliente = await ObtenerClienteAsync(organizacionId, id, ct);
        cliente.Activar();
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

    private async Task<Cliente> ObtenerClienteAsync(int organizacionId, int id, CancellationToken ct)
    {
        var cliente = await _repositorio.ObtenerPorIdAsync(organizacionId, id, ct);

        if (cliente is null)
        {
            throw new NoEncontradoException($"No se encontró el cliente con id {id}.");
        }

        return cliente;
    }

    private async Task AsegurarDocumentoDisponibleAsync(
        int organizacionId, TipoDocumento tipoDocumento, string numeroDocumento,
        int? excluirId, CancellationToken ct)
    {
        if (await _repositorio.ExisteDocumentoAsync(organizacionId, tipoDocumento, numeroDocumento, excluirId, ct))
        {
            throw new ConflictoException(
                "Ya existe un cliente con el mismo documento en la organización.");
        }
    }

    private async Task AsegurarOcupacionAsync(TipoCliente tipoCliente, int? ocupacionId, CancellationToken ct)
    {
        if (tipoCliente != TipoCliente.PERSONA_NATURAL || ocupacionId is null)
        {
            return;
        }

        var ocupacion = await _ocupaciones.ObtenerPorIdAsync(ocupacionId.Value, ct);

        if (ocupacion is null)
        {
            throw new NoEncontradoException($"No se encontró la ocupación con id {ocupacionId.Value}.");
        }

        if (!ocupacion.Activo)
        {
            throw new ReglaDeDominioException("La ocupación seleccionada no está activa.");
        }
    }

    private static ClienteDto AMapear(Cliente cliente)
    {
        return new ClienteDto(
            cliente.Id,
            cliente.OrganizacionId,
            cliente.TipoCliente,
            cliente.TipoDocumento,
            cliente.NumeroDocumento,
            cliente.Nombres,
            cliente.ApellidoPaterno,
            cliente.ApellidoMaterno,
            cliente.FechaNacimiento,
            cliente.OcupacionId,
            cliente.Sexo,
            cliente.RazonSocial,
            cliente.Direccion,
            cliente.Telefono,
            cliente.Celular,
            cliente.Email,
            cliente.Activo,
            cliente.FechaCreacion);
    }
}
