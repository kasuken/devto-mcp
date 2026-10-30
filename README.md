# devto-mcp

A remote [Model Context Protocol](https://modelcontextprotocol.io) server for [DEV Community (dev.to)](https://dev.to), built on the [Forem API v1](https://developers.forem.com/api/v1) and hosted on Azure Functions with the [Functions MCP extension](https://learn.microsoft.com/azure/azure-functions/functions-bindings-mcp).

Ask your agent to find articles, read comments, check your stats or draft a new post. The agent calls these tools for you.

## Tools

| Tool | What it does | Needs API key |
| --- | --- | :---: |
| `list_articles` | Published articles, popular first. Filter by tag, tags, excluded tags, username, state or top period | |
| `list_latest_articles` | Published articles, newest first | |
| `search_articles` | Keyword search | |
| `get_article` | One article with its full markdown, by `id` or by `username` + `slug` | |
| `list_organization_articles` | An organization's articles | |
| `list_my_articles` | Your articles: `published`, `unpublished` or `all` | ✓ |
| `create_article` | New article. **Saved as a draft unless `published: true`** | ✓ |
| `update_article` | Change the fields you pass on one of your articles | ✓ |
| `get_me` | Your profile | ✓ |
| `get_user` | A user's profile by id or username | |
| `get_organization` | An organization's profile | |
| `list_comments` / `get_comment` | Threaded comments on an article, or one comment | |
| `list_tags` / `list_followed_tags` | Popular tags, or the tags you follow | –/✓ |
| `list_followers` | Your followers | ✓ |
| `get_analytics_totals` | Lifetime views, reactions and comments | ✓ |

Admin and moderator endpoints are left out on purpose. Every tool returns dev.to's JSON response as-is. When dev.to returns an error, the tool returns that status code and message as text.

## Project layout

```text
src/DevToMcp/
├── Program.cs              # host setup, typed HttpClient for dev.to
├── ToolsInformation.cs     # tool names and descriptions
├── Forem/                  # API client, options, request models
└── Tools/                  # MCP tool functions (ArticleTools, CommunityTools)
```

## Run locally

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download), [Azure Functions Core Tools](https://learn.microsoft.com/azure/azure-functions/functions-run-local) 4.0.7030 or later, and [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) for local host storage.

```bash
winget install Microsoft.Azure.FunctionsCoreTools
npm install -g azurite
```

1. Copy `src/DevToMcp/local.settings.example.json` to `src/DevToMcp/local.settings.json`. That file is git-ignored.
2. Start Azurite, then the function host:

   ```bash
   azurite --silent --location .azurite
   ```

   ```bash
   cd src/DevToMcp && func start
   ```

3. In VS Code, open [.vscode/mcp.json](.vscode/mcp.json) and start **devto-local**. When prompted, paste your dev.to API key, which you can generate at <https://dev.to/settings/extensions>. The server listens on `http://localhost:7071/runtime/webhooks/mcp`, using the Streamable HTTP transport.

The read-only public tools work without an API key. Leave the prompt empty to use only those.

## Your dev.to API key

Each user sets their own dev.to API key in their MCP client configuration. The client sends it with every request in the `X-DevTo-Api-Key` header:

```json
"headers": {
  "X-DevTo-Api-Key": "${input:devto-api-key}"
}
```

- The server uses that key for the call, so tools such as `get_me`, `list_my_articles` and `create_article` act on the caller's own dev.to account.
- The server never stores the key or writes it to logs.
- In VS Code, the `promptString` input with `"password": true` asks once and keeps the key in VS Code's secret storage, not in `mcp.json`.
- Other clients, such as Claude Desktop, Cursor or Copilot CLI, take the same header in their own HTTP server config.

If a request has no header, the server falls back to the `DEVTO_API_KEY` app setting, when one is set. Leave that setting empty on a shared deployment. Otherwise anyone with the function key acts as that account.

## Deploy to Azure (Flex Consumption)

These commands use the Azure CLI. Replace the names first. Storage account and function app names must be globally unique.

```bash
RG=rg-devto-mcp
LOCATION=westeurope
STORAGE=stdevtomcp$RANDOM
APP=func-devto-mcp-$RANDOM
```

```bash
az group create --name $RG --location $LOCATION
```

```bash
az storage account create --name $STORAGE --resource-group $RG --location $LOCATION --sku Standard_LRS --allow-blob-public-access false
```

```bash
az functionapp create --resource-group $RG --name $APP --storage-account $STORAGE --flexconsumption-location $LOCATION --runtime dotnet-isolated --runtime-version 10.0
```

If .NET 10 is not offered in your region yet, check what is with `az functionapp list-flexconsumption-runtimes --location $LOCATION --runtime dotnet-isolated`.

No app setting is needed: each user sends their own key from their client. To make the server act as one fixed account when a request has no key (for a deployment only you use), set a fallback. For production, keep it in Key Vault behind a [Key Vault reference](https://learn.microsoft.com/azure/app-service/app-service-key-vault-references).

```bash
az functionapp config appsettings set --resource-group $RG --name $APP --settings DEVTO_API_KEY=<your-dev.to-api-key>
```

Publish:

```bash
cd src/DevToMcp && func azure functionapp publish $APP
```

Or without Core Tools:

```bash
dotnet publish src/DevToMcp -c Release -o publish
```

```bash
tar -a -cf app.zip -C publish .
```

```bash
az functionapp deployment source config-zip --resource-group $RG --name $APP --src app.zip
```

## Connect a client

The MCP endpoint is `https://<APP>.azurewebsites.net/runtime/webhooks/mcp`. It requires the `mcp_extension` system key in the `x-functions-key` header, or in a `code` query parameter:

```bash
az functionapp keys list --resource-group $RG --name $APP --query systemKeys.mcp_extension --output tsv
```

In VS Code, start **devto-azure** from [.vscode/mcp.json](.vscode/mcp.json). It prompts for the app name and the key, so neither is saved in the repo.

## Security notes

- The endpoint stays behind the `mcp_extension` key. Do **not** set `webhookAuthorizationLevel` to `Anonymous`: anyone who reaches the endpoint can create and edit articles on your account.
- The system key only lets a client reach the server. Each caller's dev.to account is whatever key it sends in `X-DevTo-Api-Key`. If you set the `DEVTO_API_KEY` fallback, anyone with the system key can act as that account, so share the system key only with clients you trust. Rotate it with `az functionapp keys set` if it leaks.
- Always use HTTPS for a remote deployment, so the dev.to key in the header is encrypted in transit. `*.azurewebsites.net` already uses HTTPS.
- For per-user access, put [App Service authentication (Easy Auth)](https://learn.microsoft.com/azure/azure-functions/functions-mcp-tutorial) with Microsoft Entra ID in front of the endpoint.
- `create_article` defaults to a draft. Its tool description tells the agent to ask before publishing.
- POST and PUT requests to dev.to are never retried, so a timeout can't publish the same post twice.

## Configuration

| Setting | Required | Default |
| --- | --- | --- |
| `X-DevTo-Api-Key` (request header) | For write and account tools. Set it in the MCP client | – |
| `DEVTO_API_KEY` (app setting) | No. Fallback key used when a request has no header | – |
| `DEVTO_BASE_URL` | No. Point it at another Forem instance | `https://dev.to/api` |
