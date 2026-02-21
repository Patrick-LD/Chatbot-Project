using ChatbotApi.Models;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace ChatbotApi.Services;

public class QdrantService
{
    private readonly QdrantClient _client;
    private readonly string _collection;
    private const ulong VectorSize = 768; // nomic-embed-text dimension

    public QdrantService(IConfiguration config)
    {
        var host = config["Qdrant:Host"] ?? "localhost";
        var port = int.Parse(config["Qdrant:Port"] ?? "6334");
        _collection = config["Qdrant:CollectionName"] ?? "documents";
        _client = new QdrantClient(host, port);
    }

    public async Task EnsureCollectionAsync(CancellationToken ct = default)
    {
        var collections = await _client.ListCollectionsAsync(ct);
        if (collections.Any(c => c == _collection)) return;

        await _client.CreateCollectionAsync(_collection,
            new VectorParams { Size = VectorSize, Distance = Distance.Cosine },
            cancellationToken: ct);
    }

    public async Task DeleteCollectionAsync(CancellationToken ct = default)
    {
        var collections = await _client.ListCollectionsAsync(ct);
        if (collections.Any(c => c == _collection))
            await _client.DeleteCollectionAsync(_collection, cancellationToken: ct);
    }

    public async Task UpsertAsync(DocumentChunk chunk, CancellationToken ct = default)
    {
        if (chunk.Embedding is null) return;

        var point = new PointStruct
        {
            Id = new PointId { Uuid = chunk.Id.ToString() },
            Vectors = chunk.Embedding,
            Payload =
            {
                ["file_name"] = chunk.FileName,
                ["content"] = chunk.Content,
                ["chunk_index"] = chunk.ChunkIndex
            }
        };

        await _client.UpsertAsync(_collection, [point], cancellationToken: ct);
    }

    public async Task<List<SearchResult>> SearchAsync(float[] queryVector, int topK = 5, CancellationToken ct = default)
    {
        var results = await _client.SearchAsync(_collection, queryVector, limit: (ulong)topK, cancellationToken: ct);

        return results.Select(r => new SearchResult
        {
            FileName = r.Payload.TryGetValue("file_name", out var fn) ? fn.StringValue : "",
            Content = r.Payload.TryGetValue("content", out var c) ? c.StringValue : "",
            Score = r.Score
        }).ToList();
    }

    public async Task<List<string>> GetIndexedFilesAsync(CancellationToken ct = default)
    {
        var collections = await _client.ListCollectionsAsync(ct);
        if (!collections.Any(c => c == _collection)) return [];

        var results = await _client.ScrollAsync(_collection, limit: 1000, cancellationToken: ct);
        return results.Result
            .Select(p => p.Payload.TryGetValue("file_name", out var fn) ? fn.StringValue : "")
            .Where(f => !string.IsNullOrEmpty(f))
            .Distinct()
            .OrderBy(f => f)
            .ToList();
    }
}
