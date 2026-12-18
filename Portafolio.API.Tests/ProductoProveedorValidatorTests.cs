using Portafolio.API.Dtos;
using Portafolio.API.Validators;

namespace Portafolio.API.Tests;

public class ProductoProveedorValidatorTests
{
    private readonly ProductoProveedorCreateValidator _create = new();
    private readonly ProductoProveedorUpdateValidator _update = new();

    [Fact]
    public void Create_Datos_Validos_Pasa()
    {
        var r = _create.Validate(new ProductoProveedorCreateDto(1, 2, 150.50m));
        Assert.True(r.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ProductoId_Invalido_Falla(int id)
    {
        var r = _create.Validate(new ProductoProveedorCreateDto(id, 2, 100m));
        Assert.Contains(r.Errors, e => e.PropertyName == "ProductoId");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ProveedorId_Invalido_Falla(int id)
    {
        var r = _create.Validate(new ProductoProveedorCreateDto(1, id, 100m));
        Assert.Contains(r.Errors, e => e.PropertyName == "ProveedorId");
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(-0.5)]
    [InlineData(-100.0)]
    public void Create_PrecioCompra_Negativo_Falla(double precio)
    {
        var r = _create.Validate(new ProductoProveedorCreateDto(1, 2, (decimal)precio));
        Assert.Contains(r.Errors, e => e.PropertyName == "PrecioCompra");
    }

    [Fact]
    public void Create_PrecioCompra_Cero_Pasa()
    {
        var r = _create.Validate(new ProductoProveedorCreateDto(1, 2, 0m));
        Assert.True(r.IsValid);
    }

    [Fact]
    public void Create_PrecioCompra_Con_Tres_Decimales_Falla()
    {
        var r = _create.Validate(new ProductoProveedorCreateDto(1, 2, 10.123m));
        Assert.Contains(r.Errors, e => e.PropertyName == "PrecioCompra");
    }

    [Fact]
    public void Create_PrecioCompra_Demasiado_Grande_Falla()
    {
        var r = _create.Validate(new ProductoProveedorCreateDto(1, 2, 100000000000000000m));
        Assert.Contains(r.Errors, e => e.PropertyName == "PrecioCompra");
    }

    [Fact]
    public void Update_Datos_Validos_Pasa()
    {
        var r = _update.Validate(new ProductoProveedorUpdateDto(99.99m));
        Assert.True(r.IsValid);
    }

    [Theory]
    [InlineData(-5.0)]
    [InlineData(-0.01)]
    public void Update_PrecioCompra_Negativo_Falla(double precio)
    {
        var r = _update.Validate(new ProductoProveedorUpdateDto((decimal)precio));
        Assert.Contains(r.Errors, e => e.PropertyName == "PrecioCompra");
    }

    [Fact]
    public void Update_PrecioCompra_Cero_Pasa()
    {
        var r = _update.Validate(new ProductoProveedorUpdateDto(0m));
        Assert.True(r.IsValid);
    }
}