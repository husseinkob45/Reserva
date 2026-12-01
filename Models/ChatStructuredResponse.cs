namespace DevicesApp.Models;

// Only the server constructs these blocks. Model output is never accepted as table data.
public sealed class ChatStructuredResponse
{
    public string Type { get; init; } = "text";
    public string Response { get; init; } = string.Empty;
    public IReadOnlyList<ChatResponseBlock> Blocks { get; init; } = [];
    public ChatAction? Action { get; init; }
    public ChatAction? PendingAction { get; init; }
    public DateTimeOffset LoadedAt { get; init; } = DateTimeOffset.UtcNow;
}

public sealed class ChatResponseBlock
{
    public string Type { get; init; } = "text";
    public string Title { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public IReadOnlyList<string> Headings { get; init; } = [];
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; init; } = [];
    public IReadOnlyList<ChatSummaryItem> Items { get; init; } = [];
    public string EmptyMessage { get; init; } = "No matching records.";
}

public sealed record ChatSummaryItem(string Label, int Value);
public sealed record DeviceAvailability(int Id, string Name, int TotalNumbers, int ReservedNumbers, int AvailableNumbers, string Status);
