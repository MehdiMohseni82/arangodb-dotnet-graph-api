using System.Text.Json.Serialization;

namespace GraphApi.Models.Dto;

/// <summary>
/// Represents an edge in a path result.
/// </summary>
public class PathEdge
{
    [JsonPropertyName("from")]
    public string From { get; set; } = default!;

    [JsonPropertyName("to")]
    public string To { get; set; } = default!;

    [JsonPropertyName("type")]
    public int? Type { get; set; }

    [JsonPropertyName("typeName")]
    public string? TypeName { get; set; }

    [JsonPropertyName("weight")]
    public double Weight { get; set; } = 1.0;

    [JsonPropertyName("metadata")]
    public Dictionary<string, string>? Metadata { get; set; }

    [JsonPropertyName("edgeId")]
    public string? EdgeId { get; set; }
}
