using Microsoft.EntityFrameworkCore;
using StoreServer.models;
namespace StoreServer.Repositories;

public class SecuritySchemaInitializer(WebStoreContext context)
{
    public Task InitializeAsync() => context.Database.ExecuteSqlRawAsync("""
        IF COL_LENGTH('dbo.Users', 'is_active') IS NULL
            ALTER TABLE dbo.Users ADD is_active bit NOT NULL CONSTRAINT DF_Users_is_active DEFAULT(1) WITH VALUES;
        IF COL_LENGTH('dbo.Users', 'password_hash') < 1000
            ALTER TABLE dbo.Users ALTER COLUMN password_hash nvarchar(500) NOT NULL;
        IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE role_name = N'Admin') INSERT dbo.Roles(role_name) VALUES(N'Admin');
        IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE role_name = N'User') INSERT dbo.Roles(role_name) VALUES(N'User');
        IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE role_name = N'Operator') INSERT dbo.Roles(role_name) VALUES(N'Operator');
        UPDATE dbo.Roles SET role_name = N'Admin' WHERE role_name = N'Admin';
        UPDATE dbo.Roles SET role_name = N'User' WHERE role_name = N'User';
        UPDATE dbo.Roles SET role_name = N'Operator' WHERE role_name = N'Operator';
        UPDATE u SET ID_role = target.ID_role FROM dbo.Users u
        JOIN dbo.Roles old ON old.ID_role = u.ID_role
        JOIN dbo.Roles target ON target.role_name = CASE old.role_name WHEN N'Администратор' THEN N'Admin' WHEN N'Покупатель' THEN N'User' END
        WHERE old.role_name IN (N'Администратор', N'Покупатель');
        """);
}
