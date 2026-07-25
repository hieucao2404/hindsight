namespace HindsightBalanceAgent.Configuration;

public sealed record AgentOptions
{
    public string HindsightBaseUrl { get; init; } = "http://localhost:8888";
    public string HindsightBankId { get; init; } = "balance-agent-demo-hieu";
    public string LlmBaseUrl { get; init; } = string.Empty;
    public string LlmApiKey { get; init; } = string.Empty;
    public string LlmModel { get; init; } = string.Empty;
    public bool ShowRecalledMemories { get; init; } = true;
}
