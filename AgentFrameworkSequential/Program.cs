using Microsoft.Agents.AI.DevUI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

// Set up the Azure OpenAI client
var endpoint = builder.Configuration["AZURE_OPENAI_ENDPOINT"] ?? throw new InvalidOperationException("AZURE_OPENAI_ENDPOINT is not set.");
var deploymentName = builder.Configuration["AZURE_OPENAI_DEPLOYMENT_NAME"] ?? "gpt-4o-mini";

var chatClient = new AzureOpenAIClient(new Uri(endpoint), new AzureCliCredential())
            .GetChatClient(deploymentName)
            .AsIChatClient();


// Set up your chat client
builder.Services.AddChatClient(chatClient);

// Create the agent instances we'll use in the sequential workflow
// (these return ChatClientAgent-like objects provided by the chat client)
var summaryAgent = builder.AddAIAgent(name: "SummaryAgent", instructions: "Summarize the text you are given to max 20 words");
var translationAgent = builder.AddAIAgent(name: "TranslationAgent", instructions: "Given a text Translate it to Spanish");

builder.AddWorkflow("Sequential-Workflow", (sp, key) =>
{
    var agents = new List<IHostedAgentBuilder>() { summaryAgent, translationAgent }.Select(ab => sp.GetRequiredKeyedService<AIAgent>(ab.Name));
    return AgentWorkflowBuilder.BuildConcurrent(workflowName: key, agents: agents);
}).AddAsAIAgent();

// Register services for OpenAI responses and conversations (required for DevUI)
builder.Services.AddOpenAIResponses();
builder.Services.AddOpenAIConversations();

var app = builder.Build();

// Map endpoints for OpenAI responses and conversations (required for DevUI)
app.MapOpenAIResponses();
app.MapOpenAIConversations();

// DevUI UI
app.MapDevUI();

app.Run();