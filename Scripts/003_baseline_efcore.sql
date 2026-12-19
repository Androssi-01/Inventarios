IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
    BEGIN
        CREATE TABLE [__EFMigrationsHistory] (
            [MigrationId]    NVARCHAR (150) NOT NULL,
            [ProductVersion] NVARCHAR (32)  NOT NULL,
            CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
        );
    END


GO
IF NOT EXISTS (SELECT 1
               FROM   [__EFMigrationsHistory]
               WHERE  [MigrationId] = N'20261219112307_InitialCreate')
    INSERT  INTO [__EFMigrationsHistory] (
        [MigrationId],
        [ProductVersion]
    )
    VALUES                               (N'20261219112307_InitialCreate', N'10.0.16');


GO
IF NOT EXISTS (SELECT 1
               FROM   sys.indexes
               WHERE  name = N'IX_ProductosProveedores_ProveedorId'
                      AND object_id = OBJECT_ID(N'[dbo].[ProductosProveedores]'))
    CREATE INDEX [IX_ProductosProveedores_ProveedorId]
        ON [dbo].[ProductosProveedores]([ProveedorId]);