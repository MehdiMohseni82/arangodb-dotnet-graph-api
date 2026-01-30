using System.Text.Json.Serialization;

namespace GraphApi.Models.Dto;

/// <summary>
/// Result of a node search operation.
/// </summary>
public class NodeSearchResult
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("key")]
    public string Key { get; set; } = default!;

    [JsonPropertyName("collection")]
    public string Collection { get; set; } = default!;

    [JsonPropertyName("label")]
    public string Label { get; set; } = default!;

    [JsonPropertyName("score")]
    public double Score { get; set; }

    [JsonPropertyName("matchedField")]
    public string? MatchedField { get; set; }

    [JsonPropertyName("properties")]
    public Dictionary<string, object>? Properties { get; set; }
}
