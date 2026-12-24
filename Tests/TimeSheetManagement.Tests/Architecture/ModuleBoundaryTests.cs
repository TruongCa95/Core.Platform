using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Domain.Repositories;
using Xunit;

namespace TimeSheetManagement.Tests.Architecture;

/// <summary>
/// Module boundaries (docs/reference/module-boundaries.md): every table belongs to one module, and a module uses
/// only its own tables. Another module's data is reached through that module's Contracts, so a module can later move
/// to its own service (Payroll first) without its code reading tables it will no longer have.
///
/// The cross-module accesses that already exist are listed in <see cref="KnownViolations"/> and are being removed. A
/// new one fails the build; one that has been removed must also be taken off the list, so the list only shrinks.
/// </summary>
public class ModuleBoundaryTests
{
    /// <summary>Which module owns each repository of <see cref="IUnitOfWork"/> (one table each).</summary>
    public static readonly IReadOnlyDictionary<string, string> Owners = new Dictionary<string, string>
    {
        ["Classrooms"] = "Classroom",

        ["Students"] = "Student",
        ["StudentClasses"] = "Student",            // enrolments: maintained from the student form

        ["TimeSheets"] = "Timesheet",
        ["ClassRoomTimeSheets"] = "Timesheet",     // which class (and teacher) a session was for
        ["TimesheetReviews"] = "Timesheet",
        ["TimeSheetSchedules"] = "Timesheet",
        ["TimesheetPeriods"] = "Timesheet",        // month closing dates
        ["TimesheetSubmissions"] = "Timesheet",    // submit / finalize / reopen

        ["Salaries"] = "Payroll",
        ["KPICriterias"] = "Payroll",
        ["KPIScales"] = "Payroll",
        ["TeacherClassMonthlyKPIs"] = "Payroll",
        ["TaxContractTypes"] = "Payroll",
        ["TaxRules"] = "Payroll",
        ["TeacherTaxProfiles"] = "Payroll",
        ["PayrollPayments"] = "Payroll",
        ["RevenueEntries"] = "Payroll",
        ["KpiChangeRequests"] = "Payroll",      // KPI changes waiting for approval
        ["PayrollAdjustments"] = "Payroll",     // bonuses, penalties and corrections on approved pay

        ["Notifications"] = "Notification",
        ["Announcements"] = "Notification",

        ["Positions"] = "Organization",           // HR extension: job positions of the tenant
        ["Employees"] = "Organization",           // one record per person of the tenant
        ["EmployeeAssignments"] = "Organization", // dated center + position assignments

        ["WorkShifts"] = "WorkSchedule",          // HR extension, Phase 2: named shifts of the tenant
        ["WorkScheduleRules"] = "WorkSchedule",   // weekly repeating rules (their sessions are computed)
        ["WorkScheduleEntries"] = "WorkSchedule", // one-off shifts and stored exceptions
        ["AuditEntries"] = "Audit",               // the change log of every module (they write it through IAuditTrail)
        ["ApprovalProcessSettings"] = "Approval",
        ["ApprovalDefinitions"] = "Approval",
        ["ApprovalDefinitionVersions"] = "Approval",
        ["ApprovalLevels"] = "Approval",
        ["ApprovalInstances"] = "Approval",
        ["ApprovalInstanceUnits"] = "Approval",
        ["ApprovalTasks"] = "Approval",
        ["ApprovalTaskCandidates"] = "Approval",
        ["ApprovalActions"] = "Approval",
        ["ApprovalShadowRuns"] = "Approval",      // what Shadow mode would have done (written through IApprovalRequests.RecordShadowAsync)
        ["WorkConflictReviews"] = "WorkSchedule", // overlaps with teaching a manager has seen
    };

    /// <summary>
    /// Existing cross-module table accesses, as "Module -> Repository", to be replaced by calls to the owner's Contracts.
    /// Take an entry off once its last use is gone; never add one.
    /// </summary>
    private static readonly HashSet<string> KnownViolations = new(StringComparer.Ordinal)
    {
        // Classroom: none left (class changes raise ClassroomLevelChanged / ClassroomTeacherChanged / ClassroomDeleted,
        // handled by Timesheet and Student).

        // Payroll: none left (sessions, closing state and locked months come through IPayrollTimesheetSource;
        // classes through IClassroomQueries).

        // Timesheet: none left (classes through IClassroomQueries, students through IStudentQueries, rates and
        // payment state through IPayrollRates / IPayrollPaymentQueries).
    };

    private static readonly Regex RepositoryUse = new(@"[uU]nitOfWork\s*\.\s*(?<repo>[A-Z][A-Za-z]+)", RegexOptions.Compiled);
    private static readonly Regex UsingOtherModule = new(@"^\s*using\s+(static\s+)?Modules\.(?<module>\w+)\.(?<part>\w+)", RegexOptions.Compiled | RegexOptions.Multiline);

    [Fact]
    public void EveryTableHasAnOwner()
    {
        var repositories = typeof(IUnitOfWork).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(IRepository<>))
            .Select(p => p.Name)
            .ToList();

        var unowned = repositories.Where(r => !Owners.ContainsKey(r)).ToList();
        Assert.True(unowned.Count == 0, "Assign an owning module to: " + string.Join(", ", unowned));
        Assert.All(Owners.Values.Distinct(), module => Assert.True(Directory.Exists(Path.Combine(ModulesDirectory(), module)), $"No module folder {module}"));
    }

    [Fact]
    public void NoModuleStartsUsingAnotherModulesTables()
    {
        var added = CrossModuleUses().Where(u => !KnownViolations.Contains(u.Pair)).ToList();

        Assert.True(added.Count == 0,
            "A module uses another module's table. Ask the owning module through its Contracts instead:\n" +
            string.Join("\n", added.Select(u => $"  {u.Pair}  ({u.Location})")));
    }

    [Fact]
    public void TheKnownViolationsListOnlyWhatIsStillThere()
    {
        var present = CrossModuleUses().Select(u => u.Pair).ToHashSet(StringComparer.Ordinal);
        var gone = KnownViolations.Where(v => !present.Contains(v)).OrderBy(v => v, StringComparer.Ordinal).ToList();

        Assert.True(gone.Count == 0, "Fixed, take off KnownViolations: " + string.Join(", ", gone));
    }

    [Fact]
    public void ModulesReferenceEachOtherOnlyThroughContracts()
    {
        var offending = new List<string>();
        foreach (var (module, file) in ModuleSourceFiles())
        {
            foreach (Match match in UsingOtherModule.Matches(File.ReadAllText(file)))
            {
                var other = match.Groups["module"].Value;
                if (other != module && match.Groups["part"].Value != "Contracts")
                    offending.Add($"  {module} -> Modules.{other}.{match.Groups["part"].Value}  ({Relative(file)})");
            }
        }

        Assert.True(offending.Count == 0, "Use the other module's Contracts only:\n" + string.Join("\n", offending));
    }

    /// <summary>The folders a module's Application layer may have (README: module layout).</summary>
    private static readonly string[] ApplicationFolders = { "Commands", "Queries", "Validators", "Services", "EventHandlers", "Helpers", "Messages" };

    private static readonly Regex TopLevelType = new(
        @"^    (?:public|internal)\s+(?:(?:sealed|static|abstract|partial|readonly)\s+)*(?:class|interface|record|enum|struct)\s+(?<name>[A-Za-z_]\w*)",
        RegexOptions.Compiled | RegexOptions.Multiline);

    [Fact]
    public void EveryFileHoldsOneTypeNamedLikeTheFile()
    {
        var offending = new List<string>();
        foreach (var (_, file) in ModuleSourceFiles())
        {
            var names = TopLevelType.Matches(File.ReadAllText(file)).Select(m => m.Groups["name"].Value).ToList();
            if (names.Count == 0) continue;
            if (names.Count > 1) offending.Add($"  {Relative(file)}: {names.Count} types ({string.Join(", ", names)})");
            else if (!string.Equals(names[0], Path.GetFileNameWithoutExtension(file), StringComparison.OrdinalIgnoreCase))
                offending.Add($"  {Relative(file)}: type {names[0]}");
        }

        Assert.True(offending.Count == 0, "One type per file, named like the file:\n" + string.Join("\n", offending));
    }

    [Fact]
    public void ApplicationCodeLivesInTheStandardFolders()
    {
        var offending = new List<string>();
        foreach (var (module, file) in ModuleSourceFiles())
        {
            var parts = Path.GetRelativePath(Path.Combine(ModulesDirectory(), module), file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (parts[0] != "Application") continue;
            if (parts.Length < 3 || !ApplicationFolders.Contains(parts[1])) offending.Add($"  {Relative(file)}");
            // Validators belong in Validators/, not next to their command or query.
            else if (parts[1] is "Commands" or "Queries" && file.EndsWith("Validator.cs", StringComparison.Ordinal)) offending.Add($"  {Relative(file)}");
        }

        Assert.True(offending.Count == 0,
            $"Application code goes in {string.Join(", ", ApplicationFolders)} (validators in Validators):\n" + string.Join("\n", offending));
    }

    // ---- Scanning -------------------------------------------------------------------------------------------------

    private sealed record Use(string Pair, string Location);

    private static IEnumerable<Use> CrossModuleUses()
    {
        foreach (var (module, file) in ModuleSourceFiles())
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].TrimStart();
                if (line.StartsWith("//", StringComparison.Ordinal)) continue;   // commented-out code is not a use

                foreach (Match match in RepositoryUse.Matches(line))
                {
                    var repository = match.Groups["repo"].Value;
                    if (Owners.TryGetValue(repository, out var owner) && owner != module)
                        yield return new Use($"{module} -> {repository}", $"{Relative(file)}:{i + 1}");
                }
            }
        }
    }

    private static IEnumerable<(string Module, string File)> ModuleSourceFiles()
    {
        foreach (var moduleDir in Directory.GetDirectories(ModulesDirectory()))
        {
            var module = Path.GetFileName(moduleDir);
            foreach (var file in Directory.EnumerateFiles(moduleDir, "*.cs", SearchOption.AllDirectories))
            {
                var parts = Path.GetRelativePath(moduleDir, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (parts.Contains("obj") || parts.Contains("bin")) continue;
                yield return (module, file);
            }
        }
    }

    private static string Relative(string file) => Path.GetRelativePath(SolutionDirectory(), file).Replace('\\', '/');

    private static string ModulesDirectory() => Path.Combine(SolutionDirectory(), "Modules");

    private static string SolutionDirectory([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", ".."));
}
