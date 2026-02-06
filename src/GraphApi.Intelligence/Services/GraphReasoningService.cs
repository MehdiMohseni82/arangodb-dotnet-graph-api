using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel.ChatCompletion;
using GraphApi.Intelligence.Settings;
using GraphApi.Models.Dtos;

namespace GraphApi.Intelligence.Services;

/// <summary>
/// Uses an LLM to synthesize insights from graph discovery results.
/// The LLM acts as a presentation layer — the graph remains the source of truth.
/// </summary>
public class GraphReasoningService
{
    private readonly IChatCompletionService _chatService;
    private readonly OpenAiSettings _settings;

    private const string SystemPrompt = """
        You are a knowledge graph analyst. You help users understand relationships
        between concepts by analyzing graph traversal results.

        RULES:
        1. Only reference nodes and relationships present in the provided context.
        2. Cite specific node IDs when making claims (e.g., "Kubernetes [Concepts/kubernetes]").
        3. Explain HOW nodes are connected using the edge types provided.
        4. If the context doesn't contain enough information to answer, say so explicitly.
        5. Never invent relationships or nodes not in the context.
        """;

    public GraphReasoningService(
        IChatCompletionService chatService,
        IOptions<OpenAiSettings> settings)
    {
        _chatService = chatService;
        _settings = settings.Value;
    }

    /// <summary>
    /// Generates an insight by feeding discovery results to the LLM
    /// with a structured prompt that enforces citation of graph nodes.
    /// </summary>
    public async Task<DiscoveryInsight> GenerateInsightAsync(
        string question,
        DiscoveryResult discoveryResult)
    {
        var contextBlock = BuildContextBlock(discoveryResult);

        var userPrompt = $"""
            ## Graph Context

            {contextBlock}

            ## Question

            {question}

            Provide a clear, structured answer citing specific nodes and relationships
            from the context above. Use the format [NodeName (ID)] when referencing nodes.
            """;

        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(SystemPrompt);
        chatHistory.AddUserMessage(userPrompt);

        var response = await _chatService.GetChatMessageContentAsync(chatHistory);
        var responseText = response.Content ?? "";

        // Validate citations — check that referenced IDs exist in the context
        var validNodeIds = GetAllNodeIds(discoveryResult);
        var citedIds = ExtractCitedIds(responseText, validNodeIds);
        var coverageScore = validNodeIds.Count > 0
            ? (double)citedIds.Count / validNodeIds.Count
            : 0;

        return new DiscoveryInsight
        {
            Question = question,
            Answer = responseText,
            CitedNodes = citedIds.ToList(),
            ConfidenceScore = Math.Round(coverageScore, 2),
            SemanticMatchCount = discoveryResult.SemanticMatches.Count,
            GraphDiscoveryCount = discoveryResult.GraphDiscoveries.Count
        };
    }

    private static string BuildContextBlock(DiscoveryResult result)
    {
        var lines = new List<string> { "### Semantic Matches (by relevance)" };

        foreach (var match in result.SemanticMatches)
        {
            lines.Add($"- [{match.Name}] (ID: {match.Id}, Score: {match.Score:F2})");
            if (!string.IsNullOrEmpty(match.Description))
                lines.Add($"  Description: {match.Description}");
        }

        lines.Add("\n### Graph Discoveries (by traversal)");

        foreach (var node in result.GraphDiscoveries)
        {
            var path = string.Join(" → ", node.EdgePath);
            lines.Add($"- [{node.Name}] (ID: {node.Id}, Depth: {node.Depth})");
            lines.Add($"  Discovered from: {node.DiscoveredFromName} via: {path}");
        }

        return string.Join("\n", lines);
    }

    private static HashSet<string> GetAllNodeIds(DiscoveryResult result)
    {
        var ids = new HashSet<string>();
        foreach (var m in result.SemanticMatches) ids.Add(m.Id);
        foreach (var g in result.GraphDiscoveries) ids.Add(g.Id);
        return ids;
    }

    private static HashSet<string> ExtractCitedIds(string text, HashSet<string> validIds)
    {
        return validIds.Where(id => text.Contains(id, StringComparison.OrdinalIgnoreCase)).ToHashSet();
    }
}

// --- DTO ---

public class DiscoveryInsight
{
    public required string Question { get; init; }
    public required string Answer { get; init; }
    public List<string> CitedNodes { get; init; } = [];
    public double ConfidenceScore { get; init; }
    public int SemanticMatchCount { get; init; }
    public int GraphDiscoveryCount { get; init; }
}
