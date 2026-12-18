using System.ComponentModel.DataAnnotations;

namespace EmailMarketing.Web.Models;

public sealed class LoginFormModel
{
    [Required(ErrorMessage = "Введите логин.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите пароль.")]
    public string Password { get; set; } = string.Empty;
}
