namespace GraphApi.Intelligence.Settings;

/// <summary>
/// Configuration for OpenAI API integration.
/// Add the following to appsettings.json:
///
/// "OpenAi": {
///   "ApiKey": "sk-your-api-key",
///   "EmbeddingModel": "text-embedding-3-small",
///   "ChatModel": "gpt-4o",
///   "EmbeddingDimensions": 1536
/// }
/// </summary>
public class OpenAiSettings
{
    public const string SectionName = "OpenAi";

    public required string ApiKey { get; init; }
    public string EmbeddingModel { get; init; } = "text-embedding-3-small";
    public string ChatModel { get; init; } = "gpt-4o";
    public int EmbeddingDimensions { get; init; } = 1536;
}
