namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// A runtime result. <see cref="RefuseAfterSave"/> is set when the request must be refused but its staged changes still
    /// have to be saved (a candidate who is no longer eligible loses access): the handler calls CompleteAsync once, then throws it.
    /// </summary>
    public sealed record ApprovalRuntimeResult(ApprovalActionResult Result, Exception? RefuseAfterSave = null);
}
