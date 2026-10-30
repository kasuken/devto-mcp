using System.Net.Http.Headers;
using DevToMcp.Forem;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

builder.Services
    .AddOptions<ForemOptions>()
    .Configure(options =>
    {
        options.ApiKey = Environment.GetEnvironmentVariable("DEVTO_API_KEY");
        options.BaseUrl = Environment.GetEnvironmentVariable("DEVTO_BASE_URL") ?? options.BaseUrl;
    });

builder.Services
    .AddHttpClient<ForemClient>((services, client) =>
    {
        var options = services.GetRequiredService<IOptions<ForemOptions>>().Value;
        client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.forem.api-v1+json"));
        // dev.to rejects requests without a User-Agent.
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("devto-mcp", "1.0"));
    })
    // Never retry POST/PUT: a retried create_article could publish a duplicate post.
    .AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods());

builder.Build().Run();
