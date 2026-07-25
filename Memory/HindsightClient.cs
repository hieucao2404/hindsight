using System.Net.Http.Json;
using System.Text.Json.Serialization;
using HindsightBalanceAgent.Memory.Models;

namespace HindsightBalanceAgent.Memory;

public sealed class HindsightClient(HttpClient httpClient) : IHindsightClient
{
    public async Task RetainAsync(
        string bankId,
        string content,
        CancellationToken cancellationToken = default
    )
    {
        var request = new RetainRequest(
            [
                new RetainItem(
                    Content: content,
                    Context: "personal balance agent demo",
                    Timestamp: DateTimeOffset.UtcNow.ToString("O"),
                    DocumentId:$"turn-{Guid.NewGuid():N}"
                )
            ]
        );

        var response = await httpClient.PostAsJsonAsync(
            $"/v1/default/banks/{Uri.EscapeDataString(bankId)}/memories",
            request,
            cancellationToken
        );

        if(!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Hindsight retain failed: {(int)response.StatusCode}{response.ReasonPhrase}\n{body}"
            );
        }
    }

    public async Task<IReadOnlyList<RecalledMemory>> RecallAsync(
        string bankId, 
        string query,
        CancellationToken cancellationToken = default
    ){
        var request = new RecallRequest(
            Query: query,
            Types: ["experience", "world", "observation"],
            Budget: "mid",
            MaxTokens: 2048
        );

        var response = await httpClient.PostAsJsonAsync(
              $"/v1/default/banks/{Uri.EscapeDataString(bankId)}/memories/recall",
            request,
            cancellationToken);
        
        if(!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
              $"Hindsight recall failed: {(int)response.StatusCode} {response.ReasonPhrase}\n{body}");
        }

        var payload = await response.Content.ReadFromJsonAsync<RecallResponse>(cancellationToken:cancellationToken);

          return payload?.Results
            .Select(r => new RecalledMemory(
                r.Id ?? "unknown",
                r.Text ?? "",
                r.Type,
                r.Tags ?? []))
            .Where(m => !string.IsNullOrWhiteSpace(m.Text))
            .ToList()
            ?? [];
    }

   private sealed record RetainRequest(
        [property: JsonPropertyName("items")] IReadOnlyList<RetainItem> Items);

    private sealed record RetainItem(
        [property: JsonPropertyName("content")] string Content,
        [property: JsonPropertyName("context")] string Context,
        [property: JsonPropertyName("timestamp")] string Timestamp,
        [property: JsonPropertyName("document_id")] string DocumentId);

    private sealed record RecallRequest(
        [property: JsonPropertyName("query")] string Query,
        [property: JsonPropertyName("types")] IReadOnlyList<string> Types,
        [property: JsonPropertyName("budget")] string Budget,
        [property: JsonPropertyName("max_tokens")] int MaxTokens);

    private sealed record RecallResponse(
        [property: JsonPropertyName("results")] IReadOnlyList<RecallResult> Results);

    private sealed record RecallResult(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("type")] string? Type,
        [property: JsonPropertyName("tags")] IReadOnlyList<string>? Tags);
}