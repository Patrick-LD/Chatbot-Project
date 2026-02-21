using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using ChatbotApi.Models;

namespace ChatbotApi.Services;

public class OllamaService(IHttpClientFactory httpClientFactory, IConfiguration config)
{
    private readonly string _baseUrl = config["Ollama:BaseUrl"] ?? "http://localhost:11434";
    private readonly string _chatModel = config["Ollama:ChatModel"] ?? "mistral:7b";
    private readonly string _embeddingModel = config["Ollama:EmbeddingModel"] ?? "nomic-embed-text";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct = default)
    {
        var client = httpClientFactory.CreateClient("ollama");
        var request = new OllamaEmbeddingRequest { Model = _embeddingModel, Input = text };

        var response = await client.PostAsJsonAsync($"{_baseUrl}/api/embed", request, JsonOptions, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OllamaEmbeddingResponse>(JsonOptions, ct);
        return result?.Embeddings?.FirstOrDefault()?.ToArray() ?? [];
    }

    public async IAsyncEnumerable<string> StreamChatAsync(
        List<OllamaMessage> messages,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var client = httpClientFactory.CreateClient("ollama");
        var request = new OllamaChatRequest
        {
            Model = _chatModel,
            Messages = messages,
            Stream = true
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/chat")
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };

        using var response = await client.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (string.IsNullOrWhiteSpace(line)) continue;

            var chunk = JsonSerializer.Deserialize<OllamaChatResponse>(line, JsonOptions);
            if (chunk?.Message?.Content is { Length: > 0 } content)
                yield return content;

            if (chunk?.Done == true) break;
        }
    }
}
