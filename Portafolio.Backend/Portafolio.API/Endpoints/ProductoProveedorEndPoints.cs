using Microsoft.EntityFrameworkCore;
using Portafolio.API.Data;
using Portafolio.API.Dtos;
using Portafolio.API.Filters;
using Portafolio.API.Commons;
using Portafolio.API.Models;

namespace Portafolio.API.Endpoints;

public static class ProductosProveedoresEndpoints
{
    public static void MapProductosProveedoresEndpoints(this WebApplication app)
    {
        // 1. Ruta corregida (con guion)
        var group = app.MapGroup("/api/productos-proveedores")
                       .RequireAuthorization()
                       .WithTags("Productos-Proveedores");

        // GET
        group.MapGet("/", async ([AsParameters] ProductoProveedorQueryParams query, PortafolioDbContext db) =>
        {
            var consulta = db.ProductosProveedores.AsQueryable();
            var totalRegistros = await consulta.CountAsync();

            var items = await consulta
                .OrderBy(pp => pp.ProductoId).ThenBy(pp => pp.ProveedorId)
                .Skip((query.PaginaEfectiva - 1) * query.TamanoEfectivo)
                .Take(query.TamanoEfectivo)
                .Select(pp => new ProductoProveedorResponseDto(
                    pp.ProductoId, pp.Producto.Nombre,
                    pp.ProveedorId, pp.Proveedor.NombreEmpresa,
                    pp.PrecioCompra, pp.FechaAsociacion))
                .ToListAsync();

            var resultado = PagedResult<ProductoProveedorResponseDto>.Create(
                items,
                query.PaginaEfectiva,
                query.TamanoEfectivo,
                totalRegistros);

            return Results.Ok(resultado);
        });

        // POST
        group.MapPost("/", async (ProductoProveedorCreateDto dto, PortafolioDbContext db) =>
        {
            var producto = await db.Productos.FindAsync(dto.ProductoId);
            var proveedor = await db.Proveedores.FindAsync(dto.ProveedorId);

            if (producto is null || proveedor is null)
                return Results.Problem(detail: "El producto o el proveedor no existen.",
                                       statusCode: StatusCodes.Status400BadRequest);

            var yaExiste = await db.ProductosProveedores
                .AnyAsync(pp => pp.ProductoId == dto.ProductoId && pp.ProveedorId == dto.ProveedorId);

            if (yaExiste)
                return Results.Problem(detail: "Este producto ya está asociado a este proveedor.",
                                       statusCode: StatusCodes.Status409Conflict);

            var relacion = new ProductoProveedor
            {
                ProductoId = dto.ProductoId,
                ProveedorId = dto.ProveedorId,
                PrecioCompra = dto.PrecioCompra,
            };

            db.ProductosProveedores.Add(relacion);
            await db.SaveChangesAsync();

            var response = new ProductoProveedorResponseDto(
                producto.Id, producto.Nombre,
                proveedor.Id, proveedor.NombreEmpresa,
                relacion.PrecioCompra, relacion.FechaAsociacion);

            return Results.Created(
                $"/api/productos-proveedores/{relacion.ProductoId}/{relacion.ProveedorId}", response);
        })
        .AddEndpointFilter<ValidationFilter<ProductoProveedorCreateDto>>()
        .RequireAuthorization("SoloAdmin");

        // PUT
        group.MapPut("/{productoId:int}/{proveedorId:int}", async (int productoId, int proveedorId, ProductoProveedorUpdateDto dto, PortafolioDbContext db) =>
        {
            var relacion = await db.ProductosProveedores.FindAsync(productoId, proveedorId);
            if (relacion is null) return Results.NotFound();

            relacion.PrecioCompra = dto.PrecioCompra;
            await db.SaveChangesAsync();

            return Results.NoContent();
        })
        .AddEndpointFilter<ValidationFilter<ProductoProveedorUpdateDto>>()
        .RequireAuthorization("SoloAdmin");

        // DELETE (Corregido: usa group y la ruta relativa)
        group.MapDelete("/{productoId:int}/{proveedorId:int}", async (int productoId, int proveedorId, PortafolioDbContext db) =>
        {
            var relacion = await db.ProductosProveedores.FindAsync(productoId, proveedorId);
            if (relacion is null) return Results.NotFound();

            db.ProductosProveedores.Remove(relacion);
            await db.SaveChangesAsync();

            return Results.NoContent();
        }).RequireAuthorization("SoloAdmin");
    } // Cierra el método
} // Cierra la clase