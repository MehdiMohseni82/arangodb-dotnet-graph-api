namespace GraphApi.Models.Documents;

/// <summary>
/// Represents a learning resource in the knowledge graph.
/// Resources are materials that help understand concepts (articles, videos, tutorials).
/// </summary>
public class ResourceDocument
{
    [NJsonSchema.Annotations.JsonSchema(Name = "_key")]
    public string? Key { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "title")]
    public required string Title { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "url")]
    public string? Url { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "type")]
    public ResourceType Type { get; set; } = ResourceType.Article;

    [NJsonSchema.Annotations.JsonSchema(Name = "difficulty")]
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Intermediate;

    [NJsonSchema.Annotations.JsonSchema(Name = "publishedAt")]
    public DateTime? PublishedAt { get; set; }

    public override string ToString() => Title;
}

public enum ResourceType
{
    Article = 1,
    Video = 2,
    Tutorial = 3,
    Documentation = 4,
    Book = 5,
    Course = 6
}

public enum DifficultyLevel
{
    Beginner = 1,
    Intermediate = 2,
    Advanced = 3,
    Expert = 4
}
