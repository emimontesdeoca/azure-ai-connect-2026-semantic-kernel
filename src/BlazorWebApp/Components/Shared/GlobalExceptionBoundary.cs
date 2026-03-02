using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Shared.Models;
using BlazorWebApp.Services;

namespace BlazorWebApp.Components.Shared;

public class GlobalExceptionBoundary : ErrorBoundary
{
    [Inject]
    private IExceptionReportingService ExceptionReportingService { get; set; } = default!;

    [Inject]
    private ILogger<GlobalExceptionBoundary> Logger { get; set; } = default!;

    protected override async Task OnErrorAsync(Exception exception)
    {
        Logger.LogError(exception, "An unhandled exception occurred");

        // Create exception report
        var report = new ExceptionReport
        {
            Message = exception.Message,
            StackTrace = exception.StackTrace ?? string.Empty,
            ExceptionType = exception.GetType().Name,
            Source = exception.Source ?? "Unknown",
            Timestamp = DateTime.UtcNow,
            UserContext = "Blazor App User",
            AdditionalData = new Dictionary<string, string>
            {
                { "InnerException", exception.InnerException?.Message ?? "None" },
                { "HelpLink", exception.HelpLink ?? "None" }
            }
        };

        // Send to Azure Function for analysis
        var result = await ExceptionReportingService.ReportExceptionAsync(report);

        if (result != null)
        {
            Logger.LogInformation(
                "Exception classified as Level {Level}: {Classification}",
                result.SupportLevel,
                result.Classification
            );

            if (result.RequiresAlert)
            {
                Logger.LogWarning("ALERT: Level 3 support issue detected!");
            }
        }

        await base.OnErrorAsync(exception);
    }
}
