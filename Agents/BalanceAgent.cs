using HindsightBalanceAgent.Configuration;
using HindsightBalanceAgent.Llm;
using HindsightBalanceAgent.Memory;
using HindsightBalanceAgent.Memory.Models;
using HindsightBalanceAgent.Prompts;

namespace HindsightBalanceAgent.Agents;

public sealed record AgentTurnResult(
    string Answer,
    IReadOnlyList<RecalledMemory> Memories,
    string RetainedContent
);

public sealed class BalanceAgent(
    IHindsightClient hindsight,
    ILlmClient llm,
    AgentOptions options
){
    public async Task<AgentTurnResult> RunTurnAsync(
        string userMessage,
        CancellationToken cancellationToken = default
    )
    {
        var recallQuery = BalancePrompts.BuildRecallQuery(userMessage);
        var memories = await hindsight.RecallAsync(options.HindsightBankId, recallQuery, cancellationToken);

        var memoryContext = BalancePrompts.FormatMemoryContext(memories.Take(5));
        var systemPrompt = BalancePrompts.BuildSystemPrompt(memoryContext);

        var answer = await llm.GenerateAsync(systemPrompt, userMessage, cancellationToken);

        
        var retainedContent = $"""
        User ({DateTimeOffset.UtcNow:O}): {userMessage}
        Assistant ({DateTimeOffset.UtcNow:O}): {answer}
        """;

        await hindsight.RetainAsync(options.HindsightBankId, retainedContent, cancellationToken);

        return new AgentTurnResult(answer, memories, retainedContent);
    }
}
