using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListTeacherTaxProfile
{
    /// <summary>Every teacher's contract type versions, newest first per teacher.</summary>
    public class GetListTeacherTaxProfileQuery : IRequest<List<TeacherTaxProfileDTO>>
    {
    }
}
