using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel.Embeddings;
using GraphApi.Intelligence.Settings;
using GraphApi.Models.Documents;

namespace GraphApi.Intelligence.Services;

public class EmbeddingService
{
    private readonly ITextEmbeddingGenerationService _embeddingService;
    private readonly OpenAiSettings _settings;

    public EmbeddingService(
        ITextEmbeddingGenerationService embeddingService,
        IOptions<OpenAiSettings> settings)
    {
        _embeddingService = embeddingService;
        _settings = settings.Value;
    }

    /// <summary>
    /// Builds a text representation of a vertex for embedding generation.
    /// Each vertex type produces a different semantic fingerprint.
    /// </summary>
    public static string BuildTextRepresentation(string vertexType, IDictionary<string, object> properties)
    {
        return vertexType switch
        {
            "Concepts" => $"{properties.GetValueOrDefault("name", "")}: " +
                          $"{properties.GetValueOrDefault("description", "")}",

            "Topics" => $"{properties.GetValueOrDefault("name", "")}: " +
                        $"{properties.GetValueOrDefault("description", "")} — " +
                        $"covers {properties.GetValueOrDefault("relatedConcepts", "")}",

            "Resources" => $"{properties.GetValueOrDefault("title", "")} by " +
                           $"{properties.GetValueOrDefault("author", "")}: " +
                           $"{properties.GetValueOrDefault("description", "")}",

            "Authors" => $"{properties.GetValueOrDefault("name", "")}: " +
                         $"{properties.GetValueOrDefault("expertise", "")}",

            _ => properties.GetValueOrDefault("name", properties.GetValueOrDefault("title", "")).ToString() ?? ""
        };
    }

    /// <summary>
    /// Generates an embedding vector for a single text input.
    /// Uses text-embedding-3-small (1536 dimensions) by default.
    /// </summary>
    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        var embeddings = await _embeddingService.GenerateEmbeddingsAsync([text]);
        return embeddings[0].ToArray();
    }

    /// <summary>
    /// Generates embeddings for multiple texts in a single batch call.
    /// OpenAI supports up to 2048 inputs per batch request.
    /// </summary>
    public async Task<IReadOnlyList<float[]>> GenerateBatchEmbeddingsAsync(IList<string> texts)
    {
        var embeddings = await _embeddingService.GenerateEmbeddingsAsync(texts);
        return embeddings.Select(e => e.ToArray()).ToList();
    }
}
