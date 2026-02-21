using ChatbotApi.Models;
using ChatbotApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatbotApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController(RagService ragService, ILogger<ChatController> logger) : ControllerBase
{
    [HttpPost]
    public async Task PostAsync([FromBody] ChatRequest request, CancellationToken ct)
    {
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";

        try
        {
            await foreach (var chunk in ragService.AskAsync(request.Message, request.History, ct))
            {
                var data = $"data: {System.Text.Json.JsonSerializer.Serialize(chunk)}\n\n";
                await Response.WriteAsync(data, ct);
                await Response.Body.FlushAsync(ct);
            }

            await Response.WriteAsync("data: [DONE]\n\n", ct);
            await Response.Body.FlushAsync(ct);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Chat request cancelled by client");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during chat streaming");
            await Response.WriteAsync($"data: {{\"error\":\"{ex.Message}\"}}\n\n", ct);
        }
    }
}
