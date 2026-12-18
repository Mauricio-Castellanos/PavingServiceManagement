using System.ComponentModel.DataAnnotations;
namespace PavingServiceManagement.Models;

public class LoginInput
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class RegisterInput : LoginInput
{
    [Required, DataType(DataType.Password), Compare("Password"), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}
