using System.ComponentModel.DataAnnotations;

namespace FastPixBff.Web.Models;

public sealed class ChargeFormModel
{
    [Required(ErrorMessage = "Nome e obrigatorio")]
    [StringLength(200, ErrorMessage = "Nome deve ter no maximo 200 caracteres")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "CPF/CNPJ e obrigatorio")]
    public string CpfCnpj { get; set; } = string.Empty;

    [Required(ErrorMessage = "Valor e obrigatorio")]
    [Range(0.01, 999999999.99, ErrorMessage = "Valor deve ser maior que zero")]
    public decimal Amount { get; set; }

    [EmailAddress(ErrorMessage = "Email invalido")]
    [StringLength(254, ErrorMessage = "Email deve ter no maximo 254 caracteres")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "Telefone invalido")]
    public string? MobilePhone { get; set; }

    [StringLength(500, ErrorMessage = "Descricao deve ter no maximo 500 caracteres")]
    public string? Description { get; set; }

    public string? ExternalReference { get; set; }

    public DateTime? DueDate { get; set; }
}

public static class ChargeFormModelExtensions
{
    public static string GetCleanCpfCnpj(this ChargeFormModel model)
    {
        return new string(model.CpfCnpj.Where(char.IsDigit).ToArray());
    }

    public static string? GetCleanMobilePhone(this ChargeFormModel model)
    {
        if (string.IsNullOrEmpty(model.MobilePhone))
            return null;

        return new string(model.MobilePhone.Where(char.IsDigit).ToArray());
    }
}
