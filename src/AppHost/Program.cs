var builder = DistributedApplication.CreateBuilder(args);

var functions = builder.AddAzureFunctionsProject<Projects.SemanticKernelFunction>("functions")
    .WithExternalHttpEndpoints();

var apiService = builder.AddProject<Projects.ApiWebApp>("apiservice")
    .WithReference(functions)
    .WaitFor(functions);

var blazor = builder.AddProject<Projects.BlazorWebApp>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();
