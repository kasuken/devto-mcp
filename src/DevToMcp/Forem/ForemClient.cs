using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Azure.Functions.Worker.Extensions.Mcp;
using Microsoft.Extensions.Options;

namespace DevToMcp.Forem;

/// <summary>
/// Thin wrapper over the Forem (dev.to) REST API v1. Every call returns the raw JSON
/// body, or a readable error string on a non-success status, so tools can hand the
/// result straight to the MCP client.
/// </summary>
/// <remarks>
/// The API key comes from the caller's <see cref="ApiKeyHeaderName"/> header, so each MCP
/// client can use its own dev.to account. The DEVTO_API_KEY app setting is only a fallback.
/// </remarks>
public sealed class ForemClient(HttpClient http, IOptions<ForemOptions> options)
{
    public const string ApiKeyHeaderName = "X-DevTo-Api-Key";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public Task<string> GetAsync(ToolInvocationContext context, string path, IReadOnlyDictionary<string, object?>? query = null, bool requiresAuth = false, CancellationToken cancellationToken = default) =>
        SendAsync(context, HttpMethod.Get, path, query, body: null, requiresAuth, cancellationToken);

    public Task<string> PostAsync(ToolInvocationContext context, string path, object body, CancellationToken cancellationToken = default) =>
        SendAsync(context, HttpMethod.Post, path, query: null, body, requiresAuth: true, cancellationToken);

    public Task<string> PutAsync(ToolInvocationContext context, string path, object body, CancellationToken cancellationToken = default) =>
        SendAsync(context, HttpMethod.Put, path, query: null, body, requiresAuth: true, cancellationToken);

    private string? ResolveApiKey(ToolInvocationContext context)
    {
        if (context.Transport is HttpTransport transport
            && transport.Headers.TryGetValue(ApiKeyHeaderName, out var headerKey)
            && !string.IsNullOrWhiteSpace(headerKey))
        {
            return headerKey.Trim();
        }

        return string.IsNullOrWhiteSpace(options.Value.ApiKey) ? null : options.Value.ApiKey;
    }

    private async Task<string> SendAsync(ToolInvocationContext context, HttpMethod method, string path, IReadOnlyDictionary<string, object?>? query, object? body, bool requiresAuth, CancellationToken cancellationToken)
    {
        var apiKey = ResolveApiKey(context);
        if (requiresAuth && apiKey is null)
        {
            return $"Error: this tool needs a dev.to API key. Add an '{ApiKeyHeaderName}' header to your MCP client configuration (generate a key at https://dev.to/settings/extensions).";
        }

        using var request = new HttpRequestMessage(method, BuildUri(path, query));
        if (apiKey is not null)
        {
            request.Headers.Add("api-key", apiKey);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: SerializerOptions);
        }

        using var response = await http.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            return string.IsNullOrWhiteSpace(content) ? $"{(int)response.StatusCode} {response.ReasonPhrase}" : content;
        }

        return $"Error: dev.to returned {(int)response.StatusCode} {response.ReasonPhrase}. {content}";
    }

    private static string BuildUri(string path, IReadOnlyDictionary<string, object?>? query)
    {
        path = path.TrimStart('/');
        if (query is null)
        {
            return path;
        }

        var parts = query
            .Where(kv => kv.Value is not null && !(kv.Value is string s && string.IsNullOrWhiteSpace(s)))
            .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(FormatValue(kv.Value!))}")
            .ToList();

        return parts.Count == 0 ? path : $"{path}?{string.Join('&', parts)}";
    }

    private static string FormatValue(object value) => value switch
    {
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };
}
