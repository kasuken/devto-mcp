using System.Text.Json.Serialization;

namespace DevToMcp.Forem;

/// <summary>Body of POST /articles and PUT /articles/{id}: <c>{ "article": { ... } }</c>.</summary>
public sealed record ArticleRequest([property: JsonPropertyName("article")] ArticleBody Article);

public sealed class ArticleBody
{
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("body_markdown")]
    public string? BodyMarkdown { get; init; }

    [JsonPropertyName("published")]
    public bool? Published { get; init; }

    [JsonPropertyName("tags")]
    public string? Tags { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("series")]
    public string? Series { get; init; }

    [JsonPropertyName("main_image")]
    public string? MainImage { get; init; }

    [JsonPropertyName("canonical_url")]
    public string? CanonicalUrl { get; init; }

    [JsonPropertyName("organization_id")]
    public long? OrganizationId { get; init; }
}
