namespace DevToMcp;

internal static class ToolsInformation
{
    public const string UploadImageToolName = "upload_image";
    public const string UploadImageToolDescription =
        "Uploads an image to dev.to and returns its hosted URL. Use the URL in article markdown or as main_image. Requires the caller's API key. Images become publicly accessible; upload only images intended for publication.";

    public const string ListArticlesToolName = "list_articles";
    public const string ListArticlesToolDescription =
        "Lists published dev.to articles, most popular first. Filter by tag, tags, excluded tags, username, state or top period.";

    public const string ListLatestArticlesToolName = "list_latest_articles";
    public const string ListLatestArticlesToolDescription =
        "Lists published dev.to articles sorted by publish date, newest first.";

    public const string SearchArticlesToolName = "search_articles";
    public const string SearchArticlesToolDescription =
        "Searches published dev.to articles by keyword.";

    public const string GetArticleToolName = "get_article";
    public const string GetArticleToolDescription =
        "Gets one published dev.to article, including its full markdown body. Pass either 'id', or both 'username' and 'slug'.";

    public const string ListOrganizationArticlesToolName = "list_organization_articles";
    public const string ListOrganizationArticlesToolDescription =
        "Lists the published articles of a dev.to organization.";

    public const string ListMyArticlesToolName = "list_my_articles";
    public const string ListMyArticlesToolDescription =
        "Lists the articles of the account that owns the configured API key. 'status' is published (default), unpublished or all.";

    public const string CreateArticleToolName = "create_article";
    public const string CreateArticleToolDescription =
        "Creates a new dev.to article for the configured account. It is saved as a DRAFT unless 'published' is explicitly true. Ask the user before publishing. Pass metadata (title, published, description, tags, series, main_image, canonical_url, organization_id) only in those fields; 'body_markdown' holds the post content alone, with no '---' front matter block.";

    public const string UpdateArticleToolName = "update_article";
    public const string UpdateArticleToolDescription =
        "Updates an article owned by the configured account. Only the fields you pass are changed. Setting 'published' to false turns a published article back into a draft. Pass metadata only in the dedicated fields; 'body_markdown' holds the post content alone, with no '---' front matter block. If the current body starts with front matter, send the body without it and move its values into the fields.";

    public const string GetMeToolName = "get_me";
    public const string GetMeToolDescription =
        "Gets the profile of the dev.to account that owns the configured API key.";

    public const string GetUserToolName = "get_user";
    public const string GetUserToolDescription =
        "Gets a dev.to user's public profile by numeric id or by username.";

    public const string GetOrganizationToolName = "get_organization";
    public const string GetOrganizationToolDescription =
        "Gets a dev.to organization's public profile by its username.";

    public const string ListCommentsToolName = "list_comments";
    public const string ListCommentsToolDescription =
        "Lists the comments of a dev.to article as a threaded tree.";

    public const string GetCommentToolName = "get_comment";
    public const string GetCommentToolDescription =
        "Gets one dev.to comment and its replies by the comment's alphanumeric id code.";

    public const string ListTagsToolName = "list_tags";
    public const string ListTagsToolDescription =
        "Lists dev.to tags, most popular first.";

    public const string ListFollowedTagsToolName = "list_followed_tags";
    public const string ListFollowedTagsToolDescription =
        "Lists the tags followed by the configured account.";

    public const string ListFollowersToolName = "list_followers";
    public const string ListFollowersToolDescription =
        "Lists the users who follow the configured account.";

    public const string GetAnalyticsTotalsToolName = "get_analytics_totals";
    public const string GetAnalyticsTotalsToolDescription =
        "Gets lifetime views, reactions and comments for the configured account, or for one article or organization.";
}
