using System.Text.Json.Serialization;

namespace GraphApi.Models.Dto;

/// <summary>
/// Represents a node (vertex) in a path result.
/// </summary>
public class PathNode
{
    [JsonPropertyName("position")]
    public int Position { get; set; }

    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("collection")]
    public string Collection { get; set; } = default!;

    [JsonPropertyName("label")]
    public string? Label { get; set; }

    [JsonPropertyName("properties")]
    public Dictionary<string, object>? Properties { get; set; }
}
