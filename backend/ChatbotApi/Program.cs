using ChatbotApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient("ollama");

builder.Services.AddSingleton<QdrantService>();
builder.Services.AddSingleton<OllamaService>();
builder.Services.AddSingleton<DocumentIngestionService>();
builder.Services.AddSingleton<RagService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors();
app.UseAuthorization();
app.MapControllers();

// Ensure Qdrant collection exists on startup
using (var scope = app.Services.CreateScope())
{
    var qdrant = scope.ServiceProvider.GetRequiredService<QdrantService>();
    try { await qdrant.EnsureCollectionAsync(); }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "Could not connect to Qdrant on startup. Make sure Qdrant is running.");
    }
}

app.Run();
