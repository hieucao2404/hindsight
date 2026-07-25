namespace HindsightBalanceAgent.Memory.Models;

public sealed record RecalledMemory(
    string Id,
    string Text,
    string? Type,
    IReadOnlyList<string> Tags
);
