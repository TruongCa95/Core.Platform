using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using BuildingBlocks.Authorization.Catalog;
using Microsoft.Extensions.DependencyInjection;
using TimeSheetManagement.Tests.Security;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>
/// The business catalog is defined in code here; the Auth service syncs its Permissions table from an exported copy
/// (Phase 2). These tests keep the export identical to the code, in this repository and, when the Auth service's
/// repository is checked out next to this one, in its copy too. Set UPDATE_AUTHZ_CATALOG=1 to rewrite both files.
/// </summary>
[Collection(PhaseSCollection.Name)]
public sealed class CatalogExportTests : IClassFixture<SecuredApiFactory>
{
    private const string RelativeExport = "docs/authorization/catalog/core-platform-catalog.json";
    private const string RelativeJavaCopy = "../../Identity.Auth/auth-service/src/main/resources/authz/core-platform-catalog.json";

    private readonly SecuredApiFactory _factory;

    public CatalogExportTests(SecuredApiFactory factory) => _factory = factory;

    [Fact]
    public void ExportedCatalogMatchesTheCode()
    {
        var expected = Export(_factory.Services.GetRequiredService<AuthorizationCatalog>());
        var exportPath = Path.Combine(SolutionDirectory(), RelativeExport);
        var javaPath = Path.GetFullPath(Path.Combine(SolutionDirectory(), RelativeJavaCopy));

        if (Environment.GetEnvironmentVariable("UPDATE_AUTHZ_CATALOG") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(exportPath)!);
            File.WriteAllText(exportPath, expected);
            if (Directory.Exists(Path.GetDirectoryName(Path.GetDirectoryName(javaPath))))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(javaPath)!);
                File.WriteAllText(javaPath, expected);
            }
        }

        Assert.True(File.Exists(exportPath), $"Missing {RelativeExport}: run the tests once with UPDATE_AUTHZ_CATALOG=1.");
        Assert.Equal(expected, File.ReadAllText(exportPath).Replace("\r\n", "\n"));
        if (File.Exists(javaPath))
            Assert.Equal(expected, File.ReadAllText(javaPath).Replace("\r\n", "\n"));
    }

    /// <summary>Deterministic JSON: modules and permissions ordered by code, LF line endings.</summary>
    internal static string Export(AuthorizationCatalog catalog)
    {
        var document = new
        {
            source = "Core.Platform",
            modules = catalog.Modules.OrderBy(m => m.Code, StringComparer.Ordinal)
                .Select(m => new { code = m.Code, name = m.Name }),
            permissions = catalog.Permissions.OrderBy(p => p.Code, StringComparer.Ordinal).Select(p => new
            {
                code = p.Code,
                module = p.ModuleCode,
                kind = p.Kind == PermissionKind.Access ? "ACCESS" : "ACTION",
                scope = p.Scope == PermissionScope.Platform ? "PLATFORM" : "TENANT",
                delegable = p.IsDelegable,
                highRisk = p.IsHighRisk,
                description = p.Description,
                unitScopable = p.IsUnitScopable
            })
        };
        var json = JsonSerializer.Serialize(document, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        return json.Replace("\r\n", "\n") + "\n";
    }

    private static string SolutionDirectory([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", ".."));
}
