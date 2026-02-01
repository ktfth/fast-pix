using System.Security.Cryptography;
using System.Text;

namespace FastPixBff.Entities;

/// <summary>
/// Representa um assinante/cliente no sistema.
/// LGPD: Armazena apenas dados essenciais para a operação.
/// </summary>
public class Subscriber
{
    public Guid Id { get; set; }

    /// <summary>
    /// Nome do cliente (dado pessoal - LGPD).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// CPF/CNPJ - armazenado com hash para buscas.
    /// O valor original é necessário para enviar ao Asaas.
    /// </summary>
    public string CpfCnpj { get; set; } = string.Empty;

    /// <summary>
    /// Hash do CPF/CNPJ para buscas rápidas e seguras.
    /// </summary>
    public string CpfCnpjHash { get; set; } = string.Empty;

    /// <summary>
    /// Email (opcional, dado pessoal - LGPD).
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Telefone (opcional, dado pessoal - LGPD).
    /// </summary>
    public string? MobilePhone { get; set; }

    /// <summary>
    /// ID do cliente no Asaas (dado de integração).
    /// </summary>
    public string? AsaasCustomerId { get; set; }

    /// <summary>
    /// Data de criação do registro.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Data da última atualização.
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Data de consentimento LGPD (quando o cliente aceitou os termos).
    /// </summary>
    public DateTime? ConsentedAt { get; set; }

    /// <summary>
    /// IP de origem do consentimento (para auditoria).
    /// </summary>
    public string? ConsentIpAddress { get; set; }

    /// <summary>
    /// Cobranças associadas.
    /// </summary>
    public ICollection<Charge> Charges { get; set; } = new List<Charge>();

    /// <summary>
    /// Gera hash SHA256 do CPF/CNPJ para buscas seguras.
    /// </summary>
    public static string HashCpfCnpj(string cpfCnpj)
    {
        var normalized = new string(cpfCnpj.Where(char.IsDigit).ToArray());
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>
    /// Retorna CPF/CNPJ mascarado para exibição (LGPD).
    /// CPF: ***.***.***-XX | CNPJ: **.***.***-****-XX
    /// </summary>
    public string GetMaskedCpfCnpj()
    {
        var digits = new string(CpfCnpj.Where(char.IsDigit).ToArray());

        if (digits.Length == 11) // CPF
            return $"***.***.*{digits[8..9]}-{digits[9..11]}";

        if (digits.Length == 14) // CNPJ
            return $"**.***.***/****-{digits[12..14]}";

        return "***";
    }

    /// <summary>
    /// Retorna email mascarado para exibição (LGPD).
    /// </summary>
    public string? GetMaskedEmail()
    {
        if (string.IsNullOrEmpty(Email)) return null;

        var parts = Email.Split('@');
        if (parts.Length != 2) return "***@***";

        var localPart = parts[0];
        var domain = parts[1];

        var maskedLocal = localPart.Length <= 2
            ? "***"
            : $"{localPart[0]}***{localPart[^1]}";

        return $"{maskedLocal}@{domain}";
    }
}
