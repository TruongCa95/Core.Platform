namespace BuildingBlocks.Persistence;

/// <summary>
/// A check the unit of work runs right before it saves the request's changes. Throwing stops the save, so nothing
/// of the operation is written. Scoped (per request).
/// </summary>
public interface ICommitCheck
{
    Task EnsureCanCommitAsync(CancellationToken cancellationToken = default);
}
