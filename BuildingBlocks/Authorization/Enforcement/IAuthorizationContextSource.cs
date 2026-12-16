namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>The Auth service's internal authorization API (GET version, POST context). Every failure throws.</summary>
public interface IAuthorizationContextSource
{
    /// <summary>The tenant's current policy version. Throws on any failure; never guesses.</summary>
    Task<long> GetTenantVersionAsync(string tenantId, CancellationToken cancellationToken);

    /// <summary>
    /// The context of the user the access token belongs to. The token itself is the subject, so this API can only
    /// ask about callers that actually presented a valid token. Throws <see cref="SubjectRejectedException"/> when
    /// the Auth service refuses the token, and any other exception when it cannot answer.
    /// </summary>
    Task<AuthorizationContextSnapshot> GetContextAsync(string subjectToken, CancellationToken cancellationToken);
}
