using System.Data.Common;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Migrations.Internal;

namespace RehabCenter.Infrastructure.Data;

/// <summary>
/// Кастомный HistoryRepository для PostgreSQL, который исключает системную таблицу __EFMigrationsHistory
/// из любых автоматических преобразований (snake_case, схемы и т.д.)
/// </summary>
public class CustomPostgreSqlHistoryRepository : NpgsqlHistoryRepository
{
    public CustomPostgreSqlHistoryRepository(HistoryRepositoryDependencies dependencies)
        : base(dependencies)
    {
    }

    protected override string ExistsSql
    {
        get
        {
            return @"
SELECT EXISTS (
    SELECT 1 FROM information_schema.tables 
    WHERE table_schema = 'public' 
    AND table_name = '__EFMigrationsHistory'
);";
        }
    }

    public override string GetInsertScript(HistoryRow row)
    {
        var stringTypeMapping = Dependencies.TypeMappingSource.GetMapping(typeof(string));

        return $@"
INSERT INTO public.""__EFMigrationsHistory"" (""MigrationId"", ""ProductVersion"")
VALUES ({stringTypeMapping.GenerateSqlLiteral(row.MigrationId)}, {stringTypeMapping.GenerateSqlLiteral(row.ProductVersion)});";
    }

    public override string GetDeleteScript(string migrationId)
    {
        var stringTypeMapping = Dependencies.TypeMappingSource.GetMapping(typeof(string));

        return $@"DELETE FROM public.""__EFMigrationsHistory""
WHERE ""MigrationId"" = {stringTypeMapping.GenerateSqlLiteral(migrationId)};";
    }

    public override string GetCreateIfNotExistsScript()
    {
        return @"
CREATE TABLE IF NOT EXISTS public.""__EFMigrationsHistory"" (
    ""MigrationId"" character varying(150) NOT NULL,
    ""ProductVersion"" character varying(32) NOT NULL,
    CONSTRAINT ""PK___EFMigrationsHistory"" PRIMARY KEY (""MigrationId"")
);";
    }

    public override string GetCreateScript()
    {
        return @"
CREATE TABLE public.""__EFMigrationsHistory"" (
    ""MigrationId"" character varying(150) NOT NULL,
    ""ProductVersion"" character varying(32) NOT NULL,
    CONSTRAINT ""PK___EFMigrationsHistory"" PRIMARY KEY (""MigrationId"")
);";
    }

    public override string GetBeginIfNotExistsScript(string migrationId)
    {
        var stringTypeMapping = Dependencies.TypeMappingSource.GetMapping(typeof(string));
        return $@"DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM public.""__EFMigrationsHistory"" WHERE ""MigrationId"" = {stringTypeMapping.GenerateSqlLiteral(migrationId)}) THEN";
    }

    public override string GetBeginIfExistsScript(string migrationId)
    {
        var stringTypeMapping = Dependencies.TypeMappingSource.GetMapping(typeof(string));
        return $@"DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM public.""__EFMigrationsHistory"" WHERE ""MigrationId"" = {stringTypeMapping.GenerateSqlLiteral(migrationId)}) THEN";
    }

    public override string GetEndIfScript()
        => "END IF;" + System.Environment.NewLine + "END $$;";

    public override async Task<IReadOnlyList<HistoryRow>> GetAppliedMigrationsAsync(CancellationToken cancellationToken = default)
    {
        var connection = Dependencies.Connection.DbConnection;
        var wasOpen = connection.State == System.Data.ConnectionState.Open;
        
        if (!wasOpen)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = @"SELECT ""MigrationId"", ""ProductVersion"" FROM public.""__EFMigrationsHistory"" ORDER BY ""MigrationId"";";
            
            var migrations = new List<HistoryRow>();
            using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                migrations.Add(new HistoryRow(reader.GetString(0), reader.GetString(1)));
            }

            return migrations;
        }
        catch (PostgresException ex) when (ex.SqlState == "42P01") // relation does not exist
        {
            return new List<HistoryRow>();
        }
        finally
        {
            if (!wasOpen) await connection.CloseAsync();
        }
    }

    public override IReadOnlyList<HistoryRow> GetAppliedMigrations()
    {
        var connection = Dependencies.Connection.DbConnection;
        var wasOpen = connection.State == System.Data.ConnectionState.Open;
        
        if (!wasOpen) connection.Open();

        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = @"SELECT ""MigrationId"", ""ProductVersion"" FROM public.""__EFMigrationsHistory"" ORDER BY ""MigrationId"";";
            
            var migrations = new List<HistoryRow>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                migrations.Add(new HistoryRow(reader.GetString(0), reader.GetString(1)));
            }

            return migrations;
        }
        catch (PostgresException ex) when (ex.SqlState == "42P01") // relation does not exist
        {
            return new List<HistoryRow>();
        }
        finally
        {
            if (!wasOpen) connection.Close();
        }
    }
}
