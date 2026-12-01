using System.ComponentModel.DataAnnotations;

namespace DevicesApp.Models;

public sealed class ChangePasswordRequest
{
    [Required]
    [StringLength(256)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(256, MinimumLength = 10)]
    public string NewPassword { get; set; } = string.Empty;
}
