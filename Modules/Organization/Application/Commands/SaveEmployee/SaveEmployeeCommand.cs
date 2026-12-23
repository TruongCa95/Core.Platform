using BuildingBlocks.Identity;
using Domain.Enums;
using MediatR;

namespace Modules.Organization.Application.Commands.SaveEmployee
{
    /// <summary>
    /// Creates an employee (no <see cref="Id"/>) or edits one: the person's record, shared by every unit they work in,
    /// so only tenant-wide holders of the permission may do it (decision D1-13).
    /// </summary>
    public sealed class SaveEmployeeCommand : IRequest<Guid>, IReferencesUsers
    {
        public Guid? Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        /// <summary>The login of the person, or null without one.</summary>
        public Guid? UserId { get; set; }

        public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;

        public string? Note { get; set; }

        public IEnumerable<Guid?> ReferencedUserIds() => new[] { UserId };
    }
}
