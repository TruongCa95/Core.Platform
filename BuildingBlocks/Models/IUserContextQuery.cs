namespace BuildingBlocks.Models
{
    public interface IUserContextQuery
    {
        Guid? CurrentUserId { get; set; }
        List<string> Roles { get; set; }
        List<string> Permissions { get; set; }
        bool IsFullAccess { get; }
    }
}
