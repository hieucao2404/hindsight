using HindsightBalanceAgent.Memory.Models;

namespace HindsightBalanceAgent.Memory;

public interface IHindsightClient
{
    Task RetainAsync(string bankId, string content, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RecalledMemory>> RecallAsync(
        string bankId,
        string query,
        CancellationToken cancellationToken = default
    );
}
