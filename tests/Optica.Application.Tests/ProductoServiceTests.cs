using Optica.Application.Common.Exceptions;
using Optica.Application.Productos;
using Optica.Application.Productos.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class ProductoServiceTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly ProductoRepositorioFake _productos = new();
    private readonly UnitOfWorkFake _unitOfWork = new();
    private readonly UsuarioContextFake _contexto = new();
    private readonly FamiliaRepositorioFake _familias = new();
    private readonly LaboratorioRepositorioFake _laboratorios = new();
    private readonly ProveedorRepositorioFake _proveedores = new();
    private readonly DisenoLunaRepositorioFake _disenosLuna = new();
    private readonly FocalidadLunaRepositorioFake _focalidades = new();
    private readonly TecnologiaLunaRepositorioFake _tecnologias = new();
    private readonly MaterialLunaRepositorioFake _materiales = new();
    private readonly IndiceRefraccionRepositorioFake _indices = new();
    private readonly TratamientoLunaRepositorioFake _tratamientos = new();
    private readonly ModeloMonturaRepositorioFake _modelos = new();
    private readonly DisenoMonturaRepositorioFake _disenosMontura = new();
    private readonly TipoUsoRepositorioFake _tiposUso = new();
    private readonly ProductoService _servicio;

    public ProductoServiceTests()
    {
        _servicio = new ProductoService(
            _productos,
            _unitOfWork,
            _contexto,
            _familias,
            _laboratorios,
            _proveedores,
            _disenosLuna,
            _focalidades,
            _tecnologias,
            _materiales,
            _indices,
            _tratamientos,
            _modelos,
            _disenosMontura,
            _tiposUso);
    }

    private int SembrarFamilia(bool activo = true)
    {
        var familia = Familia.Crear("Familia", null, Fecha);
        if (!activo)
        {
            familia.Desactivar();
        }

        _familias.Sembrar(familia);
        return familia.Id;
    }

    private int SembrarLaboratorio(bool laboratorioActivo = true, bool proveedorActivo = true)
    {
        var proveedor = Proveedor.Crear(
            "20123456789", "Proveedor", null, null, null, null, null, Fecha);

        if (!proveedorActivo)
        {
            proveedor.Desactivar();
        }

        _proveedores.Sembrar(proveedor);

        var laboratorio = Laboratorio.Crear(proveedor.Id, Fecha);
        if (!laboratorioActivo)
        {
            laboratorio.Desactivar();
        }

        _laboratorios.Sembrar(laboratorio);
        return laboratorio.Id;
    }

    private int SembrarDisenoLuna()
    {
        var diseno = DisenoLuna.Crear("Esférico", null);
        _disenosLuna.Sembrar(diseno);
        return diseno.Id;
    }

    private int SembrarFocalidad(bool activo = true)
    {
        var focalidad = FocalidadLuna.Crear("Focalidad", null, Fecha);
        if (!activo)
        {
            focalidad.Desactivar();
        }

        _focalidades.Sembrar(focalidad);
        return focalidad.Id;
    }

    private int SembrarTecnologia(bool activo = true)
    {
        var tecnologia = TecnologiaLuna.Crear("Tecnología", null, Fecha);
        if (!activo)
        {
            tecnologia.Desactivar();
        }

        _tecnologias.Sembrar(tecnologia);
        return tecnologia.Id;
    }

    private int SembrarMaterial(bool activo = true)
    {
        var material = MaterialLuna.Crear("Material", null, Fecha);
        if (!activo)
        {
            material.Desactivar();
        }

        _materiales.Sembrar(material);
        return material.Id;
    }

    private int SembrarIndice(bool activo = true)
    {
        var indice = IndiceRefraccion.Crear("1.5", null, Fecha);
        if (!activo)
        {
            indice.Desactivar();
        }

        _indices.Sembrar(indice);
        return indice.Id;
    }

    private int SembrarTratamiento(bool activo = true)
    {
        var tratamiento = TratamientoLuna.Crear("Antirreflejante", null, Fecha);
        if (!activo)
        {
            tratamiento.Desactivar();
        }

        _tratamientos.Sembrar(tratamiento);
        return tratamiento.Id;
    }

    private int SembrarModelo(bool activo = true)
    {
        var modelo = ModeloMontura.Crear("Aviador", 1, Fecha);
        if (!activo)
        {
            modelo.Desactivar();
        }

        _modelos.Sembrar(modelo);
        return modelo.Id;
    }

    private int SembrarDisenoMontura(bool activo = true)
    {
        var diseno = DisenoMontura.Crear("Redondo", Fecha);
        if (!activo)
        {
            diseno.Desactivar();
        }

        _disenosMontura.Sembrar(diseno);
        return diseno.Id;
    }

    private int SembrarTipoUso(bool activo = true)
    {
        var tipo = TipoUso.Crear("Diario", Fecha);
        if (!activo)
        {
            tipo.Desactivar();
        }

        _tiposUso.Sembrar(tipo);
        return tipo.Id;
    }

    private RegistrarLunaDto LunaDto(
        int familia, int laboratorio, int focalidad, int disenoLuna,
        int tecnologia, int material, int indice, int tratamiento,
        string codigo = "LUNA-001")
    {
        return new RegistrarLunaDto(
            codigo, "Luna de prueba", familia, laboratorio, focalidad, disenoLuna,
            tecnologia, material, indice, tratamiento, 50m, 100m, true);
    }

    private RegistrarLunaDto LunaDtoCompleta(string codigo = "LUNA-001")
    {
        return LunaDto(
            SembrarFamilia(), SembrarLaboratorio(), SembrarFocalidad(),
            SembrarDisenoLuna(), SembrarTecnologia(), SembrarMaterial(),
            SembrarIndice(), SembrarTratamiento(), codigo);
    }

    [Fact]
    public async Task RegistrarLuna_ConDatosValidos_CreaProductoAtributoYAsociacion()
    {
        var dto = await _servicio.RegistrarLunaAsync(LunaDtoCompleta());

        Assert.True(dto.Id > 0);
        Assert.Equal("LUNA-001", dto.Codigo);

        var producto = Assert.Single(_productos.Productos);
        Assert.Equal(1, producto.IdOrganizacionCreadora);
        Assert.True(producto.Activo);

        var atributo = Assert.Single(_productos.AtributosLuna);
        Assert.Equal(producto.Id, atributo.ProductoId);

        var asociacion = Assert.Single(_productos.Asociaciones);
        Assert.Equal(producto.Id, asociacion.ProductoId);
        Assert.Equal(1, asociacion.OrganizacionId);
        Assert.Equal(50m, asociacion.PrecioCompra);
        Assert.Equal(100m, asociacion.PrecioVenta);
        Assert.True(asociacion.ManejaInventario);
        Assert.True(_unitOfWork.CommitLlamado);
    }

    [Fact]
    public async Task RegistrarLuna_ConFamiliaInexistente_LanzaNoEncontradoException()
    {
        var solicitud = LunaDtoCompleta();
        solicitud = solicitud with { FamiliaId = 999 };

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.RegistrarLunaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLuna_ConFamiliaInactiva_LanzaReglaDeDominioException()
    {
        var familia = SembrarFamilia(activo: false);
        var solicitud = LunaDtoCompleta() with { FamiliaId = familia };

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarLunaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLuna_ConLaboratorioInexistente_LanzaNoEncontradoException()
    {
        var solicitud = LunaDtoCompleta() with { LaboratorioId = 999 };

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.RegistrarLunaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLuna_ConLaboratorioInactivo_LanzaReglaDeDominioException()
    {
        var laboratorio = SembrarLaboratorio(laboratorioActivo: false);
        var solicitud = LunaDtoCompleta() with { LaboratorioId = laboratorio };

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarLunaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLuna_ConFocalidadInactiva_LanzaReglaDeDominioException()
    {
        var focalidad = SembrarFocalidad(activo: false);
        var solicitud = LunaDtoCompleta() with { FocalidadId = focalidad };

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarLunaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLuna_ConDisenoLunaInexistente_LanzaNoEncontradoException()
    {
        var solicitud = LunaDtoCompleta() with { DisenoLunaId = 999 };

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.RegistrarLunaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLuna_ConTratamientoInactivo_LanzaReglaDeDominioException()
    {
        var tratamiento = SembrarTratamiento(activo: false);
        var solicitud = LunaDtoCompleta() with { TratamientoId = tratamiento };

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarLunaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLuna_CodigoDuplicadoEnLaOrganizacion_LanzaConflictoException()
    {
        var solicitud = LunaDtoCompleta();
        await _servicio.RegistrarLunaAsync(solicitud);

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.RegistrarLunaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLuna_MismoCodigoEnOtraOrganizacion_EsPermitido()
    {
        var solicitud = LunaDtoCompleta();
        await _servicio.RegistrarLunaAsync(solicitud);

        _contexto.OrganizacionId = 2;
        var dto = await _servicio.RegistrarLunaAsync(solicitud);

        Assert.True(dto.Id > 0);
        Assert.Equal(2, _productos.Productos.Single(p => p.Id == dto.Id).IdOrganizacionCreadora);
    }

    [Fact]
    public async Task RegistrarLuna_CuandoFallaUnaInsercion_RevierteLaOperacion()
    {
        var solicitud = LunaDtoCompleta();
        _productos.SimularFalloAlGuardarRelacionados = true;
        _unitOfWork.AlFallar = _productos.Limpiar;

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarLunaAsync(solicitud));

        Assert.True(_unitOfWork.RollbackLlamado);
        Assert.Empty(_productos.Productos);
        Assert.Empty(_productos.Asociaciones);
        Assert.Empty(_productos.AtributosLuna);
    }

    [Fact]
    public async Task RegistrarMontura_ConDatosValidos_CreaProductoAtributoYAsociacion()
    {
        var modelo = SembrarModelo();
        var diseno = SembrarDisenoMontura();
        var solicitud = new RegistrarMonturaDto(
            "MON-001", "Montura", SembrarFamilia(), modelo, diseno,
            "Negro", "Unisex", 40m, 90m, true, 53, 18, 143);

        var dto = await _servicio.RegistrarMonturaAsync(solicitud);

        Assert.True(dto.Id > 0);
        var atributo = Assert.Single(_productos.AtributosMontura);
        Assert.Equal(modelo, atributo.ModeloId);
        Assert.Equal(diseno, atributo.DisenoId);
        Assert.Equal("Negro", atributo.Color);
        Assert.Equal(53, atributo.Horizontal);
        Assert.Equal(18, atributo.Puente);
        Assert.Equal(143, atributo.Longitud);
        Assert.Single(_productos.Asociaciones);
    }

    [Fact]
    public async Task RegistrarMontura_SinDimensiones_PersisteValoresNulos()
    {
        var solicitud = new RegistrarMonturaDto(
            "MON-002", "Montura sin medidas", SembrarFamilia(),
            SembrarModelo(), SembrarDisenoMontura(),
            "Negro", "Unisex", 40m, 90m, true);

        await _servicio.RegistrarMonturaAsync(solicitud);

        var atributo = Assert.Single(_productos.AtributosMontura);
        Assert.Null(atributo.Horizontal);
        Assert.Null(atributo.Puente);
        Assert.Null(atributo.Longitud);
    }

    [Fact]
    public async Task RegistrarMontura_ConDimensionesParciales_PersisteNulasLasOmitidas()
    {
        var solicitud = new RegistrarMonturaDto(
            "MON-003", "Montura parcial", SembrarFamilia(),
            SembrarModelo(), SembrarDisenoMontura(),
            "Negro", "Unisex", 40m, 90m, true, 53, null, 143);

        await _servicio.RegistrarMonturaAsync(solicitud);

        var atributo = Assert.Single(_productos.AtributosMontura);
        Assert.Equal(53, atributo.Horizontal);
        Assert.Null(atributo.Puente);
        Assert.Equal(143, atributo.Longitud);
    }

    [Fact]
    public async Task RegistrarMontura_ConModeloInactivo_LanzaReglaDeDominioException()
    {
        var solicitud = new RegistrarMonturaDto(
            "MON-001", "Montura", SembrarFamilia(), SembrarModelo(activo: false),
            SembrarDisenoMontura(), "Negro", "Unisex", 40m, 90m, true);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarMonturaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarMontura_ConDisenoInactivo_LanzaReglaDeDominioException()
    {
        var solicitud = new RegistrarMonturaDto(
            "MON-001", "Montura", SembrarFamilia(), SembrarModelo(),
            SembrarDisenoMontura(activo: false), "Negro", "Unisex", 40m, 90m, true);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarMonturaAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarLenteContacto_ConDatosValidos_CreaProductoAtributoYAsociacion()
    {
        var tipoUso = SembrarTipoUso();
        var solicitud = new RegistrarLenteContactoDto(
            "LC-001", "Lente", SembrarFamilia(), tipoUso, 30m, 60m, true);

        var dto = await _servicio.RegistrarLenteContactoAsync(solicitud);

        Assert.True(dto.Id > 0);
        var atributo = Assert.Single(_productos.AtributosLenteContacto);
        Assert.Equal(tipoUso, atributo.TipoUsoId);
        Assert.Single(_productos.Asociaciones);
    }

    [Fact]
    public async Task RegistrarLenteContacto_ConTipoUsoInactivo_LanzaReglaDeDominioException()
    {
        var solicitud = new RegistrarLenteContactoDto(
            "LC-001", "Lente", SembrarFamilia(), SembrarTipoUso(activo: false), 30m, 60m, true);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarLenteContactoAsync(solicitud));
    }

    [Fact]
    public async Task RegistrarAccesorio_ConDatosValidos_NoCreaAtributos()
    {
        var solicitud = new RegistrarAccesorioDto(
            "ACC-001", "Accesorio", SembrarFamilia(), 5m, 10m, false);

        var dto = await _servicio.RegistrarAccesorioAsync(solicitud);

        Assert.True(dto.Id > 0);
        Assert.Single(_productos.Productos);
        Assert.Single(_productos.Asociaciones);
        Assert.Empty(_productos.AtributosLuna);
        Assert.Empty(_productos.AtributosMontura);
        Assert.Empty(_productos.AtributosLenteContacto);
    }

    [Fact]
    public async Task Registrar_UsaLaOrganizacionDelContexto()
    {
        _contexto.OrganizacionId = 7;
        var solicitud = new RegistrarAccesorioDto(
            "ACC-001", "Accesorio", SembrarFamilia(), 5m, 10m, false);

        var dto = await _servicio.RegistrarAccesorioAsync(solicitud);

        var producto = _productos.Productos.Single(p => p.Id == dto.Id);
        Assert.Equal(7, producto.IdOrganizacionCreadora);
        Assert.Equal(7, _productos.Asociaciones.Single().OrganizacionId);
    }

    [Fact]
    public async Task Registrar_ConCodigoConEspacios_LoNormaliza()
    {
        var solicitud = new RegistrarAccesorioDto(
            "  ACC-001  ", "Accesorio", SembrarFamilia(), 5m, 10m, false);

        var dto = await _servicio.RegistrarAccesorioAsync(solicitud);

        Assert.Equal("ACC-001", dto.Codigo);
    }
}
