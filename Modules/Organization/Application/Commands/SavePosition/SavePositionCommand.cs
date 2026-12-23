using MediatR;

namespace Modules.Organization.Application.Commands.SavePosition
{
    /// <summary>Creates a position (no <see cref="Id"/>) or edits one. A position is never deleted: it is deactivated.</summary>
    public sealed class SavePositionCommand : IRequest<Guid>
    {
        public Guid? Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        /// <summary>Its holders teach classes (can be scheduled). Set by the tenant; no code depends on a position code.</summary>
        public bool IsTeaching { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
