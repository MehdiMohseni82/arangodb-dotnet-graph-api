namespace GraphApi.Models.Documents;

/// <summary>
/// Represents an edge (relationship) between nodes in the knowledge graph.
/// </summary>
public class RelationshipEdge
{
    [NJsonSchema.Annotations.JsonSchema(Name = "_from")]
    public required string From { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "_to")]
    public required string To { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "type")]
    public EdgeType Type { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "weight")]
    public double Weight { get; set; } = 1.0;

    [NJsonSchema.Annotations.JsonSchema(Name = "metadata")]
    public Dictionary<string, string>? Metadata { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Defines the types of relationships in the knowledge graph.
/// </summary>
public enum EdgeType
{
    /// <summary>Concept relates to another concept</summary>
    RelatesTo = 10,

    /// <summary>Concept belongs to a topic</summary>
    BelongsToTopic = 20,

    /// <summary>Concept is a prerequisite for another</summary>
    PrerequisiteOf = 30,

    /// <summary>Resource explains a concept</summary>
    Explains = 40,

    /// <summary>Author created a resource</summary>
    AuthoredBy = 50,

    /// <summary>Resource references another resource</summary>
    References = 60,

    /// <summary>Author has expertise in a topic</summary>
    ExpertIn = 70,

    /// <summary>Topic is a subtopic of another</summary>
    SubtopicOf = 80
}
