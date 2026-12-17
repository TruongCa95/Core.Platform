using FluentValidation;
using Modules.Payroll.Application.Queries.GetKpiMonthInfo;

namespace Modules.Payroll.Application.Validators
{
    public class GetKpiMonthInfoQueryValidator : AbstractValidator<GetKpiMonthInfoQuery>
    {
        public GetKpiMonthInfoQueryValidator() => this.MonthMustExist(x => (x.Year, x.Month));
    }
}
