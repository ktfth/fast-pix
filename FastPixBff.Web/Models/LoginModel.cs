using System.ComponentModel.DataAnnotations;

namespace FastPixBff.Web.Models;

public sealed class LoginModel
{
    [Required(ErrorMessage = "Client ID e obrigatorio")]
    public string ClientId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Client Secret e obrigatorio")]
    public string ClientSecret { get; set; } = string.Empty;
}

public sealed record TokenResponse(
    string AccessToken,
    string TokenType,
    int ExpiresIn);
