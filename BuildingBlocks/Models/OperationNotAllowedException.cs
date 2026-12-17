namespace BuildingBlocks.Models
{
    /// <summary>
    /// The caller may not do this (e.g. lost the permission while the operation ran, or the record is someone else's).
    /// Maps to HTTP 403; the message is shown to the user.
    /// </summary>
    public sealed class OperationNotAllowedException : Exception
    {
        public OperationNotAllowedException() : base("You are not allowed to perform this operation.") { }

        public OperationNotAllowedException(string message) : base(message) { }
    }
}
