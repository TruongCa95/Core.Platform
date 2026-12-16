namespace BuildingBlocks.Models
{
    /// <summary>The caller lost the permission an operation needs while it was running. Maps to HTTP 403.</summary>
    public sealed class OperationNotAllowedException : Exception
    {
        public OperationNotAllowedException() : base("You are not allowed to perform this operation.") { }
    }
}
