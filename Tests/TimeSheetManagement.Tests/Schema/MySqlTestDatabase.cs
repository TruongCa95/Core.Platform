using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Testcontainers.MySql;
using Xunit;

namespace TimeSheetManagement.Tests.Schema;

/// <summary>
/// A throwaway MySQL database for integration tests (Phase F3, decision D18).
/// 1. If TEST_MYSQL_CONNECTION is set (a server connection string without a database), a database named
///    coreplat_test_&lt;random&gt; is created on that server and dropped on dispose. Only that prefix is ever dropped.
/// 2. Otherwise, if Docker is available (CI), a mysql:8.0.42 container is started.
/// 3. Otherwise the test is skipped, with the reason in the report.
/// </summary>
public sealed class MySqlTestDatabase : IAsyncDisposable
{
    public const string DatabasePrefix = "coreplat_test_";

    /// <summary>The live server version; fixed so that no test depends on auto-detection.</summary>
    public static readonly ServerVersion ServerVersion = new MySqlServerVersion(new Version(8, 0, 42));

    private readonly string _serverConnectionString;
    private readonly MySqlContainer? _container;

    private MySqlTestDatabase(string serverConnectionString, string database, MySqlContainer? container)
    {
        _serverConnectionString = serverConnectionString;
        Database = database;
        _container = container;
        ConnectionString = new MySqlConnectionStringBuilder(serverConnectionString) { Database = database }.ConnectionString;
    }

    public string Database { get; }
    public string ConnectionString { get; }

    public static async Task<MySqlTestDatabase> CreateAsync()
    {
        var server = Environment.GetEnvironmentVariable("TEST_MYSQL_CONNECTION");
        if (!string.IsNullOrWhiteSpace(server))
        {
            var database = DatabasePrefix + Guid.NewGuid().ToString("N")[..12];
            var db = new MySqlTestDatabase(server, database, null);
            await db.ExecuteOnServerAsync(
                $"CREATE DATABASE `{database}` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci");
            return db;
        }

        MySqlContainer container;
        try
        {
            container = new MySqlBuilder("mysql:8.0.42").WithDatabase("coreplat_test").Build();
            await container.StartAsync();
        }
        catch (Exception e) when (e is not SkipException)
        {
            throw new SkipException(
                "No MySQL for integration tests: set TEST_MYSQL_CONNECTION or install Docker. (" + e.GetType().Name + ")");
        }

        var builder = new MySqlConnectionStringBuilder(container.GetConnectionString()) { Database = "" };
        return new MySqlTestDatabase(builder.ConnectionString, "coreplat_test", container);
    }

    public MySqlDBContext CreateContext() =>
        new(new DbContextOptionsBuilder<MySqlDBContext>().UseMySql(ConnectionString, ServerVersion).Options);

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    /// <summary>Columns, indexes and foreign keys, in the format of live-schema.reference.txt.</summary>
    public async Task<List<string>> DescribeAsync()
    {
        const string sql = """
            SELECT LOWER(TABLE_NAME), CONCAT_WS(' | ', COLUMN_NAME, COLUMN_TYPE, IS_NULLABLE, IFNULL(COLUMN_DEFAULT,'<null>'),
                   EXTRA, IFNULL(COLLATION_NAME,''))
            FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE()
            UNION ALL
            SELECT LOWER(TABLE_NAME), CONCAT_WS(' | ', INDEX_NAME, NON_UNIQUE, GROUP_CONCAT(COLUMN_NAME ORDER BY SEQ_IN_INDEX))
            FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() GROUP BY TABLE_NAME, INDEX_NAME, NON_UNIQUE
            UNION ALL
            SELECT LOWER(k.TABLE_NAME), CONCAT_WS(' | ', k.CONSTRAINT_NAME, GROUP_CONCAT(k.COLUMN_NAME ORDER BY k.ORDINAL_POSITION),
                   LOWER(k.REFERENCED_TABLE_NAME), GROUP_CONCAT(k.REFERENCED_COLUMN_NAME ORDER BY k.ORDINAL_POSITION), r.DELETE_RULE)
            FROM information_schema.KEY_COLUMN_USAGE k
            JOIN information_schema.REFERENTIAL_CONSTRAINTS r
              ON r.CONSTRAINT_SCHEMA = k.TABLE_SCHEMA AND r.CONSTRAINT_NAME = k.CONSTRAINT_NAME
            WHERE k.TABLE_SCHEMA = DATABASE()
            GROUP BY k.TABLE_NAME, k.CONSTRAINT_NAME, k.REFERENCED_TABLE_NAME, r.DELETE_RULE
            """;
        var rows = new List<string>();
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var table = reader.GetString(0);
            if (table != "__efmigrationshistory") rows.Add($"{table} | {reader.GetString(1)}");
        }
        rows.Sort(StringComparer.Ordinal);
        return rows;
    }

    public async ValueTask DisposeAsync()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
            return;
        }
        if (Database.StartsWith(DatabasePrefix, StringComparison.Ordinal))
        {
            await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS `{Database}`");
        }
    }

    private async Task ExecuteOnServerAsync(string sql)
    {
        await using var connection = new MySqlConnection(_serverConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
