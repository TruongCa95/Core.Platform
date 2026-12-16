namespace BuildingBlocks.Models
{
    public interface IUserContextQuery
    {
        Guid? CurrentUserId { get; set; }
        bool IsFullAccess { get; }
    }
}
