using MediatR;

namespace Modules.Organization.Application.Commands.ImportTeachers
{
    /// <summary>
    /// Creates the employee records of the people who taught so far (class teachers, scheduled teachers, substitutes),
    /// once per tenant and safe to repeat: who already has a record is skipped. Each gets an assignment to
    /// <see cref="PositionId"/> (chosen by the caller: no position code is assumed) at every unit they taught at, from
    /// the first day they taught there (D1-8). Classes without a unit give no assignment; those people are listed.
    /// </summary>
    public sealed class ImportTeachersCommand : IRequest<ImportTeachersResult>
    {
        public Guid PositionId { get; set; }
    }
}
