namespace FastPixBff.Auth;

public sealed class ApiKeySettings
{
    public const string SectionName = "ApiKey";

    public string HeaderName { get; init; } = "x-consumer-key";
    public string InternalKey { get; init; } = string.Empty;
    public string? InternalKeys { get; init; }

    public IEnumerable<string> GetKeys()
    {
        var keys = new List<string>();

        if (!string.IsNullOrWhiteSpace(InternalKey))
        {
            keys.Add(InternalKey.Trim());
        }

        if (!string.IsNullOrWhiteSpace(InternalKeys))
        {
            keys.AddRange(InternalKeys
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        return keys.Distinct(StringComparer.Ordinal);
    }

    public bool IsValidKey(string providedKey)
    {
        if (string.IsNullOrWhiteSpace(providedKey))
        {
            return false;
        }

        var keys = GetKeys();
        return keys.Any(k => string.Equals(k, providedKey.Trim(), StringComparison.Ordinal));
    }
}
