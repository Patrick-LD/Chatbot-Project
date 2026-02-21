using ChatbotApi.Models;

namespace ChatbotApi.Services;

public class DocumentIngestionService(OllamaService ollama, QdrantService qdrant, IConfiguration config, ILogger<DocumentIngestionService> logger)
{
    private readonly string _documentsPath = Path.GetFullPath(
        config["Documents:FolderPath"] ?? "../../documents",
        AppContext.BaseDirectory);

    private const int MaxChunkLength = 1500;

    public async Task<ReindexResult> ReindexAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Starting reindex. Documents path: {Path}", _documentsPath);

        await qdrant.DeleteCollectionAsync(ct);
        await qdrant.EnsureCollectionAsync(ct);

        if (!Directory.Exists(_documentsPath))
        {
            logger.LogWarning("Documents directory not found: {Path}", _documentsPath);
            return new ReindexResult();
        }

        var files = Directory.GetFiles(_documentsPath, "*.md", SearchOption.AllDirectories);
        var result = new ReindexResult();

        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            var fileName = Path.GetRelativePath(_documentsPath, file);
            logger.LogInformation("Processing: {File}", fileName);

            var content = await File.ReadAllTextAsync(file, ct);
            var chunks = ChunkMarkdown(content);

            for (int i = 0; i < chunks.Count; i++)
            {
                var embedding = await ollama.GetEmbeddingAsync(chunks[i], ct);
                var chunk = new DocumentChunk
                {
                    FileName = fileName,
                    Content = chunks[i],
                    ChunkIndex = i,
                    Embedding = embedding
                };
                await qdrant.UpsertAsync(chunk, ct);
                result.ChunksCreated++;
            }

            result.Files.Add(fileName);
            result.FilesProcessed++;
        }

        logger.LogInformation("Reindex complete. Files: {F}, Chunks: {C}", result.FilesProcessed, result.ChunksCreated);
        return result;
    }

    private static List<string> ChunkMarkdown(string content)
    {
        var chunks = new List<string>();
        // Split on markdown headers or blank lines between paragraphs
        var sections = content.Split(["\n# ", "\n## ", "\n### "], StringSplitOptions.RemoveEmptyEntries);

        foreach (var section in sections)
        {
            var trimmed = section.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;

            if (trimmed.Length <= MaxChunkLength)
            {
                chunks.Add(trimmed);
            }
            else
            {
                // Split long sections into paragraphs
                var paragraphs = trimmed.Split(["\n\n"], StringSplitOptions.RemoveEmptyEntries);
                var current = new System.Text.StringBuilder();

                foreach (var para in paragraphs)
                {
                    if (current.Length + para.Length > MaxChunkLength && current.Length > 0)
                    {
                        chunks.Add(current.ToString().Trim());
                        current.Clear();
                    }
                    current.AppendLine(para);
                }

                if (current.Length > 0)
                    chunks.Add(current.ToString().Trim());
            }
        }

        return chunks.Where(c => c.Length > 20).ToList();
    }
}
