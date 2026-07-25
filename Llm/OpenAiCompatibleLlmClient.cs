// Llm/OpenAiCompatibleLlmClient.cs
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using HindsightBalanceAgent.Configuration;

namespace HindsightBalanceAgent.Llm;

public sealed class OpenAiCompatibleLlmClient(
    HttpClient httpClient,
    AgentOptions options) : ILlmClient
{
    public async Task<string> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/chat/completions");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", options.LlmApiKey);

        request.Content = JsonContent.Create(new ChatCompletionRequest(
            Model: options.LlmModel,
            Messages:
            [
                new ChatMessage("system", systemPrompt),
                new ChatMessage("user", userPrompt)
            ],
            Stream: false));

        var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"LLM request failed: {(int)response.StatusCode} {response.ReasonPhrase}\n{body}");
        }

        var payload = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(
            cancellationToken: cancellationToken);

        var answer = payload?.Choices.FirstOrDefault()?.Message.Content;

        if (string.IsNullOrWhiteSpace(answer))
        {
            throw new InvalidOperationException("LLM returned an empty response.");
        }

        return answer;
    }

    private sealed record ChatCompletionRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessage> Messages,
        [property: JsonPropertyName("stream")] bool Stream
        );

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record ChatCompletionResponse(
        [property: JsonPropertyName("choices")] IReadOnlyList<ChatChoice> Choices);

    private sealed record ChatChoice(
        [property: JsonPropertyName("message")] ChatMessage Message);
}