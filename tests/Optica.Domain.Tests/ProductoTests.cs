using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class ProductoTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var producto = Producto.Crear("  LUNA-001  ", "  Luna de prueba  ", 1, 2, 3, Fecha);

        Assert.Equal("LUNA-001", producto.Codigo);
        Assert.Equal("Luna de prueba", producto.Descripcion);
        Assert.Equal(1, producto.FamiliaId);
        Assert.Equal(2, producto.LaboratorioId);
        Assert.Equal(3, producto.IdOrganizacionCreadora);
        Assert.True(producto.Activo);
        Assert.Equal(Fecha, producto.FechaCreacion);
    }

    [Fact]
    public void Crear_ConLaboratorioNulo_EsValido()
    {
        var producto = Producto.Crear("MON-001", "Montura", 1, null, 3, Fecha);

        Assert.Null(producto.LaboratorioId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConCodigoVacio_LanzaReglaDeDominioException(string? codigo)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => Producto.Crear(codigo!, "Descripción", 1, null, 1, Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConDescripcionVacia_LanzaReglaDeDominioException(string? descripcion)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => Producto.Crear("COD-001", descripcion!, 1, null, 1, Fecha));
    }

    [Fact]
    public void Crear_ConFamiliaInvalida_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => Producto.Crear("COD-001", "Descripción", 0, null, 1, Fecha));
    }

    [Fact]
    public void Crear_ConLaboratorioInvalido_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => Producto.Crear("COD-001", "Descripción", 1, 0, 1, Fecha));
    }

    [Fact]
    public void Crear_ConOrganizacionCreadoraInvalida_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => Producto.Crear("COD-001", "Descripción", 1, null, 0, Fecha));
    }
}

public class OrganizacionProductoTests
{
    [Fact]
    public void Crear_ConDatosValidos_CreaLaAsociacion()
    {
        var asociacion = OrganizacionProducto.Crear(1, 2, 50.25m, 100.75m, true);

        Assert.Equal(1, asociacion.OrganizacionId);
        Assert.Equal(2, asociacion.ProductoId);
        Assert.Equal(50.25m, asociacion.PrecioCompra);
        Assert.Equal(100.75m, asociacion.PrecioVenta);
        Assert.True(asociacion.ManejaInventario);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void Crear_ConIdentificadoresInvalidos_LanzaReglaDeDominioException(
        int organizacionId, int productoId)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => OrganizacionProducto.Crear(organizacionId, productoId, 1, 2, false));
    }

    [Fact]
    public void Crear_ConPrecioNegativo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => OrganizacionProducto.Crear(1, 1, -1m, 2m, false));
    }
}

public class AtributoLunaTests
{
    [Fact]
    public void Crear_ConDatosValidos_CreaElAtributo()
    {
        var atributo = AtributoLuna.Crear(1, 2, 3, 4, 5, 6, 7);

        Assert.Equal(1, atributo.ProductoId);
        Assert.Equal(2, atributo.FocalidadId);
        Assert.Equal(3, atributo.DisenoLunaId);
        Assert.Equal(4, atributo.TecnologiaId);
        Assert.Equal(5, atributo.MaterialId);
        Assert.Equal(6, atributo.IndiceRefraccionId);
        Assert.Equal(7, atributo.TratamientoId);
    }

    [Fact]
    public void Crear_ConAtributoInvalido_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => AtributoLuna.Crear(1, 0, 3, 4, 5, 6, 7));
    }
}

public class AtributoMonturaTests
{
    [Fact]
    public void Crear_ConDatosValidos_CreaElAtributo()
    {
        var atributo = AtributoMontura.Crear(1, 2, 3, "  Negro  ", "  Unisex  ");

        Assert.Equal(1, atributo.ProductoId);
        Assert.Equal(2, atributo.ModeloId);
        Assert.Equal(3, atributo.DisenoId);
        Assert.Equal("Negro", atributo.Color);
        Assert.Equal("Unisex", atributo.Genero);
    }

    [Fact]
    public void Crear_ConDimensiones_AsignaValores()
    {
        var atributo = AtributoMontura.Crear(1, 2, 3, "Negro", "Unisex", 53, 18, 143);

        Assert.Equal(53, atributo.Horizontal);
        Assert.Equal(18, atributo.Puente);
        Assert.Equal(143, atributo.Longitud);
    }

    [Fact]
    public void Crear_SinDimensiones_DejaValoresNulos()
    {
        var atributo = AtributoMontura.Crear(1, 2, 3, "Negro", "Unisex");

        Assert.Null(atributo.Horizontal);
        Assert.Null(atributo.Puente);
        Assert.Null(atributo.Longitud);
    }

    [Fact]
    public void Crear_ConDimensionesParciales_DejaNulasLasOmitidas()
    {
        var atributo = AtributoMontura.Crear(1, 2, 3, "Negro", "Unisex", horizontal: 53);

        Assert.Equal(53, atributo.Horizontal);
        Assert.Null(atributo.Puente);
        Assert.Null(atributo.Longitud);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConColorVacio_LanzaReglaDeDominioException(string color)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => AtributoMontura.Crear(1, 2, 3, color, "Unisex"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConGeneroVacio_LanzaReglaDeDominioException(string genero)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => AtributoMontura.Crear(1, 2, 3, "Negro", genero));
    }
}

public class AtributoLenteContactoTests
{
    [Fact]
    public void Crear_ConDatosValidos_CreaElAtributo()
    {
        var atributo = AtributoLenteContacto.Crear(1, 2);

        Assert.Equal(1, atributo.ProductoId);
        Assert.Equal(2, atributo.TipoUsoId);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void Crear_ConIdentificadoresInvalidos_LanzaReglaDeDominioException(
        int productoId, int tipoUsoId)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => AtributoLenteContacto.Crear(productoId, tipoUsoId));
    }
}

public class DisenoLunaTests
{
    [Fact]
    public void Crear_ConDatosValidos_Normaliza()
    {
        var diseno = DisenoLuna.Crear("  Esférico  ", "  Diseño  ");

        Assert.Equal("Esférico", diseno.Nombre);
        Assert.Equal("Diseño", diseno.Descripcion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => DisenoLuna.Crear(nombre!, null));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => DisenoLuna.Crear(new string('A', 46), null));
    }

    [Fact]
    public void Crear_ConDescripcionVacia_LaDejaNula()
    {
        Assert.Null(DisenoLuna.Crear("Esférico", "   ").Descripcion);
    }
}
