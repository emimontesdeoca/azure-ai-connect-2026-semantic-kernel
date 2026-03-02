using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Shared.Models;

namespace SemanticKernelFunction.Services;

public interface IAlertService
{
    Task SendLevel3AlertAsync(ExceptionReport exceptionReport, ExceptionAnalysisResult analysisResult);
}

public class AlertService : IAlertService
{
    private readonly ILogger<AlertService> _logger;
    private readonly IConfiguration _configuration;

    public AlertService(ILogger<AlertService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task SendLevel3AlertAsync(ExceptionReport exceptionReport, ExceptionAnalysisResult analysisResult)
    {
        try
        {
            // In a real-world scenario, you would:
            // 1. Send email to support team
            // 2. Create a ticket in your ticketing system (Jira, ServiceNow, etc.)
            // 3. Send SMS/push notifications
            // 4. Post to Slack/Teams channel
            // 5. Trigger PagerDuty/on-call system

            var alertMessage = $@"
            ?? LEVEL 3 SUPPORT ALERT ??

            Classification: {analysisResult.Classification}
            Severity: {analysisResult.Severity}
            Time: {exceptionReport.Timestamp:yyyy-MM-dd HH:mm:ss} UTC

            Exception Details:
            - Type: {exceptionReport.ExceptionType}
            - Message: {exceptionReport.Message}
            - Source: {exceptionReport.Source}

            AI Analysis:
            {analysisResult.Explanation}

            Action Required: Immediate investigation needed!
            ";

            _logger.LogCritical(alertMessage);

            // Simulate sending alerts
            _logger.LogInformation("?? Sending email to support team...");
            _logger.LogInformation("?? Sending SMS to on-call engineer...");
            _logger.LogInformation("?? Posting to Teams channel...");
            _logger.LogInformation("?? Creating urgent ticket in ticketing system...");

            // TODO: Implement actual alert mechanisms
            // Example: Send email via SendGrid, post to Teams via webhook, etc.
            await Task.Delay(100); // Simulate async operations

            _logger.LogInformation("? Level 3 alerts sent successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Level 3 alert");
        }
    }
}
