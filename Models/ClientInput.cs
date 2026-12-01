namespace DevicesApp.Models;

public sealed class ClientInput
{
    public string? Name { get; set; }
    public ClientType? Type { get; set; }
    public DateTime? BirthDate { get; set; }
}
