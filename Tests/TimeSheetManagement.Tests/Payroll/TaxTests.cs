using System.Linq.Expressions;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore.Query;
using Modules.Payroll.Application.Commands.DeleteTaxContractType;
using Modules.Payroll.Application.Commands.DeleteTaxRule;
using Modules.Payroll.Application.Commands.DeleteTeacherTaxProfile;
using Modules.Payroll.Application.Commands.UpsertTaxContractType;
using Modules.Payroll.Application.Commands.UpsertTaxRule;
using Modules.Payroll.Application.Commands.UpsertTeacherTaxProfile;
using Modules.Payroll.Application.Queries.GetListTeacherTaxProfile;
using Modules.Payroll.Application.Queries.GetTaxConfiguration;
using Modules.Payroll.Application.Queries.PreviewTax;
using Modules.Classroom.Application.Services;
using Modules.Payroll.Application.Services;
using Modules.Timesheet.Application.Services;
using Modules.Payroll.Application.Validators;
using Modules.Payroll.Contracts;
using Xunit;

namespace TimeSheetManagement.Tests.Payroll;

public class TaxCalculatorTests
{
    private static TaxPlan Plan(TaxMethod method, decimal rate = 0, decimal? threshold = null, decimal personal = 0,
        decimal dependent = 0, int dependents = 0, params TaxBracket[] brackets) =>
        new(Guid.Empty, "Test", method, rate, threshold, personal, dependent, brackets, dependents);

    // The 7 monthly bands used as a sample (the screen offers them as a template to check against current law).
    private static readonly TaxBracket[] SevenBands =
    {
        new(5_000_000, 0.05m), new(10_000_000, 0.10m), new(18_000_000, 0.15m), new(32_000_000, 0.20m),
        new(52_000_000, 0.25m), new(80_000_000, 0.30m), new(null, 0.35m)
    };

    [Fact]
    public void FlatKeepsTheFormerTwoPercent()
    {
        Assert.Equal(200_000m, Plan(TaxMethod.Flat, 0.02m).Compute(10_000_000));
        Assert.Equal(200_000m, TaxPlan.Fallback.Compute(10_000_000));
    }

    [Theory]
    [InlineData(1_999_999, 0)]
    [InlineData(2_000_000, 200_000)]
    [InlineData(5_000_000, 500_000)]
    public void ThresholdWithholdsTheWholeAmountOnlyFromTheThreshold(decimal gross, decimal expected)
        => Assert.Equal(expected, Plan(TaxMethod.Threshold, 0.10m, 2_000_000).Compute(gross));

    [Theory]
    [InlineData(11_000_000, 0, 0)]            // nothing taxable after the personal deduction
    [InlineData(16_000_000, 0, 250_000)]      // 5M taxable: 5M × 5%
    [InlineData(21_000_000, 0, 750_000)]      // 10M taxable: 250k + 5M × 10%
    [InlineData(25_400_000, 1, 750_000)]      // one dependant removes 4.4M: still 10M taxable
    [InlineData(111_000_000, 0, 25_150_000)]  // 100M taxable reaches the open top band
    public void ProgressiveTaxesBandByBandAfterDeductions(decimal gross, int dependents, decimal expected)
        => Assert.Equal(expected, Plan(TaxMethod.Progressive, personal: 11_000_000, dependent: 4_400_000, dependents: dependents, brackets: SevenBands).Compute(gross));

    [Fact]
    public void NoIncomeMeansNoTax() => Assert.Equal(0, Plan(TaxMethod.Flat, 0.1m).Compute(0));

    [Fact]
    public void ValidationExplainsBrokenRules()
    {
        Assert.NotNull(TaxCalculator.Validate(TaxMethod.Flat, 1.5m, null, 0, 0, Array.Empty<TaxBracket>()));
        Assert.NotNull(TaxCalculator.Validate(TaxMethod.Threshold, 0.1m, null, 0, 0, Array.Empty<TaxBracket>()));
        Assert.NotNull(TaxCalculator.Validate(TaxMethod.Progressive, 0, null, 0, 0, Array.Empty<TaxBracket>()));
        Assert.NotNull(TaxCalculator.Validate(TaxMethod.Progressive, 0, null, 0, 0, new[] { new TaxBracket(5, 0.05m), new TaxBracket(3, 0.1m), new TaxBracket(null, 0.2m) }));
        Assert.NotNull(TaxCalculator.Validate(TaxMethod.Progressive, 0, null, 0, 0, new[] { new TaxBracket(5, 0.05m) }));
        Assert.Null(TaxCalculator.Validate(TaxMethod.Progressive, 0, null, 11, 4, SevenBands));
    }
}

public class TaxServiceTests
{
    private readonly PayrollUnitOfWork _uow = new();
    private readonly TaxContractType _default = new() { Code = "DEFAULT", Name = "Mặc định", IsDefault = true };
    private readonly TaxContractType _collaborator = new() { Code = "CTV", Name = "Cộng tác viên" };

    // Months relative to today, as the lock check compares with the real clock.
    private static readonly DateTime ThisMonth = new(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
    private static DateTime Month(int offset) => ThisMonth.AddMonths(offset);

    public TaxServiceTests()
    {
        _uow.Types.Items.AddRange(new[] { _default, _collaborator });
        _uow.Rules.Items.Add(new TaxRule { ContractTypeId = _default.Id, EffectiveYear = 2000, EffectiveMonth = 1, Method = TaxMethod.Flat, Rate = 0.02m });
        _uow.Rules.Items.Add(Rule(_collaborator.Id, Month(-12), TaxMethod.Threshold, 0.10m, 2_000_000));
        _uow.Rules.Items.Add(Rule(_collaborator.Id, Month(-6), TaxMethod.Flat, 0.05m));
    }

    private static TaxRule Rule(Guid typeId, DateTime from, TaxMethod method, decimal rate, decimal? threshold = null) =>
        new() { ContractTypeId = typeId, EffectiveYear = from.Year, EffectiveMonth = from.Month, Method = method, Rate = rate, Threshold = threshold };

    private void Lock(DateTime month) =>
        _uow.Periods.Items.Add(new TimesheetPeriod { Year = month.Year, Month = month.Month, LockAt = DateTime.UtcNow.AddDays(-1) });

    private static UpsertTaxRuleCommand FlatRule(Guid typeId, DateTime from, decimal rate, Guid? id = null) => new()
    {
        Id = id, ContractTypeId = typeId, EffectiveYear = from.Year, EffectiveMonth = from.Month, Method = TaxMethod.Flat, Rate = rate,
    };

    private Task<Guid> SaveRule(UpsertTaxRuleCommand command) => new UpsertTaxRuleCommandHandler(_uow, new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow))).Handle(command, default);
    private Task<bool> DeleteRule(Guid id) => new DeleteTaxRuleCommandHandler(_uow, new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow))).Handle(new DeleteTaxRuleCommand(id), default);
    private Task<Guid> SaveProfile(UpsertTeacherTaxProfileCommand command) => new UpsertTeacherTaxProfileCommandHandler(_uow, new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow))).Handle(command, default);
    private Task<List<TaxContractTypeDTO>> Configuration() => new GetTaxConfigurationQueryHandler(_uow, new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow))).Handle(new GetTaxConfigurationQuery(), default);
    private List<TaxRule> ActiveCollaboratorRules => _uow.Rules.Items.Where(r => r.IsActive && r.ContractTypeId == _collaborator.Id).ToList();

    [Fact]
    public async Task ATeacherWithoutProfileGetsTheDefaultType()
    {
        var plans = await new TaxService(_uow).ResolveAsync(new (Guid?, int, int)[] { (Guid.NewGuid(), 2026, 12), (null, 2026, 12) });
        Assert.All(plans.Values, p => Assert.Equal(_default.Id, p.ContractTypeId));
    }

    [Fact]
    public async Task TheProfileAndRuleInForceThatMonthApply()
    {
        var teacher = Guid.NewGuid();
        var from = Month(-9);
        _uow.Profiles.Items.Add(new TeacherTaxProfile { TeacherId = teacher, ContractTypeId = _collaborator.Id, EffectiveYear = from.Year, EffectiveMonth = from.Month });
        var before = Month(-10);
        var after = Month(-1);

        var plans = await new TaxService(_uow).ResolveAsync(new (Guid?, int, int)[]
        {
            (teacher, before.Year, before.Month), (teacher, from.Year, from.Month), (teacher, after.Year, after.Month),
        });

        Assert.Equal(_default.Id, plans[(teacher, before.Year, before.Month)].ContractTypeId);   // before the profile
        Assert.Equal(TaxMethod.Threshold, plans[(teacher, from.Year, from.Month)].Method);       // CTV, first version
        Assert.Equal(0.05m, plans[(teacher, after.Year, after.Month)].Rate);                     // CTV, later version
    }

    [Fact]
    public async Task APastMonthThatIsNotLockedCanBeConfigured()
    {
        await SaveRule(FlatRule(_collaborator.Id, Month(-3), 0.07m));
        Assert.Contains(ActiveCollaboratorRules, r => r.Rate == 0.07m);

        var teacher = Guid.NewGuid();
        await SaveProfile(new UpsertTeacherTaxProfileCommand
        {
            TeacherId = teacher, ContractTypeId = _collaborator.Id, EffectiveYear = Month(-3).Year, EffectiveMonth = Month(-3).Month,
        });
        Assert.Single(_uow.Profiles.Items, p => p.TeacherId == teacher && p.IsActive);
    }

    [Fact]
    public async Task AChangeThatWouldAlterALockedMonthIsRefused()
    {
        Lock(Month(-2));

        // From 3 months ago: covers the locked month.
        var error = await Assert.ThrowsAsync<ArgumentException>(() => SaveRule(FlatRule(_collaborator.Id, Month(-3), 0.07m)));
        Assert.Contains("đã chốt công", error.Message);

        // From last month: after the locked month, so allowed.
        await SaveRule(FlatRule(_collaborator.Id, Month(-1), 0.07m));

        // The version that covers the locked month can no longer be deleted, and is shown as not editable.
        var covering = ActiveCollaboratorRules.Single(r => r.Rate == 0.05m);
        await Assert.ThrowsAsync<ArgumentException>(() => DeleteRule(covering.Id));
        var dto = (await Configuration()).Single(t => t.Id == _collaborator.Id).Rules.Single(r => r.Id == covering.Id);
        Assert.False(dto.Editable);
    }

    [Fact]
    public async Task ALockedMonthMayBeCoveredByANewVersionThatMeansTheSame()
    {
        Lock(Month(-2));
        await SaveRule(FlatRule(_collaborator.Id, Month(-3), 0.05m));   // same 5% as the version in force then
        Assert.Equal(3, ActiveCollaboratorRules.Count);
    }

    [Fact]
    public async Task EditingAVersionChangesThatVersionInPlace()
    {
        var id = await SaveRule(FlatRule(_collaborator.Id, Month(1), 0.03m));
        var moved = await SaveRule(FlatRule(_collaborator.Id, Month(2), 0.04m, id));

        Assert.Equal(id, moved);
        var rule = Assert.Single(ActiveCollaboratorRules, r => r.Id == id);
        Assert.Equal((Month(2).Year, Month(2).Month, 0.04m), (rule.EffectiveYear, rule.EffectiveMonth, rule.Rate));
        Assert.DoesNotContain(ActiveCollaboratorRules, r => r.EffectiveYear == Month(1).Year && r.EffectiveMonth == Month(1).Month);
    }

    [Fact]
    public async Task EditingAVersionOntoAnotherVersionsMonthIsRefused()
    {
        var id = await SaveRule(FlatRule(_collaborator.Id, Month(1), 0.03m));
        await Assert.ThrowsAsync<ArgumentException>(() => SaveRule(FlatRule(_collaborator.Id, Month(-6), 0.03m, id)));
    }

    [Fact]
    public async Task SavingANewVersionInTheSameMonthReplacesIt()
    {
        var first = await SaveRule(FlatRule(_collaborator.Id, Month(1), 0.03m));
        var second = await SaveRule(FlatRule(_collaborator.Id, Month(1), 0.04m));

        Assert.Equal(first, second);
        Assert.Equal(0.04m, Assert.Single(ActiveCollaboratorRules, r => r.Id == first).Rate);
    }

    [Fact]
    public async Task DeletingARuleRemovesItFromTheConfiguration()
    {
        var id = await SaveRule(FlatRule(_collaborator.Id, Month(1), 0.03m));
        Assert.True(await DeleteRule(id));

        var configuration = await Configuration();
        Assert.DoesNotContain(configuration.SelectMany(t => t.Rules), r => r.Id == id);

        // The month can be used again although the deleted row is still there.
        await SaveRule(FlatRule(_collaborator.Id, Month(1), 0.06m));
        Assert.Contains(ActiveCollaboratorRules, r => r.Rate == 0.06m);
    }

    [Fact]
    public async Task DeletingAProfileAndAContractTypeIsSaved()
    {
        var profileId = await SaveProfile(new UpsertTeacherTaxProfileCommand
        {
            TeacherId = Guid.NewGuid(), ContractTypeId = _collaborator.Id, Dependents = 1, EffectiveYear = Month(1).Year, EffectiveMonth = Month(1).Month,
        });
        Assert.True(await new DeleteTeacherTaxProfileCommandHandler(_uow, new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow))).Handle(new DeleteTeacherTaxProfileCommand(profileId), default));
        Assert.Empty(await new GetListTeacherTaxProfileQueryHandler(_uow, new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow))).Handle(new GetListTeacherTaxProfileQuery(), default));

        Assert.True(await new DeleteTaxContractTypeCommandHandler(_uow).Handle(new DeleteTaxContractTypeCommand(_collaborator.Id), default));
        Assert.False(_collaborator.IsActive);
        Assert.Empty(ActiveCollaboratorRules);
    }

    [Fact]
    public async Task TheDefaultTypeAndATypeInUseCannotBeDeleted()
    {
        var handler = new DeleteTaxContractTypeCommandHandler(_uow);
        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new DeleteTaxContractTypeCommand(_default.Id), default));
        _uow.Profiles.Items.Add(new TeacherTaxProfile { TeacherId = Guid.NewGuid(), ContractTypeId = _collaborator.Id, EffectiveYear = 2026, EffectiveMonth = 12 });
        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new DeleteTaxContractTypeCommand(_collaborator.Id), default));
    }

    [Fact]
    public async Task MakingAnotherTypeDefaultMovesTheFlag()
    {
        await new UpsertTaxContractTypeCommandHandler(_uow, new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow))).Handle(
            new UpsertTaxContractTypeCommand { Id = _collaborator.Id, Code = "CTV", Name = "Cộng tác viên", IsDefault = true, DisplayOrder = 1 }, default);
        Assert.True(_collaborator.IsDefault);
        Assert.False(_default.IsDefault);
    }

    [Fact]
    public async Task TheDefaultCannotMoveWhenItWouldChangeALockedMonth()
    {
        Lock(Month(-2));   // default withholds 2% then, CTV 5%
        await Assert.ThrowsAsync<ArgumentException>(() => new UpsertTaxContractTypeCommandHandler(_uow, new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow))).Handle(
            new UpsertTaxContractTypeCommand { Id = _collaborator.Id, Code = "CTV", Name = "Cộng tác viên", IsDefault = true }, default));
        Assert.True(_default.IsDefault);
    }

    [Fact]
    public void TaxInputIsCheckedByTheValidators()
    {
        var badRule = new UpsertTaxRuleCommandValidator().Validate(new UpsertTaxRuleCommand
        {
            ContractTypeId = _collaborator.Id, EffectiveYear = 2027, EffectiveMonth = 13, Method = TaxMethod.Flat, Rate = 2m,
        });
        Assert.Equal(2, badRule.Errors.Count);   // impossible month, rate over 100%

        Assert.False(new UpsertTaxContractTypeCommandValidator().Validate(new UpsertTaxContractTypeCommand { Code = "ctv-1", Name = "CTV" }).IsValid);
        Assert.True(new UpsertTaxContractTypeCommandValidator().Validate(new UpsertTaxContractTypeCommand { Code = "ctv_1", Name = "CTV" }).IsValid);

        var profile = new UpsertTeacherTaxProfileCommand { ContractTypeId = _collaborator.Id, Dependents = 51, EffectiveYear = 2027, EffectiveMonth = 1 };
        Assert.Equal(2, new UpsertTeacherTaxProfileCommandValidator().Validate(profile).Errors.Count);   // no teacher, too many dependants
        profile.Id = Guid.NewGuid();
        profile.Dependents = 1;
        Assert.True(new UpsertTeacherTaxProfileCommandValidator().Validate(profile).IsValid);   // editing keeps its teacher
    }

    [Fact]
    public async Task PreviewUsesThePayrollArithmetic()
    {
        var result = await new PreviewTaxQueryHandler().Handle(
            new PreviewTaxQuery { Method = TaxMethod.Threshold, Rate = 0.1m, Threshold = 2_000_000, Gross = 3_000_000 }, default);
        Assert.Null(result.Error);
        Assert.Equal(300_000m, result.Tax);
        Assert.Equal(2_700_000m, result.Net);
    }
}
