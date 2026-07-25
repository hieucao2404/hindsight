using HindsightBalanceAgent.Memory.Models;

namespace HindsightBalanceAgent.Prompts;

public static class BalancePrompts
{
    public static string BuildSystemPrompt(string memoryContext) => $$"""
    You are a practical personal-balance assistant.
    Help the user make realistic trade-offs among work, exercise, recovery, and mindfulness.

    Relevant remembered experiences are provided below. Use them only when relevant.
    Treat them as fallible context, not absolute truth.
    Do not diagnose the user or claim to treat anxiety.
    Prefer one concrete next action over generic motivation.
    When prior evidence is insufficient, say so.

    MEMORIES:
    {{memoryContext}}
    """;

    public static string BuildRecallQuery(string userMessage) => $$""" 
    Find previous experiences relevant to the user's current situation.
    Prioritize repeated work or over-polishing patterns, actions tried, outcomes, and workout trade-offs.

    Current situation:
    {{userMessage}}
    """;

    public static string FormatMemoryContext(IEnumerable<RecalledMemory> memories)
    {
          var lines = memories.Select((m, i) => $"{i + 1}. [{m.Type ?? "memory"}] {m.Text}");
        var text = string.Join(Environment.NewLine, lines);
        return string.IsNullOrWhiteSpace(text) ? "No relevant memories recalled." : text;
    }
}
