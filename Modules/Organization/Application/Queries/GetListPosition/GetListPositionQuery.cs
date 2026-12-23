using MediatR;

namespace Modules.Organization.Application.Queries.GetListPosition
{
    /// <summary>The tenant's job positions (a short catalog: not paged).</summary>
    public sealed class GetListPositionQuery : IRequest<IReadOnlyList<PositionResult>>
    {
        public bool IncludeInactive { get; set; }
    }
}
