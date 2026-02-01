namespace FastPixBff.Auth;

/// <summary>
/// Configurações JWT carregadas do appsettings.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; init; } = string.Empty;
    public string Issuer { get; init; } = "FastPixBff";
    public string Audience { get; init; } = "FastPixBff.Clients";
    public int ExpirationMinutes { get; init; } = 60;
}
