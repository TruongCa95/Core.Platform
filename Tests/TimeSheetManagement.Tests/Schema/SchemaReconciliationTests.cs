using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using MySqlConnector;
using Xunit;

namespace TimeSheetManagement.Tests.Schema;

/// <summary>
/// Phase F1/F3: migrations rebuild the live schema exactly, the reconciliation migration is a no-op where the
/// objects exist, it refuses to invent data, and the model has no changes missing from the migrations.
/// See docs/reference/schema-reconciliation.md.
/// </summary>
[Collection(SchemaCollection.Name)]
public sealed class SchemaReconciliationTests
{
    private const string LastMigrationBeforeReconcile = "20261211070552_AddAnnouncements";
    private const string ReconcileMigration = "20261214000000_ReconcileLiveSchema";

    [Fact]
    public void ModelHasNoChangesMissingFromMigrations()
    {
        // The equivalent of `dotnet ef migrations has-pending-model-changes`; needs no database.
        using var context = new MySqlDBContext(new DbContextOptionsBuilder<MySqlDBContext>()
            .UseMySql("server=unused", MySqlTestDatabase.ServerVersion).Options);

        IModel? snapshot = context.GetService<IMigrationsAssembly>().ModelSnapshot?.Model;
        Assert.NotNull(snapshot);
        if (snapshot is IMutableModel mutable) snapshot = mutable.FinalizeModel();
        snapshot = context.GetService<IModelRuntimeInitializer>().Initialize(snapshot);

        var differences = context.GetService<IMigrationsModelDiffer>().GetDifferences(
            snapshot.GetRelationalModel(), context.GetService<IDesignTimeModel>().Model.GetRelationalModel());

        Assert.True(differences.Count == 0,
            "Model changes without a migration: " + string.Join(", ", differences.Select(d => d.GetType().Name)));
    }

    [SkippableFact]
    public async Task MigrationsBuildExactlyTheLiveSchema()
    {
        await using var db = await MySqlTestDatabase.CreateAsync();
        await using (var context = db.CreateContext())
        {
            await context.Database.MigrateAsync();
        }

        var actual = await db.DescribeAsync();
        var expected = Reference();
        Assert.True(expected.SequenceEqual(actual),
            "Schema differs from live-schema.reference.txt.\nMissing: " + string.Join("\n  ", expected.Except(actual)) +
            "\nUnexpected: " + string.Join("\n  ", actual.Except(expected)));
    }

    [SkippableFact]
    public async Task ReconcileMigrationChangesNothingWhereObjectsExist()
    {
        await using var db = await MySqlTestDatabase.CreateAsync();
        await using (var context = db.CreateContext())
        {
            await context.Database.MigrateAsync();
        }
        await db.ExecuteAsync(
            "INSERT INTO ClassRooms (Id, ClassCode, Location, ClassName, NumberOfStudent, TeacherId, IsActive, CreatedBy, " +
            "UpdatedBy, CreatedDate, UpdatedDate, Level, Status, Allowance) VALUES (UUID(), 'C-1', 'x', 'x', 1, UUID(), 1, " +
            "'t', 't', NOW(), NOW(), 0, 0, 0)");
        var before = await db.DescribeAsync();

        // As on the live database: every object exists, the migration has not run yet.
        await db.ExecuteAsync($"DELETE FROM __EFMigrationsHistory WHERE MigrationId = '{ReconcileMigration}'");
        await using (var context = db.CreateContext())
        {
            await context.Database.MigrateAsync();
        }

        Assert.Equal(before, await db.DescribeAsync());
        Assert.Equal(1, await db.ScalarAsync("SELECT COUNT(*) FROM ClassRooms"));
        Assert.Equal(1, await db.ScalarAsync(
            $"SELECT COUNT(*) FROM __EFMigrationsHistory WHERE MigrationId = '{ReconcileMigration}'"));
    }

    [SkippableFact]
    public async Task ReconcileMigrationRefusesToInventTeacherIds()
    {
        await using var db = await MySqlTestDatabase.CreateAsync();
        await using (var context = db.CreateContext())
        {
            await context.GetService<IMigrator>().MigrateAsync(LastMigrationBeforeReconcile);
        }
        await db.ExecuteAsync(
            "INSERT INTO ClassRooms (Id, ClassCode, Location, ClassName, NumberOfStudent, IsActive, CreatedBy, UpdatedBy, " +
            "CreatedDate, UpdatedDate, Level, Status, Allowance) VALUES (UUID(), 'C-1', 'x', 'x', 1, 1, 't', 't', NOW(), " +
            "NOW(), 0, 0, 0)");

        await using (var context = db.CreateContext())
        {
            var error = await Assert.ThrowsAsync<MySqlException>(() => context.Database.MigrateAsync());
            Assert.Contains("reconcile_abort__", error.Message, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal(0, await db.ScalarAsync(
            "SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() " +
            "AND LOWER(TABLE_NAME) = 'classrooms' AND COLUMN_NAME = 'TeacherId'"));
        Assert.Equal(0, await db.ScalarAsync(
            $"SELECT COUNT(*) FROM __EFMigrationsHistory WHERE MigrationId = '{ReconcileMigration}'"));
    }

    private static List<string> Reference() =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Schema", "live-schema.reference.txt"))
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .OrderBy(line => line, StringComparer.Ordinal)
            .ToList();
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SchemaCollection
{
    public const string Name = "Schema (real MySQL)";
}
