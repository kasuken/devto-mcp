#requires -Version 7
<#
.SYNOPSIS
    Adds the devto MCP server to Claude Code, Claude Desktop, Codex, GitHub Copilot (CLI and app)
    and Antigravity on this machine.

.DESCRIPTION
    Asks for your dev.to API key (hidden input) unless DEVTO_API_KEY is already set, stores it
    as a user environment variable, and adds a "devto" server to each client's config. Each
    config file is backed up to <file>.bak before it is changed. Run it again after rotating
    your key.

    How each client gets the key:
      Claude Code     ~/.claude.json                 header references ${DEVTO_API_KEY}
      Codex           ~/.codex/config.toml           env_http_headers reads DEVTO_API_KEY
      Claude Desktop  %APPDATA%\Claude\claude_desktop_config.json  key in the mcp-remote env block
      Copilot         ~/.copilot/mcp-config.json     key in the header (CLI and app share this file)
      Antigravity     ~/.gemini/antigravity/mcp_config.json and ~/.gemini/config/mcp_config.json
                                                     key in the header

.EXAMPLE
    ./scripts/configure-clients.ps1
#>
[CmdletBinding()]
param(
    [string]$Endpoint = 'https://dev-to-mcp-prod.azurewebsites.net/runtime/webhooks/mcp',
    [string]$ServerName = 'devto',
    [string]$McpRemoteVersion = '0.14.3'
)

$ErrorActionPreference = 'Stop'
$HeaderName = 'X-DevTo-Api-Key'
$UserHome = $env:USERPROFILE

function Get-ApiKey {
    $key = $env:DEVTO_API_KEY
    if ([string]::IsNullOrWhiteSpace($key)) {
        $key = [Environment]::GetEnvironmentVariable('DEVTO_API_KEY', 'User')
    }
    if ([string]::IsNullOrWhiteSpace($key)) {
        $secure = Read-Host 'Paste your dev.to API key (https://dev.to/settings/extensions)' -AsSecureString
        $key = [System.Net.NetworkCredential]::new('', $secure).Password
    }
    $key = $key.Trim()
    if ([string]::IsNullOrWhiteSpace($key)) { throw 'No dev.to API key provided.' }
    return $key
}

function Backup-File([string]$Path) {
    if ((Test-Path $Path) -and (Get-Item $Path).Length -gt 0) {
        Copy-Item $Path "$Path.bak" -Force
    }
}

function Read-JsonFile([string]$Path) {
    if (-not (Test-Path $Path) -or [string]::IsNullOrWhiteSpace((Get-Content $Path -Raw))) {
        return [ordered]@{}
    }
    return Get-Content $Path -Raw | ConvertFrom-Json -AsHashtable
}

function Write-JsonFile([string]$Path, $Data) {
    $dir = Split-Path $Path
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force $dir | Out-Null }
    $Data | ConvertTo-Json -Depth 100 | Set-Content -Path $Path -Encoding utf8NoBOM
}

function Set-McpServer([string]$Path, [string]$CollectionKey, [hashtable]$Server) {
    Backup-File $Path
    $config = Read-JsonFile $Path
    if (-not $config.Contains($CollectionKey) -or $null -eq $config[$CollectionKey]) {
        $config[$CollectionKey] = [ordered]@{}
    }
    $config[$CollectionKey][$ServerName] = $Server
    Write-JsonFile $Path $config
    Write-Host "  updated $Path"
}

$apiKey = Get-ApiKey
[Environment]::SetEnvironmentVariable('DEVTO_API_KEY', $apiKey, 'User')
$env:DEVTO_API_KEY = $apiKey
Write-Host "Stored DEVTO_API_KEY as a user environment variable."

Write-Host 'Claude Code'
Set-McpServer "$UserHome\.claude.json" 'mcpServers' ([ordered]@{
    type    = 'http'
    url     = $Endpoint
    headers = [ordered]@{ $HeaderName = '${DEVTO_API_KEY}' }
})

Write-Host 'Claude Desktop'
Set-McpServer "$env:APPDATA\Claude\claude_desktop_config.json" 'mcpServers' ([ordered]@{
    command = 'npx'
    args    = @('-y', "mcp-remote@$McpRemoteVersion", $Endpoint, '--header', "${HeaderName}:`${DEVTO_API_KEY}")
    env     = [ordered]@{ DEVTO_API_KEY = $apiKey }
})

Write-Host 'GitHub Copilot (CLI and app)'
Set-McpServer "$UserHome\.copilot\mcp-config.json" 'mcpServers' ([ordered]@{
    type    = 'http'
    url     = $Endpoint
    headers = [ordered]@{ $HeaderName = $apiKey }
    tools   = @('*')
})

Write-Host 'Antigravity'
foreach ($path in "$UserHome\.gemini\antigravity\mcp_config.json", "$UserHome\.gemini\config\mcp_config.json") {
    Set-McpServer $path 'mcpServers' ([ordered]@{
        serverUrl = $Endpoint
        headers   = [ordered]@{ $HeaderName = $apiKey }
    })
}

Write-Host 'Codex'
$codexConfig = "$UserHome\.codex\config.toml"
Backup-File $codexConfig
$toml = if (Test-Path $codexConfig) { Get-Content $codexConfig -Raw } else { '' }
$section = @"
[mcp_servers.$ServerName]
enabled = true
url = "$Endpoint"
env_http_headers = { "$HeaderName" = "DEVTO_API_KEY" }
"@
# Replace an existing [mcp_servers.devto] table (up to the next table header) or append a new one.
$pattern = "(?ms)^\[mcp_servers\.$([regex]::Escape($ServerName))\]\s*$.*?(?=^\[|\z)"
if ($toml -match $pattern) {
    $toml = [regex]::Replace($toml, $pattern, "$section`n`n")
} else {
    $toml = $toml.TrimEnd() + "`n`n$section`n"
}
Set-Content -Path $codexConfig -Value $toml -Encoding utf8NoBOM -NoNewline
Write-Host "  updated $codexConfig"

Write-Host ''
Write-Host 'Done. Restart Claude, Codex, the Copilot app and Antigravity so they pick up the new server'
Write-Host 'and the DEVTO_API_KEY environment variable. Open a new terminal before using the CLIs.'
