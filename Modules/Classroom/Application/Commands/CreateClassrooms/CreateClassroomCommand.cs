using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Enums;
using MediatR;
using Modules.Classroom.Authorization;

namespace Modules.Classroom.Application.Commands.CreateClassroom
{
    public class CreateClassroomCommand : IRequest<Guid>, IReferencesUsers, IReferencesOrgUnits, IUnitScopedRequest
    {
        public string ClassCode { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public string ClassName { get; set; } = string.Empty;

        public LevelEnums Level { get; set; }

        public int NumberOfStudent { get; set; } = 1;

        public ClassRoomStatusEnums Status { get; set; } = ClassRoomStatusEnums.Active;

        public decimal Allowance { get; set; } = 0;

        public Guid? TeacherId { get; set; }

        /// <summary>The unit of the class; must be in the caller's scope.</summary>
        public Guid? OrgUnitId { get; set; }

        public DeliveryModeEnums DeliveryMode { get; set; } = DeliveryModeEnums.AtCenter;

        [JsonIgnore]
        public string ScopePermission => ClassroomAuthorizationCatalog.Create;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedUserIds() => new[] { TeacherId };

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new[] { OrgUnitId };
    }
}
