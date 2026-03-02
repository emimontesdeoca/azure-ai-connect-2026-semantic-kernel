using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Shared.Models;
using SemanticKernelFunction.Services;
using System.Text.Json;

namespace SemanticKernelFunction;

public class AnalyzeExceptionFunction
{
    private readonly ILogger<AnalyzeExceptionFunction> _logger;
    private readonly IExceptionAnalysisService _analysisService;
    private readonly IAlertService _alertService;

    public AnalyzeExceptionFunction(ILogger<AnalyzeExceptionFunction> logger, IExceptionAnalysisService analysisService, IAlertService alertService)
    {
        _logger = logger;
        _analysisService = analysisService;
        _alertService = alertService;
    }

    [Function("AnalyzeException")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req)
    {
        try
        {
            _logger.LogInformation("Received exception analysis request");

            // Read the exception report from the request body
            var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var exceptionReport = JsonSerializer.Deserialize<ExceptionReport>(requestBody, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (exceptionReport == null)
            {
                return new BadRequestObjectResult("Invalid exception report");
            }

            _logger.LogInformation("Analyzing exception: Type={Type}, Message={Message}", exceptionReport.ExceptionType, exceptionReport.Message);

            // Analyze the exception using Semantic Kernel
            var analysisResult = await _analysisService.AnalyzeExceptionAsync(exceptionReport);

            _logger.LogInformation("Analysis complete: Level {Level}, Classification: {Classification}", analysisResult.SupportLevel, analysisResult.Classification
            );

            // If it's a Level 3 issue, trigger alerts
            if (analysisResult.SupportLevel == 3 && analysisResult.RequiresAlert)
            {
                _logger.LogWarning("?? Level 3 support issue detected! Triggering alerts...");
                await _alertService.SendLevel3AlertAsync(exceptionReport, analysisResult);
            }

            return new OkObjectResult(analysisResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing exception analysis request");
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }
}
