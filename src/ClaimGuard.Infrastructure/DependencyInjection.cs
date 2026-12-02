using System.ClientModel;
using System.ClientModel.Primitives;
using ClaimGuard.Application.Interfaces;
using ClaimGuard.Application.Services;
using ClaimGuard.Application.Tools;
using ClaimGuard.Domain.Interfaces;
using ClaimGuard.Infrastructure.Configuration;
using ClaimGuard.Infrastructure.Http;
using ClaimGuard.Infrastructure.Persistence;
using ClaimGuard.Infrastructure.Repositories;
using ClaimGuard.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;
using OpenAI.Chat;
using OpenAI.Embeddings;

namespace ClaimGuard.Infrastructure;

public static class DependencyInjection
{
    public const string DefaultConnectionName = "DefaultConnection";
    public const string RunbooksFolderName = "Runbooks";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string? connectionString = configuration.GetConnectionString(DefaultConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{DefaultConnectionName}' was not configured.");
        }

        services.AddDbContext<ClaimGuardDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<IClaimRepository, ClaimRepository>();
        services.AddScoped<IPolicyRepository, PolicyRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IClaimQueryService, ClaimQueryService>();

        services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(serviceProvider =>
        {
            IConfiguration runtimeConfig = serviceProvider.GetRequiredService<IConfiguration>();
            OpenAIClient openAiClient = CreateGeminiOpenAiClient(runtimeConfig);

            string? configuredEmbeddingModel = runtimeConfig[$"{GeminiOptions.SectionName}:EmbeddingModel"];
            string embeddingModel = string.IsNullOrWhiteSpace(configuredEmbeddingModel)
                ? GeminiOptions.DefaultEmbeddingModel
                : configuredEmbeddingModel.Trim();

            EmbeddingClient geminiEmbeddingClient = openAiClient.GetEmbeddingClient(embeddingModel);
            return geminiEmbeddingClient.AsIEmbeddingGenerator();
        });

        services.AddSingleton<IRunbookSearchService>(serviceProvider =>
        {
            IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator =
                serviceProvider.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();

            string runbooksPath = Path.Combine(AppContext.BaseDirectory, RunbooksFolderName);
            return new MarkdownRunbookSearchService(embeddingGenerator, runbooksPath);
        });

        services.AddScoped<ClaimDiagnosticTools>();
        services.AddScoped<IClaimAssistantService, ClaimAssistantService>();

        services
            .AddChatClient(serviceProvider =>
            {
                IConfiguration runtimeConfig = serviceProvider.GetRequiredService<IConfiguration>();
                OpenAIClient openAiClient = CreateGeminiOpenAiClient(runtimeConfig);

                string? configuredModel = runtimeConfig[$"{GeminiOptions.SectionName}:Model"];
                string model = string.IsNullOrWhiteSpace(configuredModel)
                    ? GeminiOptions.DefaultModel
                    : configuredModel.Trim();

                ChatClient geminiChatClient = openAiClient.GetChatClient(model);
                return geminiChatClient.AsIChatClient();
            })
            .UseFunctionInvocation();

        return services;
    }

    private static OpenAIClient CreateGeminiOpenAiClient(IConfiguration runtimeConfig)
    {
        string? apiKey = runtimeConfig[$"{GeminiOptions.SectionName}:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "Gemini API key is missing. Configure 'Gemini:ApiKey' via 'dotnet user-secrets set \"Gemini:ApiKey\" \"<YOUR_API_KEY>\"'.");
        }

        string? configuredEndpoint = runtimeConfig[$"{GeminiOptions.SectionName}:Endpoint"];
        string endpoint = string.IsNullOrWhiteSpace(configuredEndpoint)
            ? GeminiOptions.DefaultOpenAiCompatibleEndpoint
            : configuredEndpoint.Trim();

        GeminiOpenAiCompatibilityHandler compatibilityHandler = new GeminiOpenAiCompatibilityHandler();
        HttpClient httpClient = new HttpClient(compatibilityHandler);

        OpenAIClientOptions openAiOptions = new OpenAIClientOptions
        {
            Endpoint = new Uri(endpoint),
            Transport = new HttpClientPipelineTransport(httpClient)
        };

        ApiKeyCredential credential = new ApiKeyCredential(apiKey.Trim());
        return new OpenAIClient(credential, openAiOptions);
    }
}
