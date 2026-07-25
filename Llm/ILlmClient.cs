namespace HindsightBalanceAgent.Llm;

public interface ILlmClient
{
    Task<string> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default
    );
}
