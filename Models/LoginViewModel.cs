using System.ComponentModel.DataAnnotations;

namespace DevicesApp.Models;

public sealed class LoginViewModel
{
    [Required]
    [StringLength(128, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MinLength(10, ErrorMessage = "Password must be at least 10 characters long.")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
