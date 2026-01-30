namespace GraphApi.Models.Documents;

/// <summary>
/// Represents a concept in the knowledge graph.
/// Concepts are the core building blocks representing ideas, technologies, or entities.
/// </summary>
public class ConceptDocument
{
    [NJsonSchema.Annotations.JsonSchema(Name = "_key")]
    public string? Key { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "name")]
    public required string Name { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "description")]
    public string? Description { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "category")]
    public string? Category { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "tags")]
    public List<string>? Tags { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public override string ToString() => Name;
}
