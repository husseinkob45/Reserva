namespace DevicesApp.Models;

public sealed class AdminUser
{
    public required string Username { get; init; }
    public required string PasswordHash { get; init; }
}
