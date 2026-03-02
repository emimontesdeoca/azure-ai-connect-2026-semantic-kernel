using System.Net.Http.Json;
using Shared.Models;

namespace BlazorWebApp.Services;

public interface IExceptionReportingService
{
    Task<ExceptionAnalysisResult?> ReportExceptionAsync(ExceptionReport exceptionReport);
}

public class ExceptionReportingService : IExceptionReportingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ExceptionReportingService> _logger;
    private readonly IConfiguration _configuration;

    public ExceptionReportingService(
        HttpClient httpClient, 
        ILogger<ExceptionReportingService> logger,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
  _logger = logger;
     _configuration = configuration;
    }

    public async Task<ExceptionAnalysisResult?> ReportExceptionAsync(ExceptionReport exceptionReport)
    {
        try
        {
            var functionUrl = _configuration["AzureFunction:ExceptionAnalysisUrl"] 
         ?? "http://localhost:7071/api/AnalyzeException";

 _logger.LogInformation("Sending exception report to Azure Function: {Url}", functionUrl);

            var response = await _httpClient.PostAsJsonAsync(functionUrl, exceptionReport);
  
            if (response.IsSuccessStatusCode)
       {
    var result = await response.Content.ReadFromJsonAsync<ExceptionAnalysisResult>();
         _logger.LogInformation("Exception analyzed. Support Level: {Level}", result?.SupportLevel);
  return result;
            }
   else
     {
            _logger.LogError("Failed to analyze exception. Status code: {StatusCode}", response.StatusCode);
      return null;
     }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while reporting exception to Azure Function");
         return null;
        }
    }
}
