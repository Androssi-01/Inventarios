using FluentValidation;
using Portafolio.API.Dtos;

namespace Portafolio.API.Validators;

public class ProductoProveedorCreateValidator : AbstractValidator<ProductoProveedorCreateDto>
{
    public ProductoProveedorCreateValidator()
    {
        RuleFor(x => x.ProductoId)
            .GreaterThan(0).WithMessage("El producto es obligatorio");

        RuleFor(x => x.ProveedorId)
            .GreaterThan(0).WithMessage("El proveedor es obligatorio");

        RuleFor(x => x.PrecioCompra)
            .GreaterThanOrEqualTo(0).WithMessage("El precio de compra no puede ser negativo")
            .PrecisionScale(18, 2, true)
                .WithMessage("El precio de compra admite hasta 2 decimales y 16 dígitos enteros");
    }
}

public class ProductoProveedorUpdateValidator : AbstractValidator<ProductoProveedorUpdateDto>
{
    public ProductoProveedorUpdateValidator()
    {
        RuleFor(x => x.PrecioCompra)
            .GreaterThanOrEqualTo(0).WithMessage("El precio de compra no puede ser negativo")
            .PrecisionScale(18, 2, true)
                .WithMessage("El precio de compra admite hasta 2 decimales y 16 dígitos enteros");
    }
}