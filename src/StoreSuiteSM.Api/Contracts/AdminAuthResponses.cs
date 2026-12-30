namespace StoreSuiteSM.Api.Contracts;

/// <summary>Credentials and session preference for an administrator sign-in.</summary>
public sealed record AdminLoginRequest
{
    /// <summary>The Identity username.</summary>
    public required string Username { get; init; }

    /// <summary>The account password.</summary>
    public required string Password { get; init; }

    /// <summary>Whether the session cookie should persist across browser restarts.</summary>
    public bool RememberMe { get; init; } = true;
}

/// <summary>Anti-forgery value required for cookie-authenticated state-changing requests.</summary>
public sealed record AntiForgeryTokenResponse(string RequestToken);

/// <summary>The signed-in administrator and the modules enabled for their role.</summary>
public sealed record AdminSessionResponse(
    string Username,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Modules,
    string? StoreName = null,
    string? LogoUrl = null,
    bool GstEnabled = false,
    string? Gstin = null);
