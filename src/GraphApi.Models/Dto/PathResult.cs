using System.Text.Json.Serialization;

namespace GraphApi.Models.Dto;

/// <summary>
/// Represents a complete path between two nodes in the graph.
/// </summary>
public class PathResult
{
    [JsonPropertyName("path")]
    public List<PathNode> Path { get; set; } = new();

    [JsonPropertyName("edges")]
    public List<PathEdge> Edges { get; set; } = new();

    [JsonPropertyName("totalWeight")]
    public double TotalWeight { get; set; }
}
