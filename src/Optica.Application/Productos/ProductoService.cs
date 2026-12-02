using Optica.Application.Authentication;
using Optica.Application.Common;
using Optica.Application.Common.Exceptions;
using Optica.Application.DisenosLuna;
using Optica.Application.DisenosMontura;
using Optica.Application.Familias;
using Optica.Application.FocalidadesLuna;
using Optica.Application.IndicesRefraccion;
using Optica.Application.Laboratorios;
using Optica.Application.MaterialesLuna;
using Optica.Application.ModelosMontura;
using Optica.Application.Productos.DTOs;
using Optica.Application.Proveedores;
using Optica.Application.TecnologiasLuna;
using Optica.Application.TiposUso;
using Optica.Application.TratamientosLuna;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Productos;

public class ProductoService
{
    private readonly IProductoRepository _productos;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUsuarioContext _contexto;
    private readonly IFamiliaRepository _familias;
    private readonly ILaboratorioRepository _laboratorios;
    private readonly IProveedorRepository _proveedores;
    private readonly IDisenoLunaRepository _disenosLuna;
    private readonly IFocalidadLunaRepository _focalidades;
    private readonly ITecnologiaLunaRepository _tecnologias;
    private readonly IMaterialLunaRepository _materiales;
    private readonly IIndiceRefraccionRepository _indices;
    private readonly ITratamientoLunaRepository _tratamientos;
    private readonly IModeloMonturaRepository _modelos;
    private readonly IDisenoMonturaRepository _disenosMontura;
    private readonly ITipoUsoRepository _tiposUso;

    public ProductoService(
        IProductoRepository productos,
        IUnitOfWork unitOfWork,
        IUsuarioContext contexto,
        IFamiliaRepository familias,
        ILaboratorioRepository laboratorios,
        IProveedorRepository proveedores,
        IDisenoLunaRepository disenosLuna,
        IFocalidadLunaRepository focalidades,
        ITecnologiaLunaRepository tecnologias,
        IMaterialLunaRepository materiales,
        IIndiceRefraccionRepository indices,
        ITratamientoLunaRepository tratamientos,
        IModeloMonturaRepository modelos,
        IDisenoMonturaRepository disenosMontura,
        ITipoUsoRepository tiposUso)
    {
        _productos = productos;
        _unitOfWork = unitOfWork;
        _contexto = contexto;
        _familias = familias;
        _laboratorios = laboratorios;
        _proveedores = proveedores;
        _disenosLuna = disenosLuna;
        _focalidades = focalidades;
        _tecnologias = tecnologias;
        _materiales = materiales;
        _indices = indices;
        _tratamientos = tratamientos;
        _modelos = modelos;
        _disenosMontura = disenosMontura;
        _tiposUso = tiposUso;
    }

    public async Task<ProductoRegistradoDto> RegistrarLunaAsync(
        RegistrarLunaDto solicitud, CancellationToken ct = default)
    {
        var organizacionId = ObtenerOrganizacionId();
        var producto = Producto.Crear(
            solicitud.Codigo, solicitud.Descripcion, solicitud.FamiliaId,
            solicitud.LaboratorioId, organizacionId, DateTimeOffset.UtcNow);

        await ValidarComunAsync(producto, ct);
        await ValidarLunaAsync(solicitud, ct);
        await AsegurarCodigoDisponibleAsync(producto, organizacionId, ct);

        return await RegistrarAsync(
            producto,
            solicitud.PrecioCompra,
            solicitud.PrecioVenta,
            solicitud.ManejaInventario,
            async (productoId, ct2) =>
            {
                var atributo = AtributoLuna.Crear(
                    productoId,
                    solicitud.FocalidadId,
                    solicitud.DisenoLunaId,
                    solicitud.TecnologiaId,
                    solicitud.MaterialId,
                    solicitud.IndiceRefraccionId,
                    solicitud.TratamientoId);

                await _productos.AgregarAtributoLunaAsync(atributo, ct2);
            },
            ct);
    }

    public async Task<ProductoRegistradoDto> RegistrarMonturaAsync(
        RegistrarMonturaDto solicitud, CancellationToken ct = default)
    {
        var organizacionId = ObtenerOrganizacionId();
        var producto = Producto.Crear(
            solicitud.Codigo, solicitud.Descripcion, solicitud.FamiliaId,
            laboratorioId: null, organizacionId, DateTimeOffset.UtcNow);

        await ValidarComunAsync(producto, ct);
        await ValidarMonturaAsync(solicitud, ct);
        await AsegurarCodigoDisponibleAsync(producto, organizacionId, ct);

        return await RegistrarAsync(
            producto,
            solicitud.PrecioCompra,
            solicitud.PrecioVenta,
            solicitud.ManejaInventario,
            async (productoId, ct2) =>
            {
                var atributo = AtributoMontura.Crear(
                    productoId, solicitud.ModeloId, solicitud.DisenoId,
                    solicitud.Color, solicitud.Genero,
                    solicitud.Horizontal, solicitud.Puente, solicitud.Longitud);

                await _productos.AgregarAtributoMonturaAsync(atributo, ct2);
            },
            ct);
    }

    public async Task<ProductoRegistradoDto> RegistrarLenteContactoAsync(
        RegistrarLenteContactoDto solicitud, CancellationToken ct = default)
    {
        var organizacionId = ObtenerOrganizacionId();
        var producto = Producto.Crear(
            solicitud.Codigo, solicitud.Descripcion, solicitud.FamiliaId,
            laboratorioId: null, organizacionId, DateTimeOffset.UtcNow);

        await ValidarComunAsync(producto, ct);
        await ValidarTipoUsoAsync(solicitud.TipoUsoId, ct);
        await AsegurarCodigoDisponibleAsync(producto, organizacionId, ct);

        return await RegistrarAsync(
            producto,
            solicitud.PrecioCompra,
            solicitud.PrecioVenta,
            solicitud.ManejaInventario,
            async (productoId, ct2) =>
            {
                var atributo = AtributoLenteContacto.Crear(productoId, solicitud.TipoUsoId);
                await _productos.AgregarAtributoLenteContactoAsync(atributo, ct2);
            },
            ct);
    }

    public async Task<ProductoRegistradoDto> RegistrarAccesorioAsync(
        RegistrarAccesorioDto solicitud, CancellationToken ct = default)
    {
        var organizacionId = ObtenerOrganizacionId();
        var producto = Producto.Crear(
            solicitud.Codigo, solicitud.Descripcion, solicitud.FamiliaId,
            laboratorioId: null, organizacionId, DateTimeOffset.UtcNow);

        await ValidarComunAsync(producto, ct);
        await AsegurarCodigoDisponibleAsync(producto, organizacionId, ct);

        return await RegistrarAsync(
            producto,
            solicitud.PrecioCompra,
            solicitud.PrecioVenta,
            solicitud.ManejaInventario,
            (_, _) => Task.CompletedTask,
            ct);
    }

    private async Task<ProductoRegistradoDto> RegistrarAsync(
        Producto producto,
        decimal precioCompra,
        decimal precioVenta,
        bool manejaInventario,
        Func<int, CancellationToken, Task> agregarAtributo,
        CancellationToken ct)
    {
        var organizacionId = producto.IdOrganizacionCreadora!.Value;

        await _unitOfWork.EjecutarEnTransaccionAsync(async ct2 =>
        {
            await _productos.AgregarProductoAsync(producto, ct2);
            await _productos.GuardarCambiosAsync(ct2);

            await agregarAtributo(producto.Id, ct2);

            var asociacion = OrganizacionProducto.Crear(
                organizacionId, producto.Id, precioCompra, precioVenta, manejaInventario);

            await _productos.AgregarOrganizacionProductoAsync(asociacion, ct2);
            await _productos.GuardarCambiosAsync(ct2);
        }, ct);

        return AMapear(producto);
    }

    private int ObtenerOrganizacionId()
    {
        return _contexto.OrganizacionId
            ?? throw new ReglaDeDominioException("La organización autenticada es obligatoria.");
    }

    private async Task ValidarComunAsync(Producto producto, CancellationToken ct)
    {
        var familia = await _familias.ObtenerPorIdAsync(producto.FamiliaId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la familia con id {producto.FamiliaId}.");

        if (!familia.Activo)
        {
            throw new ReglaDeDominioException("La familia del producto está inactiva.");
        }

        if (producto.LaboratorioId is int laboratorioId)
        {
            var laboratorio = await _laboratorios.ObtenerPorIdAsync(laboratorioId, ct)
                ?? throw new NoEncontradoException(
                    $"No se encontró el laboratorio con id {laboratorioId}.");

            if (!laboratorio.Activo)
            {
                throw new ReglaDeDominioException("El laboratorio del producto está inactivo.");
            }

            var proveedor = await _proveedores.ObtenerPorIdAsync(laboratorio.ProveedorId, ct)
                ?? throw new NoEncontradoException(
                    $"No se encontró el proveedor del laboratorio {laboratorioId}.");

            if (!proveedor.Activo)
            {
                throw new ReglaDeDominioException("El proveedor del laboratorio está inactivo.");
            }
        }
    }

    private async Task ValidarLunaAsync(RegistrarLunaDto solicitud, CancellationToken ct)
    {
        var focalidad = await _focalidades.ObtenerPorIdAsync(solicitud.FocalidadId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la focalidad con id {solicitud.FocalidadId}.");

        if (!focalidad.Activo)
        {
            throw new ReglaDeDominioException("La focalidad de la luna está inactiva.");
        }

        _ = await _disenosLuna.ObtenerPorIdAsync(solicitud.DisenoLunaId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el diseño de luna con id {solicitud.DisenoLunaId}.");

        var tecnologia = await _tecnologias.ObtenerPorIdAsync(solicitud.TecnologiaId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la tecnología con id {solicitud.TecnologiaId}.");

        if (!tecnologia.Activo)
        {
            throw new ReglaDeDominioException("La tecnología de la luna está inactiva.");
        }

        var material = await _materiales.ObtenerPorIdAsync(solicitud.MaterialId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el material con id {solicitud.MaterialId}.");

        if (!material.Activo)
        {
            throw new ReglaDeDominioException("El material de la luna está inactivo.");
        }

        var indice = await _indices.ObtenerPorIdAsync(solicitud.IndiceRefraccionId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el índice de refracción con id {solicitud.IndiceRefraccionId}.");

        if (!indice.Activo)
        {
            throw new ReglaDeDominioException("El índice de refracción de la luna está inactivo.");
        }

        var tratamiento = await _tratamientos.ObtenerPorIdAsync(solicitud.TratamientoId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el tratamiento con id {solicitud.TratamientoId}.");

        if (!tratamiento.Activo)
        {
            throw new ReglaDeDominioException("El tratamiento de la luna está inactivo.");
        }
    }

    private async Task ValidarMonturaAsync(RegistrarMonturaDto solicitud, CancellationToken ct)
    {
        var modelo = await _modelos.ObtenerPorIdAsync(solicitud.ModeloId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el modelo con id {solicitud.ModeloId}.");

        if (!modelo.Activo)
        {
            throw new ReglaDeDominioException("El modelo de la montura está inactivo.");
        }

        var diseno = await _disenosMontura.ObtenerPorIdAsync(solicitud.DisenoId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el diseño de montura con id {solicitud.DisenoId}.");

        if (!diseno.Activo)
        {
            throw new ReglaDeDominioException("El diseño de la montura está inactivo.");
        }
    }

    private async Task ValidarTipoUsoAsync(int tipoUsoId, CancellationToken ct)
    {
        var tipoUso = await _tiposUso.ObtenerPorIdAsync(tipoUsoId, ct)
            ?? throw new NoEncontradoException($"No se encontró el tipo de uso con id {tipoUsoId}.");

        if (!tipoUso.Activo)
        {
            throw new ReglaDeDominioException("El tipo de uso del lente de contacto está inactivo.");
        }
    }

    private async Task AsegurarCodigoDisponibleAsync(
        Producto producto, int organizacionId, CancellationToken ct)
    {
        if (await _productos.ExisteCodigoAsync(producto.Codigo, organizacionId, ct))
        {
            throw new ConflictoException(
                $"Ya existe un producto con el código '{producto.Codigo}' en la organización.");
        }
    }

    private static ProductoRegistradoDto AMapear(Producto producto)
    {
        return new ProductoRegistradoDto(
            producto.Id,
            producto.Codigo,
            producto.Descripcion,
            producto.Activo,
            producto.FechaCreacion);
    }
}
