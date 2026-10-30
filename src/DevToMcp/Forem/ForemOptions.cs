namespace DevToMcp.Forem;

public sealed class ForemOptions
{
    public string BaseUrl { get; set; } = "https://dev.to/api";

    public string? ApiKey { get; set; }
}
