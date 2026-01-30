namespace GraphApi.Models.Documents;

/// <summary>
/// Represents a content author in the knowledge graph.
/// Authors create resources and contribute to concepts.
/// </summary>
public class AuthorDocument
{
    [NJsonSchema.Annotations.JsonSchema(Name = "_key")]
    public string? Key { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "name")]
    public required string Name { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "email")]
    public string? Email { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "bio")]
    public string? Bio { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "expertise")]
    public List<string>? Expertise { get; set; }

    [NJsonSchema.Annotations.JsonSchema(Name = "profileUrl")]
    public string? ProfileUrl { get; set; }

    public override string ToString() => Name;
}
