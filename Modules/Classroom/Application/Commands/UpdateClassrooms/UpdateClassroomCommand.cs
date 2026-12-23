using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Enums;
using MediatR;
using Modules.Classroom.Authorization;

namespace Modules.Classroom.Application.Commands.UpdateClassrooms
{
    public class UpdateClassroomCommand : IRequest<bool>, IReferencesUsers, IReferencesOrgUnits, IUnitScopedRequest
    {
        public Guid Id { get; set; }

        public string? ClassCode { get; set; }

        public string? ClassName { get; set; }

        public string? Location { get; set; }

        public int NumberOfStudent { get; set; }

        public LevelEnums Level { get; set; }

        public ClassRoomStatusEnums Status { get; set; } = ClassRoomStatusEnums.Active;

        public decimal Allowance { get; set; } = 0;

        public Guid? TeacherId { get; set; }

        /// <summary>The new unit; null keeps the current one. Moving a class needs the scope of both units.</summary>
        public Guid? OrgUnitId { get; set; }

        /// <summary>Null keeps the current one.</summary>
        public DeliveryModeEnums? DeliveryMode { get; set; }

        [JsonIgnore]
        public string ScopePermission => ClassroomAuthorizationCatalog.Update;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedUserIds() => new[] { TeacherId };

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new[] { OrgUnitId };
    }
}
