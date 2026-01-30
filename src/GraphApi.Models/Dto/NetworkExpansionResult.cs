using System.Text.Json.Serialization;

namespace GraphApi.Models.Dto;

/// <summary>
/// Result of expanding a network from a starting node.
/// Contains all discovered nodes and their paths from the origin.
/// </summary>
public class NetworkExpansionResult
{
    [JsonPropertyName("startNodeId")]
    public string StartNodeId { get; set; } = default!;

    [JsonPropertyName("maxDepth")]
    public int MaxDepth { get; set; }

    [JsonPropertyName("nodes")]
    public Dictionary<string, TraversalNode> Nodes { get; set; } = new();

    [JsonPropertyName("statistics")]
    public TraversalStatistics Statistics { get; set; } = new();
}

/// <summary>
/// Represents a discovered node during network expansion.
/// </summary>
public class TraversalNode
{
    [JsonPropertyName("nodeId")]
    public string NodeId { get; set; } = default!;

    [JsonPropertyName("nodeKey")]
    public string NodeKey { get; set; } = default!;

    [JsonPropertyName("collection")]
    public string Collection { get; set; } = default!;

    [JsonPropertyName("label")]
    public string? Label { get; set; }

    [JsonPropertyName("depth")]
    public int Depth { get; set; }

    [JsonPropertyName("pathVertexIds")]
    public List<string> PathVertexIds { get; set; } = new();

    [JsonPropertyName("pathEdges")]
    public List<TraversalEdge> PathEdges { get; set; } = new();
}

/// <summary>
/// Represents an edge discovered during traversal.
/// </summary>
public class TraversalEdge
{
    [JsonPropertyName("edgeId")]
    public string EdgeId { get; set; } = default!;

    [JsonPropertyName("from")]
    public string From { get; set; } = default!;

    [JsonPropertyName("to")]
    public string To { get; set; } = default!;

    [JsonPropertyName("type")]
    public int? Type { get; set; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, string>? Metadata { get; set; }
}

/// <summary>
/// Statistics about the traversal operation.
/// </summary>
public class TraversalStatistics
{
    [JsonPropertyName("totalNodes")]
    public int TotalNodes { get; set; }

    [JsonPropertyName("executionTimeMs")]
    public long ExecutionTimeMs { get; set; }

    [JsonPropertyName("nodesByDepth")]
    public Dictionary<int, int> NodesByDepth { get; set; } = new();
}
