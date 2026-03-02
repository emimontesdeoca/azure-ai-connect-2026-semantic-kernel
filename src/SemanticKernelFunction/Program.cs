using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.SemanticKernel;
using SemanticKernelFunction.Services;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        //services.AddApplicationInsightsTelemetryWorkerService();
        //services.ConfigureFunctionsApplicationInsights();

        // Configure Semantic Kernel with Azure OpenAI using environment variables
        var endpoint = Environment.GetEnvironmentVariable("OPENAI_ENDPOINT", EnvironmentVariableTarget.User) ?? throw new InvalidOperationException("OPENAI_ENDPOINT environment variable is not configured");
        var apiKey = Environment.GetEnvironmentVariable("OPENAI_APIKEY", EnvironmentVariableTarget.User) ?? throw new InvalidOperationException("OPENAI_APIKEY environment variable is not configured");
        var deploymentName = "gpt-5-mini";

        services
            .AddKernel()
            .AddAzureOpenAIChatCompletion(deploymentName: deploymentName, endpoint: endpoint, apiKey: apiKey);

        // Register custom services
        services.AddScoped<IExceptionAnalysisService, ExceptionAnalysisService>();
        services.AddScoped<IAlertService, AlertService>();
    })
    .AddServiceDefaults()
    .Build();

host.Run();
