using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.ComponentModel;
using System.Net.Http.Headers;

var endpoint = Environment.GetEnvironmentVariable("OPENAI_ENDPOINT", EnvironmentVariableTarget.User);
var apiKey = Environment.GetEnvironmentVariable("OPENAI_APIKEY", EnvironmentVariableTarget.User);
var deploymentName = "gpt-5-mini";

var chatService = new AzureOpenAIChatCompletionService(deploymentName, endpoint!, apiKey!);

var builder = Kernel.CreateBuilder();

builder.Plugins.AddFromType<AgePlugin>();

var kernel = builder.Build();

var promptSettings = new AzureOpenAIPromptExecutionSettings()
{
    ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
};

var chatHistory = new ChatHistory();

while (true)
{
    Console.Write("Q:");
    var prompt = Console.ReadLine();
    chatHistory.AddUserMessage(prompt!);

    var answer = await chatService.GetChatMessageContentAsync(chatHistory, promptSettings, kernel);
    Console.WriteLine(answer.ToString());
}

public class AgePlugin
{
    [KernelFunction("get_name")]
    [Description("Gets the age by the name")]
    public int GetAge(string name)
    {
        switch (name)
        {
            case "Emiliano":
                return 30;
            case "Valentina":
                return 1;
            default:
                break;
        }

        return -1;
    }
}

