using System.Runtime.CompilerServices;
using ChatbotApi.Models;

namespace ChatbotApi.Services;

public class RagService(OllamaService ollama, QdrantService qdrant, ILogger<RagService> logger)
{
    private const int TopK = 5;

    public async IAsyncEnumerable<string> AskAsync(
        string userQuery,
        List<ChatMessage> history,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // 1. Embed the query
        var queryEmbedding = await ollama.GetEmbeddingAsync(userQuery, ct);

        // 2. Search Qdrant for relevant chunks
        var searchResults = await qdrant.SearchAsync(queryEmbedding, TopK, ct);
        logger.LogInformation("Found {Count} relevant chunks for query", searchResults.Count);

        // 3. Build context from search results
        var context = searchResults.Count > 0
            ? string.Join("\n\n---\n\n", searchResults.Select(r =>
                $"[Fra: {r.FileName}]\n{r.Content}"))
            : "Ingen relevante dokumenter fundet.";

        // 4. Build message list for Ollama
        var messages = new List<OllamaMessage>
        {
            new()
            {
                Role = "system",
                Content = $"""
                    Du er en hjælpsom assistent der besvarer spørgsmål baseret på de følgende dokumenter.
                    Brug KUN informationen fra disse dokumenter til at besvare spørgsmålet.
                    Hvis svaret ikke kan findes i dokumenterne, sig det tydeligt.
                    Svar altid på det samme sprog som brugeren stiller spørgsmålet på.

                    Dokumenter:
                    {context}
                    """
            }
        };

        // Add conversation history
        foreach (var msg in history)
            messages.Add(new OllamaMessage { Role = msg.Role, Content = msg.Content });

        // Add the current user message
        messages.Add(new OllamaMessage { Role = "user", Content = userQuery });

        // 5. Stream the response
        await foreach (var chunk in ollama.StreamChatAsync(messages, ct))
            yield return chunk;
    }
}
