using Shared.Models;
using System.Net.Http.Json;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddOpenApi();
builder.Services.AddHttpClient();
builder.Services.AddHealthChecks();

// Add CORS for development
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
        .AllowAnyOrigin()
        .AllowAnyMethod()
        .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors();
}

app.UseHttpsRedirection();

// Health check endpoint
app.MapHealthChecks("/health")
.WithName("HealthCheck")
    .WithSummary("API health status")
    .WithDescription("Returns the health status of the API. Use this for load balancer health checks, Kubernetes probes, or monitoring systems.")
    .WithTags("Health");

// Simple endpoint - just send a message
app.MapPost("/api/report", async (string message, IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    // Validate input
    if (string.IsNullOrWhiteSpace(message))
    {
        logger.LogWarning("Empty message received");
        return Results.BadRequest(new { error = "Message cannot be empty" });
    }

    if (message.Length > 5000)
    {
        logger.LogWarning("Message too long: {Length} characters", message.Length);
        return Results.BadRequest(new { error = "Message exceeds maximum length of 5000 characters" });
    }

    try
    {
        // Create exception report automatically
        var exceptionReport = new ExceptionReport
        {
            Message = message,
            ExceptionType = "Exception",
            StackTrace = "Generated from API",
            Source = "MinimalAPI",
            Timestamp = DateTime.UtcNow,
            UserContext = "API User",
            AdditionalData = new Dictionary<string, string>
            {
                { "Endpoint", "/api/report" }
            }
        };

        var functionUrl = configuration["AzureFunction:ExceptionAnalysisUrl"] ?? "http://localhost:7071/api/AnalyzeException";

        logger.LogInformation("Analyzing message: {Message}", message);

        var httpClient = httpClientFactory.CreateClient();

        // Set timeout
        httpClient.Timeout = TimeSpan.FromSeconds(30);

        var response = await httpClient.PostAsJsonAsync(functionUrl, exceptionReport, cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ExceptionAnalysisResult>(cancellationToken: cancellationToken);

            if (result is null)
            {
                logger.LogError("Received null result from Azure Function");
                return Results.Problem("Failed to parse analysis result");
            }

            logger.LogInformation("Classified as Level {Level}: {Classification}",
         result.SupportLevel, result.Classification);

            return Results.Ok(result);
        }

        logger.LogError("Failed to analyze. Status: {StatusCode}", response.StatusCode);
        return Results.Problem("Failed to analyze exception", statusCode: (int)response.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        logger.LogError(ex, "Network error while contacting Azure Function");
        return Results.Problem("Unable to connect to analysis service. Please ensure Azure Function is running.");
    }
    catch (TaskCanceledException ex)
    {
        logger.LogWarning(ex, "Request timeout");
        return Results.Problem("Request timed out", statusCode: 408);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Unexpected error processing report");
        return Results.Problem("Internal server error");
    }
})
.WithName("ReportException")
.WithDescription("Analyze an exception message using AI. Simply provide a message string and receive intelligent classification.\n\n" +
                "**Support Levels:**\n" +
                "- **Level 1 (Low)**: User-related issues (password resets, login problems)\n" +
                "- **Level 2 (Medium)**: Individual user data issues, feature bugs\n" +
                "- **Level 3 (Critical)**: System-wide failures, payment issues, infrastructure problems\n\n" +
                "**Example messages:**\n" +
                "- \"User forgot password\" → Level 1\n" +
                "- \"Customer can't see orders\" → Level 2\n" +
                "- \"Payment gateway Stripe is down\" → Level 3")
.WithSummary("AI-powered exception analysis")
.WithTags("Exception Analysis")
.Produces<ExceptionAnalysisResult>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status400BadRequest)
.ProducesProblem(StatusCodes.Status408RequestTimeout)
.ProducesProblem(StatusCodes.Status500InternalServerError)
.ProducesProblem(StatusCodes.Status502BadGateway);

app.Run();
