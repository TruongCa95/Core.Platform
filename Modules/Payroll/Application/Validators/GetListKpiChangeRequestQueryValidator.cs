using FluentValidation;
using Modules.Payroll.Application.Queries.GetListKpiChangeRequest;

namespace Modules.Payroll.Application.Validators
{
    public class GetListKpiChangeRequestQueryValidator : AbstractValidator<GetListKpiChangeRequestQuery>
    {
        public GetListKpiChangeRequestQueryValidator()
        {
            this.MonthMustExist(x => (x.Year, x.Month));
            RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue).WithMessage("Trạng thái không hợp lệ.");
        }
    }
}
