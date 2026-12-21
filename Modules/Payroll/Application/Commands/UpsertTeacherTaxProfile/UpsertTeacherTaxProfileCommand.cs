using MediatR;

namespace Modules.Payroll.Application.Commands.UpsertTeacherTaxProfile
{
    /// <summary>
    /// With an Id: changes that version of the teacher's contract type. Without: assigns a contract type from the given
    /// month, or replaces the version that already starts in that month.
    /// </summary>
    public class UpsertTeacherTaxProfileCommand : IRequest<Guid>, BuildingBlocks.Identity.IReferencesUsers
    {
        public Guid? Id { get; set; }
        public Guid TeacherId { get; set; }
        public Guid ContractTypeId { get; set; }
        public int Dependents { get; set; }
        public int EffectiveYear { get; set; }
        public int EffectiveMonth { get; set; }
        public string? Note { get; set; }

        public IEnumerable<Guid?> ReferencedUserIds() => new Guid?[] { TeacherId };
    }
}
