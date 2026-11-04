using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Azure.Functions.Worker.Extensions.Mcp;

namespace DevToMcp.Forem;

/// <summary>
/// Thin wrapper over the Forem (dev.to) REST API v1. Every call returns the raw JSON
/// body, or a readable error string on a non-success status, so tools can hand the
/// result straight to the MCP client.
/// </summary>
/// <remarks>
/// The API key only ever comes from the caller's <see cref="ApiKeyHeaderName"/> header. There is
/// deliberately no server-side key: the MCP endpoint is anonymous, so a shared key would let
/// anyone act as that account.
/// </remarks>
public sealed class ForemClient(HttpClient http)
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

    public async Task<string> UploadImageAsync(ToolInvocationContext context, string filename, string imageBase64, CancellationToken cancellationToken = default)
    {
        var apiKey = ResolveApiKey(context);
        if (apiKey is null)
        {
            return $"Error: this tool needs a dev.to API key in the '{ApiKeyHeaderName}' header.";
        }

        const int maxBytes = 10 * 1024 * 1024;
        if (string.IsNullOrWhiteSpace(imageBase64) || imageBase64.Length > ((maxBytes + 2) / 3) * 4)
        {
            return "Error: provide a base64-encoded image of at most 10 MiB (without a data URL prefix).";
        }

        // Both path separators are rejected even when the host runs on Linux.
        if (string.IsNullOrWhiteSpace(filename) || filename.Length > 200 || filename.IndexOfAny(['/', '\\', '\r', '\n', '"']) >= 0)
        {
            return "Error: provide a filename only, up to 200 characters, without paths, quotes or newlines.";
        }

        var mediaType = Path.GetExtension(filename).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            _ => null,
        };
        if (mediaType is null)
        {
            return "Error: supported image extensions are .png, .jpg, .jpeg, .gif and .webp.";
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(imageBase64);
        }
        catch (FormatException)
        {
            return "Error: image_base64 must contain valid base64 without a data URL prefix.";
        }

        if (bytes.Length == 0 || bytes.Length > maxBytes)
        {
            return "Error: the decoded image must be between 1 byte and 10 MiB.";
        }

        // Keep image data in memory for this request only. DEV validates the image itself.
        using var request = new HttpRequestMessage(HttpMethod.Post, "images");
        request.Headers.Add("api-key", apiKey);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
        form.Add(file, "image", filename);
        request.Content = form;
        using var response = await http.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return response.IsSuccessStatusCode
            ? content
            : $"Error: dev.to returned {(int)response.StatusCode} {response.ReasonPhrase}. {content}";
    }

    private static string? ResolveApiKey(ToolInvocationContext context) =>
        context.Transport is HttpTransport transport
        && transport.Headers.TryGetValue(ApiKeyHeaderName, out var headerKey)
        && !string.IsNullOrWhiteSpace(headerKey)
            ? headerKey.Trim()
            : null;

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
