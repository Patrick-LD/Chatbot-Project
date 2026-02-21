namespace ChatbotApi.Models;

public class DocumentChunk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int ChunkIndex { get; set; }
    public float[]? Embedding { get; set; }
}

public class IndexedDocument
{
    public string FileName { get; set; } = string.Empty;
    public int ChunkCount { get; set; }
    public DateTime IndexedAt { get; set; }
}

public class ReindexResult
{
    public int FilesProcessed { get; set; }
    public int ChunksCreated { get; set; }
    public List<string> Files { get; set; } = [];
}

public class SearchResult
{
    public string FileName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public double Score { get; set; }
}
