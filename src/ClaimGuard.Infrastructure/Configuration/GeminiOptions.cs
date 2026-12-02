namespace ClaimGuard.Infrastructure.Configuration;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";
    public const string DefaultModel = "gemini-3-flash-preview";
    public const string DefaultEmbeddingModel = "gemini-embedding-001";
    public const string DefaultOpenAiCompatibleEndpoint = "https://generativelanguage.googleapis.com/v1beta/openai/";

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = DefaultModel;

    public string EmbeddingModel { get; set; } = DefaultEmbeddingModel;

    public string Endpoint { get; set; } = DefaultOpenAiCompatibleEndpoint;
}
