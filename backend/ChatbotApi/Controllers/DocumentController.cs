using ChatbotApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatbotApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentController(DocumentIngestionService ingestionService, QdrantService qdrantService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetDocumentsAsync(CancellationToken ct)
    {
        var files = await qdrantService.GetIndexedFilesAsync(ct);
        return Ok(new { files });
    }

    [HttpPost("reindex")]
    public async Task<IActionResult> ReindexAsync(CancellationToken ct)
    {
        var result = await ingestionService.ReindexAsync(ct);
        return Ok(result);
    }
}
