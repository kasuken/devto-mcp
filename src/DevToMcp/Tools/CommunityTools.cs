using DevToMcp.Forem;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Mcp;
using static DevToMcp.ToolsInformation;

namespace DevToMcp.Tools;

public class CommunityTools(ForemClient forem)
{
    [Function(nameof(GetMe))]
    public Task<string> GetMe(
        [McpToolTrigger(GetMeToolName, GetMeToolDescription)] ToolInvocationContext context,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "users/me", requiresAuth: true, cancellationToken: cancellationToken);

    [Function(nameof(GetUser))]
    public Task<string> GetUser(
        [McpToolTrigger(GetUserToolName, GetUserToolDescription)] ToolInvocationContext context,
        [McpToolProperty("id", "Numeric user id.")] string? id,
        [McpToolProperty("username", "Username of the user.")] string? username,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(username))
        {
            return forem.GetAsync(context, "users/by_username", new Dictionary<string, object?> { ["url"] = username }, cancellationToken: cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(id))
        {
            return forem.GetAsync(context, $"users/{Uri.EscapeDataString(id)}", cancellationToken: cancellationToken);
        }

        return Task.FromResult("Error: pass either 'id' or 'username'.");
    }

    [Function(nameof(GetOrganization))]
    public Task<string> GetOrganization(
        [McpToolTrigger(GetOrganizationToolName, GetOrganizationToolDescription)] ToolInvocationContext context,
        [McpToolProperty("username", "Organization username.", true)] string username,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, $"organizations/{Uri.EscapeDataString(username)}", cancellationToken: cancellationToken);

    [Function(nameof(ListComments))]
    public Task<string> ListComments(
        [McpToolTrigger(ListCommentsToolName, ListCommentsToolDescription)] ToolInvocationContext context,
        [McpToolProperty("article_id", "Numeric id of the article.", true)] long articleId,
        [McpToolProperty("page", "Page number, starting at 1.")] int? page,
        [McpToolProperty("per_page", "Top-level comments per page (default 30, max 1000).")] int? perPage,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "comments", new Dictionary<string, object?>
        {
            ["a_id"] = articleId,
            ["page"] = page,
            ["per_page"] = perPage,
        }, cancellationToken: cancellationToken);

    [Function(nameof(GetComment))]
    public Task<string> GetComment(
        [McpToolTrigger(GetCommentToolName, GetCommentToolDescription)] ToolInvocationContext context,
        [McpToolProperty("id", "Alphanumeric comment id code, e.g. '2h1k'.", true)] string id,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, $"comments/{Uri.EscapeDataString(id)}", cancellationToken: cancellationToken);

    [Function(nameof(ListTags))]
    public Task<string> ListTags(
        [McpToolTrigger(ListTagsToolName, ListTagsToolDescription)] ToolInvocationContext context,
        [McpToolProperty("page", "Page number, starting at 1.")] int? page,
        [McpToolProperty("per_page", "Items per page (default 10, max 1000).")] int? perPage,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "tags", new Dictionary<string, object?>
        {
            ["page"] = page,
            ["per_page"] = perPage,
        }, cancellationToken: cancellationToken);

    [Function(nameof(ListFollowedTags))]
    public Task<string> ListFollowedTags(
        [McpToolTrigger(ListFollowedTagsToolName, ListFollowedTagsToolDescription)] ToolInvocationContext context,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "follows/tags", requiresAuth: true, cancellationToken: cancellationToken);

    [Function(nameof(ListFollowers))]
    public Task<string> ListFollowers(
        [McpToolTrigger(ListFollowersToolName, ListFollowersToolDescription)] ToolInvocationContext context,
        [McpToolProperty("page", "Page number, starting at 1.")] int? page,
        [McpToolProperty("per_page", "Items per page.")] int? perPage,
        [McpToolProperty("sort", "created_at (oldest first) or -created_at (newest first).")] string? sort,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "followers/users", new Dictionary<string, object?>
        {
            ["page"] = page,
            ["per_page"] = perPage,
            ["sort"] = sort,
        }, requiresAuth: true, cancellationToken);

    [Function(nameof(GetAnalyticsTotals))]
    public Task<string> GetAnalyticsTotals(
        [McpToolTrigger(GetAnalyticsTotalsToolName, GetAnalyticsTotalsToolDescription)] ToolInvocationContext context,
        [McpToolProperty("article_id", "Limit to one article.")] long? articleId,
        [McpToolProperty("organization_id", "Limit to one organization.")] long? organizationId,
        CancellationToken cancellationToken) =>
        forem.GetAsync(context, "analytics/totals", new Dictionary<string, object?>
        {
            ["article_id"] = articleId,
            ["organization_id"] = organizationId,
        }, requiresAuth: true, cancellationToken);
}
