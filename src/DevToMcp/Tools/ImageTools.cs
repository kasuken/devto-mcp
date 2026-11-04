using DevToMcp.Forem;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Mcp;
using static DevToMcp.ToolsInformation;

namespace DevToMcp.Tools;

public class ImageTools(ForemClient forem)
{
    [Function(nameof(UploadImage))]
    public Task<string> UploadImage(
        [McpToolTrigger(UploadImageToolName, UploadImageToolDescription)] ToolInvocationContext context,
        [McpToolProperty("filename", "Image filename with .png, .jpg, .jpeg, .gif or .webp extension; no path.", true)] string filename,
        [McpToolProperty("image_base64", "Base64-encoded image bytes, without a data URL prefix. Maximum decoded size: 10 MiB.", true)] string imageBase64,
        CancellationToken cancellationToken) =>
        forem.UploadImageAsync(context, filename, imageBase64, cancellationToken);
}
