using Microsoft.AspNetCore.Mvc;
using GraphApi.Data.Services;
using GraphApi.Intelligence.Services;
using GraphApi.Models.Dtos;

namespace GraphApi.Controllers;

/// <summary>
/// Semantic knowledge discovery endpoints.
/// Combines vector search, graph traversal, and LLM reasoning.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DiscoveryController : ControllerBase
{
    private readonly VectorSearchService _vectorSearch;
    private readonly HybridQueryService _hybridQuery;
    private readonly EmbeddingService _embeddingService;
    private readonly GraphReasoningService _reasoningService;

    public DiscoveryController(
        VectorSearchService vectorSearch,
        HybridQueryService hybridQuery,
        EmbeddingService embeddingService,
        GraphReasoningService reasoningService)
    {
        _vectorSearch = vectorSearch;
        _hybridQuery = hybridQuery;
        _embeddingService = embeddingService;
        _reasoningService = reasoningService;
    }

    /// <summary>
    /// Semantic search: find vertices by meaning using vector similarity.
    /// Supports filtering by collection, date range, and minimum score.
    /// </summary>
    /// <remarks>
    /// Example request:
    /// POST /api/discovery/search
    /// {
    ///   "query": "serverless architecture patterns",
    ///   "collections": ["Concepts", "Topics"],
    ///   "limit": 5
    /// }
    /// </remarks>
    [HttpPost("search")]
    public async Task<ActionResult<List<VectorSearchResult>>> Search(
        [FromBody] VectorSearchRequest request)
    {
        var queryVector = await _embeddingService.GenerateEmbeddingAsync(request.Query);
        var results = await _vectorSearch.SearchAsync(queryVector, request);
        return Ok(results);
    }

    /// <summary>
    /// Full discovery pipeline: vector search → graph traversal → LLM reasoning.
    /// Returns a structured insight with citations back to graph nodes.
    /// </summary>
    /// <remarks>
    /// Example request:
    /// POST /api/discovery/ask
    /// {
    ///   "question": "What are the prerequisites for Kubernetes?",
    ///   "traversalDepth": 2,
    ///   "limit": 10
    /// }
    /// </remarks>
    [HttpPost("ask")]
    public async Task<ActionResult<DiscoveryInsight>> Ask(
        [FromBody] DiscoveryAskRequest request)
    {
        var discoveryResult = await _hybridQuery.DiscoverAsync(
            request.Question,
            request.TraversalDepth,
            request.Limit);

        var insight = await _reasoningService.GenerateInsightAsync(
            request.Question,
            discoveryResult);

        return Ok(insight);
    }
}

// --- Request DTOs ---

public class VectorSearchRequest
{
    /// <summary>The natural-language search query.</summary>
    public required string Query { get; init; }

    /// <summary>Collections to search. Defaults to all vertex collections.</summary>
    public string[]? Collections { get; init; }

    /// <summary>Maximum number of results to return.</summary>
    public int Limit { get; init; } = 10;

    /// <summary>Minimum cosine similarity score (0.0 to 1.0).</summary>
    public double? MinScore { get; init; } = 0.5;

    /// <summary>Only include vertices created after this date.</summary>
    public DateTime? CreatedAfter { get; init; }

    /// <summary>Only include vertices created before this date.</summary>
    public DateTime? CreatedBefore { get; init; }
}

public class VectorSearchResult
{
    public required string Id { get; init; }
    public required string Key { get; init; }
    public required string Collection { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public double Score { get; init; }
}

public class DiscoveryAskRequest
{
    /// <summary>The natural-language question to answer.</summary>
    public required string Question { get; init; }

    /// <summary>How many graph hops to expand from each semantic match.</summary>
    public int TraversalDepth { get; init; } = 2;

    /// <summary>Maximum semantic matches to use as starting points.</summary>
    public int Limit { get; init; } = 10;
}
