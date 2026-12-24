namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// A registered server-side way of finding approvers from the organization (level mode OrganizationalResolver). It is
    /// code, not data: a level names it by <see cref="Code"/>. It only proposes users; the resolver still limits them to
    /// the eligible and applies separation of duties.
    /// </summary>
    public interface IOrganizationalResolver
    {
        string Code { get; }

        /// <summary>The users to consider for one scope unit (null = tenant-wide), in a stable order.</summary>
        Task<IReadOnlyList<Guid>> ResolveAsync(Guid? orgUnitId, CancellationToken cancellationToken = default);
    }
}
