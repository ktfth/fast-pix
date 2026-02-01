namespace FastPixBff.Entities;

/// <summary>
/// Cliente de API autorizado a acessar o sistema.
/// Armazena credenciais de forma segura.
/// </summary>
public class ApiClient
{
    public Guid Id { get; set; }

    /// <summary>
    /// Identificador único do cliente (usado no token).
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Nome do cliente para identificação.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Hash do secret (nunca armazenar em texto plano).
    /// </summary>
    public string SecretHash { get; set; } = string.Empty;

    /// <summary>
    /// Escopos permitidos (comma-separated).
    /// Ex: "charges:read,charges:write"
    /// </summary>
    public string Scopes { get; set; } = string.Empty;

    /// <summary>
    /// Se o cliente está ativo.
    /// </summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? LastAccessAt { get; set; }
}
