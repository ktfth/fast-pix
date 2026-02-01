namespace FastPixBff.Auth;

public sealed class AuthSeedOptions
{
    public const string SectionName = "Auth";

    public List<AuthSeedClient> Clients { get; init; } = new();
}

public sealed class AuthSeedClient
{
    public string ClientId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ClientSecret { get; init; } = string.Empty;
    public string ClientSecretHash { get; init; } = string.Empty;
    public string Scopes { get; init; } = string.Empty;
    public bool IsActive { get; init; } = true;
}
