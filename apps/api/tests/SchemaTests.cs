using Connectors.Postgres;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Testcontainers.PostgreSql;

namespace Api.Tests;

/// <summary>
/// The tables are described twice: in the SQL files Flyway runs, and in the classes EF Core queries with. This builds a
/// database from each and compares them.
/// </summary>
public sealed class SchemaTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Schema = """
        SELECT 'column ' || c.table_name || '.' || c.column_name || ' ' || format_type(a.atttypid, a.atttypmod)
            || CASE WHEN c.is_nullable = 'YES' THEN ' null' ELSE ' not null' END
            || CASE WHEN c.is_identity = 'YES' THEN ' identity' ELSE '' END
        FROM information_schema.columns c
        JOIN information_schema.tables t USING (table_schema, table_name)
        JOIN pg_attribute a ON a.attrelid = format('%I.%I', c.table_schema, c.table_name)::regclass AND a.attname = c.column_name
        WHERE c.table_schema = 'public' AND t.table_type = 'BASE TABLE' AND c.table_name <> 'flyway_schema_history'
        UNION ALL
        SELECT 'constraint ' || conrelid::regclass || ' ' || conname || ' ' || pg_get_constraintdef(oid)
        FROM pg_constraint
        WHERE connamespace = 'public'::regnamespace AND conrelid::regclass::text <> 'flyway_schema_history'
        UNION ALL
        SELECT 'index ' || indexdef FROM pg_indexes
        WHERE schemaname = 'public' AND tablename <> 'flyway_schema_history'
        """;

    [Fact]
    public async Task Migrations_and_classes_describe_the_same_tables()
    {
        await using var fromClasses = factory.WithWebHostBuilder(b =>
            b.UseSetting("Connectors:Postgres:ConnectionString", factory.ConnectionStringFor("from_classes")));
        using var scope = fromClasses.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

        var migrations = await factory.QueryAsync(PostgreSqlBuilder.DefaultDatabase, Schema);
        var classes = await factory.QueryAsync("from_classes", Schema);

        classes.ShouldNotBeEmpty();
        migrations.Except(classes).ShouldBeEmpty("Only in the SQL files: update the classes in libs/api/connectors/postgres/src");
        classes.Except(migrations).ShouldBeEmpty("Only in the classes: add a file to libs/api/connectors/postgres/migrations");
    }
}
