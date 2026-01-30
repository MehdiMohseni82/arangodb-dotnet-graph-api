namespace GraphApi.Models.Documents;

/// <summary>
/// Represents a topic category in the knowledge graph.
/// Topics group related concepts together (e.g., "Cloud Computing", "Machine Learning").
/// </summary>
public class TopicDocument
{
    [NJsonSchema.Annotations.JsonSchema(Name = "_key")]
    public string? Key { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "name")]
    public required string Name { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "description")]
    public string? Description { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "parentTopic")]
    public string? ParentTopic { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "level")]
    public int Level { get; set; } = 0;

    public override string ToString() => Name;
}
