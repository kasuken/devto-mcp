using DevToMcp.Forem;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Mcp;
using static DevToMcp.ToolsInformation;

namespace DevToMcp.Tools;

public class ArticleTools(ForemClient forem)
{
    [Function(nameof(ListArticles))]
    public Task<string> ListArticles(
        [McpToolTrigger(ListArticlesToolName, ListArticlesToolDescription)] ToolInvocationContext context,
        [McpToolProperty("tag", "Only articles with this tag.")] string? tag,
        [McpToolProperty("tags", "Comma-separated tags; articles must have all of them.")] string? tags,
        [McpToolProperty("tags_exclude", "Comma-separated tags to exclude.")] string? tagsExclude,
        [McpToolProperty("username", "Only articles by this user or organization username.")] string? username,
        [McpToolProperty("state", "fresh, rising or all.")] string? state,
        [McpToolProperty("top", "Most popular articles of the last N days.")] int? top,
        [McpToolProperty("page", "Page number, starting at 1.")] int? page,
        [McpToolProperty("per_page", "Items per page (default 30, max 1000).")] int? perPage,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "articles", new Dictionary<string, object?>
        {
            ["tag"] = tag,
            ["tags"] = tags,
            ["tags_exclude"] = tagsExclude,
            ["username"] = username,
            ["state"] = state,
            ["top"] = top,
            ["page"] = page,
            ["per_page"] = perPage,
        }, cancellationToken: cancellationToken);

    [Function(nameof(ListLatestArticles))]
    public Task<string> ListLatestArticles(
        [McpToolTrigger(ListLatestArticlesToolName, ListLatestArticlesToolDescription)] ToolInvocationContext context,
        [McpToolProperty("page", "Page number, starting at 1.")] int? page,
        [McpToolProperty("per_page", "Items per page (default 30, max 1000).")] int? perPage,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "articles/latest", new Dictionary<string, object?>
        {
            ["page"] = page,
            ["per_page"] = perPage,
        }, cancellationToken: cancellationToken);

    [Function(nameof(SearchArticles))]
    public Task<string> SearchArticles(
        [McpToolTrigger(SearchArticlesToolName, SearchArticlesToolDescription)] ToolInvocationContext context,
        [McpToolProperty("q", "Search query.", true)] string q,
        [McpToolProperty("top", "Only articles from the last N days.")] int? top,
        [McpToolProperty("page", "Page number, starting at 1.")] int? page,
        [McpToolProperty("per_page", "Items per page.")] int? perPage,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "articles/search", new Dictionary<string, object?>
        {
            ["q"] = q,
            ["top"] = top,
            ["page"] = page,
            ["per_page"] = perPage,
        }, cancellationToken: cancellationToken);

    [Function(nameof(GetArticle))]
    public Task<string> GetArticle(
        [McpToolTrigger(GetArticleToolName, GetArticleToolDescription)] ToolInvocationContext context,
        [McpToolProperty("id", "Numeric article id.")] long? id,
        [McpToolProperty("username", "Author or organization username (use with 'slug').")] string? username,
        [McpToolProperty("slug", "Article slug (use with 'username').")] string? slug,
        CancellationToken cancellationToken)
    {
        if (id is not null)
        {
            return forem.GetAsync(context, $"articles/{id}", cancellationToken: cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(slug))
        {
            return forem.GetAsync(context, $"articles/{Uri.EscapeDataString(username)}/{Uri.EscapeDataString(slug)}", cancellationToken: cancellationToken);
        }

        return Task.FromResult("Error: pass either 'id', or both 'username' and 'slug'.");
    }

    [Function(nameof(ListOrganizationArticles))]
    public Task<string> ListOrganizationArticles(
        [McpToolTrigger(ListOrganizationArticlesToolName, ListOrganizationArticlesToolDescription)] ToolInvocationContext context,
        [McpToolProperty("organization", "Organization username or id.", true)] string organization,
        [McpToolProperty("page", "Page number, starting at 1.")] int? page,
        [McpToolProperty("per_page", "Items per page.")] int? perPage,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, $"organizations/{Uri.EscapeDataString(organization)}/articles", new Dictionary<string, object?>
        {
            ["page"] = page,
            ["per_page"] = perPage,
        }, cancellationToken: cancellationToken);

    [Function(nameof(ListMyArticles))]
    public Task<string> ListMyArticles(
        [McpToolTrigger(ListMyArticlesToolName, ListMyArticlesToolDescription)] ToolInvocationContext context,
        [McpToolProperty("status", "published (default), unpublished or all.")] string? status,
        [McpToolProperty("page", "Page number, starting at 1.")] int? page,
        [McpToolProperty("per_page", "Items per page (default 30, max 1000).")] int? perPage,
        CancellationToken cancellationToken)
    {
        var segment = status?.Trim().ToLowerInvariant() switch
        {
            null or "" or "published" => "published",
            "unpublished" or "draft" or "drafts" => "unpublished",
            "all" => "all",
            _ => null,
        };

        if (segment is null)
        {
            return Task.FromResult("Error: 'status' must be published, unpublished or all.");
        }

        return forem.GetAsync(context, $"articles/me/{segment}", new Dictionary<string, object?>
        {
            ["page"] = page,
            ["per_page"] = perPage,
        }, requiresAuth: true, cancellationToken);
    }

    [Function(nameof(CreateArticle))]
    public Task<string> CreateArticle(
        [McpToolTrigger(CreateArticleToolName, CreateArticleToolDescription)] ToolInvocationContext context,
        [McpToolProperty("title", "Article title.", true)] string title,
        [McpToolProperty("body_markdown", "Post content in markdown only. Do not start it with a '---' front matter block; use the other fields for title, tags, cover image and other metadata.")] string? bodyMarkdown,
        [McpToolProperty("published", "true publishes immediately; defaults to false (draft).")] bool? published,
        [McpToolProperty("tags", "Comma-separated tags, up to 4, e.g. 'dotnet,azure,mcp'.")] string? tags,
        [McpToolProperty("description", "Short description shown in feeds and previews.")] string? description,
        [McpToolProperty("series", "Name of the series this article belongs to.")] string? series,
        [McpToolProperty("main_image", "URL of the cover image (the front matter 'cover_image').")] string? mainImage,
        [McpToolProperty("canonical_url", "Canonical URL if the article was first published elsewhere.")] string? canonicalUrl,
        [McpToolProperty("organization_id", "Publish under this organization id.")] long? organizationId,
        CancellationToken cancellationToken) =>
        forem.PostAsync(context, "articles", new ArticleRequest(new ArticleBody
        {
            Title = title,
            BodyMarkdown = bodyMarkdown,
            Published = published ?? false,
            Tags = tags,
            Description = description,
            Series = series,
            MainImage = mainImage,
            CanonicalUrl = canonicalUrl,
            OrganizationId = organizationId,
        }), cancellationToken);

    [Function(nameof(UpdateArticle))]
    public Task<string> UpdateArticle(
        [McpToolTrigger(UpdateArticleToolName, UpdateArticleToolDescription)] ToolInvocationContext context,
        [McpToolProperty("id", "Numeric id of the article to update.", true)] long id,
        [McpToolProperty("title", "New title.")] string? title,
        [McpToolProperty("body_markdown", "New post content in markdown only, with no '---' front matter block.")] string? bodyMarkdown,
        [McpToolProperty("published", "true publishes the article, false turns it back into a draft.")] bool? published,
        [McpToolProperty("tags", "Comma-separated tags, up to 4.")] string? tags,
        [McpToolProperty("description", "New short description.")] string? description,
        [McpToolProperty("series", "Series name.")] string? series,
        [McpToolProperty("main_image", "URL of the cover image.")] string? mainImage,
        [McpToolProperty("canonical_url", "Canonical URL.")] string? canonicalUrl,
        [McpToolProperty("organization_id", "Organization id.")] long? organizationId,
        CancellationToken cancellationToken) =>
        forem.PutAsync(context, $"articles/{id}", new ArticleRequest(new ArticleBody
        {
            Title = title,
            BodyMarkdown = bodyMarkdown,
            Published = published,
            Tags = tags,
            Description = description,
            Series = series,
            MainImage = mainImage,
            CanonicalUrl = canonicalUrl,
            OrganizationId = organizationId,
        }), cancellationToken);
}
