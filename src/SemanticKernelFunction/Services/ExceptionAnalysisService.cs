using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Shared.Models;
using System.Text.Json;

namespace SemanticKernelFunction.Services;

public interface IExceptionAnalysisService
{
    Task<ExceptionAnalysisResult> AnalyzeExceptionAsync(ExceptionReport exceptionReport);
}

public class ExceptionAnalysisService : IExceptionAnalysisService
{
    private readonly Kernel _kernel;
    private readonly ILogger<ExceptionAnalysisService> _logger;

    public ExceptionAnalysisService(Kernel kernel, ILogger<ExceptionAnalysisService> logger)
    {
        _kernel = kernel;
        _logger = logger;
    }

    public async Task<ExceptionAnalysisResult> AnalyzeExceptionAsync(ExceptionReport exceptionReport)
    {
        try
        {
            var chatService = _kernel.GetRequiredService<IChatCompletionService>();

            var systemPrompt = @"You are an expert support triage system for a software application. 
Your job is to analyze exceptions and classify them into support levels:

**Level 1 (Low Severity)**: User-related issues that don't affect system operations
- Password reset requests
- Login issues (user error)
- Profile update problems
- UI/UX confusion
- Account settings questions

**Level 2 (Medium Severity)**: Individual user issues that might indicate bugs
- Can't view personal data (orders, history)
- Individual feature not working correctly
- Timeout on specific user actions
- Data not loading for one user
- Permission issues

**Level 3 (Critical Severity)**: System-wide issues that affect multiple users or core infrastructure
- Payment gateway failures
- External service provider outages (Stripe, PayPal, etc.)
- Database connection failures
- API returning 500 errors system-wide
- Infrastructure failures
- Critical service dependencies down
- Security vulnerabilities
- Data corruption

Analyze the exception and respond ONLY with a valid JSON object in this exact format:
{
  ""supportLevel"": 1,
  ""classification"": ""Password Reset Request"",
  ""severity"": ""Low"",
  ""explanation"": ""User is attempting to reset their password. This is a routine user support request."",
  ""requiresAlert"": false
}

For Level 3 issues, set requiresAlert to true.";

            var userPrompt = $@"Analyze this exception:

**Exception Type**: {exceptionReport.ExceptionType}
**Message**: {exceptionReport.Message}
**Source**: {exceptionReport.Source}
**Stack Trace**: {exceptionReport.StackTrace}
**Timestamp**: {exceptionReport.Timestamp}
**User Context**: {exceptionReport.UserContext}

Additional Data:
{JsonSerializer.Serialize(exceptionReport.AdditionalData, new JsonSerializerOptions { WriteIndented = true })}

Classify this exception into Level 1, 2, or 3 and provide your analysis in JSON format.";

            var chatHistory = new ChatHistory();
            chatHistory.AddSystemMessage(systemPrompt);
            chatHistory.AddUserMessage(userPrompt);

            var response = await chatService.GetChatMessageContentAsync(chatHistory);
            var responseText = response.Content ?? "{}";

            _logger.LogInformation("AI Response: {Response}", responseText);

            // Extract JSON from the response (in case there's extra text)
            var jsonStart = responseText.IndexOf('{');
            var jsonEnd = responseText.LastIndexOf('}');

            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                responseText = responseText.Substring(jsonStart, jsonEnd - jsonStart + 1);
            }

            // Parse the AI response
            var aiResult = JsonSerializer.Deserialize<AiAnalysisResponse>(responseText, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            var result = new ExceptionAnalysisResult
            {
                SupportLevel = aiResult?.SupportLevel ?? 2,
                Classification = aiResult?.Classification ?? "Unknown",
                Severity = aiResult?.Severity ?? "Medium",
                Explanation = aiResult?.Explanation ?? "Unable to classify",
                RequiresAlert = aiResult?.RequiresAlert ?? false
            };

            _logger.LogInformation(
      "Exception classified: Level {Level}, Classification: {Classification}",
       result.SupportLevel,
       result.Classification
        );

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing exception with AI");

            // Fallback classification
            return new ExceptionAnalysisResult
            {
                SupportLevel = 2,
                Classification = "Analysis Failed",
                Severity = "Medium",
                Explanation = $"AI analysis failed: {ex.Message}",
                RequiresAlert = false
            };
        }
    }

    private class AiAnalysisResponse
    {
        public int SupportLevel { get; set; }
        public string Classification { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public string Explanation { get; set; } = string.Empty;
        public bool RequiresAlert { get; set; }
    }
}
