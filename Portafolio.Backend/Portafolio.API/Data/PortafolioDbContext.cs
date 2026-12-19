
using Microsoft.EntityFrameworkCore;
using Portafolio.API.Models;

namespace Portafolio.API.Data;

public class PortafolioDbContext : DbContext
{

    public PortafolioDbContext(DbContextOptions<PortafolioDbContext> options)
        : base(options)
    {
    }


    public DbSet<Cliente> Clientes { get; set; } = null!;
    public DbSet<Producto> Productos { get; set; } = null!;
    public DbSet<Proveedor> Proveedores { get; set; } = null!;
    public DbSet<ProductoProveedor> ProductosProveedores { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("Clientes");
            entity.HasKey(e => e.Id).HasName("PK_Clientes");

            entity.Property(e => e.Nombre).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Telefono).HasMaxLength(30);
            entity.Property(e => e.Direccion).HasMaxLength(255);
            entity.Property(e => e.FechaAlta).HasDefaultValueSql("GETDATE()");
            entity.Property(e => e.Activo).HasDefaultValue(true);

            entity.HasIndex(e => e.Email).IsUnique().HasDatabaseName("UQ_Clientes");
        });

        modelBuilder.Entity<Producto>(entity =>
        {
            entity.ToTable("Productos");
            entity.HasKey(e => e.Id).HasName("PK_Productos_Id");

            entity.Property(e => e.Sku).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Nombre).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Descripcion).HasMaxLength(255);
            entity.Property(e => e.Precio).HasPrecision(18, 2);
            entity.Property(e => e.Stock).HasDefaultValue(0);
            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.FechaCreacion).HasDefaultValueSql("GETDATE()");

            entity.HasIndex(e => e.Sku).IsUnique().HasDatabaseName("UQ_Productos_Sku");
        });

        modelBuilder.Entity<Proveedor>(entity =>
        {
            entity.ToTable("Proveedores");
            entity.HasKey(e => e.Id).HasName("PK_Proveedores_Id");

            entity.Property(e => e.NombreEmpresa).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Contacto).HasMaxLength(255);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.Telefono).HasMaxLength(255);
            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.FechaAlta).HasDefaultValueSql("GETDATE()");

            entity.HasIndex(e => e.NombreEmpresa).IsUnique().HasDatabaseName("UQ_Proveedores_NombreEmpresa");
        });

        modelBuilder.Entity<ProductoProveedor>(entity =>
        {
            entity.ToTable("ProductosProveedores");
            entity.HasKey(e => new { e.ProductoId, e.ProveedorId }).HasName("PK_ProductosProveedores");

            entity.Property(e => e.PrecioCompra).HasPrecision(18, 2);
            entity.Property(e => e.FechaAsociacion).HasDefaultValueSql("GETDATE()");

            entity.HasOne(e => e.Producto)
                .WithMany()
                .HasForeignKey(e => e.ProductoId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_ProductosProveedores_Productos");

            entity.HasOne(e => e.Proveedor)
                .WithMany()
                .HasForeignKey(e => e.ProveedorId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_ProductosProveedores_Proveedores");
        });
    }
}