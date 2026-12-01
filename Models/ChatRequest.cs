using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DevicesApp.Models;

public sealed class ChatRequest
{
    [Required]
    [StringLength(4000)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(8)]
    public List<ChatHistoryEntry> History { get; set; } = [];

    public ChatAction? PendingAction { get; set; }
}

public sealed class ChatHistoryEntry
{
    [Required]
    [RegularExpression("^(user|assistant)$")]
    public string Role { get; set; } = string.Empty;

    [Required]
    [StringLength(4000)]
    public string Text { get; set; } = string.Empty;
}

public sealed class ChatAction
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "none";

    public int? Id { get; set; }
    public string? Name { get; set; }
    public string? ClientType { get; set; }
    public string? BirthDate { get; set; }
    public string? Number { get; set; }
    public int? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public int? ClientId { get; set; }
    public string? ClientName { get; set; }
    public int? PhoneNumberId { get; set; }
    public string? PhoneNumber { get; set; }
    public string? BeginDate { get; set; }
    public string? EndDate { get; set; }
    public string? RecordLabel { get; set; }
}
