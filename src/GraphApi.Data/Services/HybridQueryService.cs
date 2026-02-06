using GraphApi.Data.Services;
using GraphApi.Intelligence.Services;
using GraphApi.Models.Dtos;

namespace GraphApi.Data.Services;

/// <summary>
/// Orchestrates the hybrid discovery pipeline:
/// 1. Generate embedding for the user's query
/// 2. Find semantically similar nodes via vector search
/// 3. Expand each match using graph traversal (BFS)
/// 4. Merge and deduplicate results with provenance tracking
/// </summary>
public class HybridQueryService
{
    private readonly VectorSearchService _vectorSearch;
    private readonly ArangoGraphService _graphService;
    private readonly EmbeddingService _embeddingService;

    public HybridQueryService(
        VectorSearchService vectorSearch,
        ArangoGraphService graphService,
        EmbeddingService embeddingService)
    {
        _vectorSearch = vectorSearch;
        _graphService = graphService;
        _embeddingService = embeddingService;
    }

    /// <summary>
    /// Runs the full hybrid discovery pipeline: embed → search → traverse → merge.
    /// Each result is tagged with its provenance — how it was discovered.
    /// </summary>
    public async Task<DiscoveryResult> DiscoverAsync(string query, int traversalDepth = 2, int limit = 10)
    {
        // Step 1: Generate embedding for the query
        var queryVector = await _embeddingService.GenerateEmbeddingAsync(query);

        // Step 2: Find semantically similar nodes
        var searchRequest = new VectorSearchRequest
        {
            Query = query,
            Limit = limit,
            MinScore = 0.6
        };
        var semanticMatches = await _vectorSearch.SearchAsync(queryVector, searchRequest);

        // Step 3: Expand each semantic match via graph traversal
        var graphDiscoveries = new List<GraphDiscoveryNode>();
        var visitedIds = new HashSet<string>(semanticMatches.Select(m => m.Id));

        foreach (var match in semanticMatches)
        {
            var neighbors = await _graphService.ExpandNetworkAsync(
                match.Id,
                traversalDepth,
                edgeCollection: "Relationships");

            foreach (var neighbor in neighbors)
            {
                if (visitedIds.Add(neighbor.VertexId))
                {
                    graphDiscoveries.Add(new GraphDiscoveryNode
                    {
                        Id = neighbor.VertexId,
                        Name = neighbor.VertexName,
                        Collection = neighbor.VertexId.Split('/')[0],
                        DiscoveredFrom = match.Id,
                        DiscoveredFromName = match.Name,
                        EdgePath = neighbor.EdgeTypes,
                        Depth = neighbor.Depth
                    });
                }
            }
        }

        return new DiscoveryResult
        {
            Query = query,
            SemanticMatches = semanticMatches.Select(m => new SemanticMatchNode
            {
                Id = m.Id,
                Name = m.Name,
                Collection = m.Collection,
                Score = m.Score,
                Description = m.Description
            }).ToList(),
            GraphDiscoveries = graphDiscoveries
                .OrderBy(g => g.Depth)
                .Take(limit * 2)
                .ToList(),
            TotalResults = semanticMatches.Count + graphDiscoveries.Count
        };
    }
}

// --- Supporting DTOs ---

public class DiscoveryResult
{
    public required string Query { get; init; }
    public List<SemanticMatchNode> SemanticMatches { get; init; } = [];
    public List<GraphDiscoveryNode> GraphDiscoveries { get; init; } = [];
    public int TotalResults { get; init; }
}

public class SemanticMatchNode
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Collection { get; init; }
    public double Score { get; init; }
    public string? Description { get; init; }
}

public class GraphDiscoveryNode
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Collection { get; init; }
    public required string DiscoveredFrom { get; init; }
    public required string DiscoveredFromName { get; init; }
    public List<string> EdgePath { get; init; } = [];
    public int Depth { get; init; }
}
