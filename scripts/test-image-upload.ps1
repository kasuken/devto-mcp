param(
    [Parameter(Mandatory)][string]$Endpoint,
    [string]$ImagePath,
    [switch]$IncludeLargePayloadCheck
)
$ErrorActionPreference = 'Stop'
$headers = @{ Accept = 'application/json, text/event-stream' }
$init = Invoke-WebRequest -Uri $Endpoint -Method Post -ContentType 'application/json' -Headers $headers -Body '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"image-upload-check","version":"1"}}}'
$headers['Mcp-Session-Id'] = $init.Headers['Mcp-Session-Id'][0]

function Invoke-Upload([string]$Filename, [string]$Data) {
    $body = @{jsonrpc='2.0'; id=2; method='tools/call'; params=@{name='upload_image'; arguments=@{filename=$Filename; image_base64=$Data}}} | ConvertTo-Json -Depth 6 -Compress
    $response = Invoke-WebRequest -Uri $Endpoint -Method Post -ContentType 'application/json' -Headers $headers -Body $body -TimeoutSec 60
    $json = if ($response.Content.TrimStart().StartsWith('{')) { $response.Content } else {
        ($response.Content -split "`n" | Where-Object { $_ -like 'data:*' } | ForEach-Object { $_.Substring(5) }) -join "`n"
    }
    $message = $json | ConvertFrom-Json
    if ($message.error) { throw ($message.error | ConvertTo-Json -Compress) }
    return ($message.result.content | Where-Object type -eq 'text' | ForEach-Object text) -join "`n"
}

function Assert-Error([string]$Filename, [string]$Data, [string]$Expected) {
    $actual = Invoke-Upload $Filename $Data
    if ($actual -notlike "Error:*$Expected*") { throw "Expected validation error containing '$Expected'." }
}

Assert-Error 'example.png' 'AA==' 'API key'
$apiKey = $env:DEVTO_API_KEY
if ([string]::IsNullOrWhiteSpace($apiKey)) { $apiKey = [Environment]::GetEnvironmentVariable('DEVTO_API_KEY', 'User') }
if ([string]::IsNullOrWhiteSpace($apiKey)) { throw 'DEVTO_API_KEY is required for authenticated checks.' }
$headers['X-DevTo-Api-Key'] = $apiKey
Assert-Error '../example.png' 'AA==' 'filename'
Assert-Error 'example.svg' 'AA==' 'extensions'
Assert-Error 'example.png' 'not base64!' 'valid base64'
Assert-Error 'example.png' '' 'base64-encoded'
Write-Host 'Passed: 5 upload boundary checks.'
if ($IncludeLargePayloadCheck) {
    # A 14 MB MCP request can be slow through a remote proxy; keep this opt-in.
    Assert-Error 'example.png' ('A' * 13981017) 'at most 10 MiB'
    Write-Host 'Passed: oversized-payload check.'
}

if ($ImagePath) {
    $resolved = (Resolve-Path -LiteralPath $ImagePath).Path
    $result = Invoke-Upload ([IO.Path]::GetFileName($resolved)) ([Convert]::ToBase64String([IO.File]::ReadAllBytes($resolved)))
    if ($result.StartsWith('Error:')) { throw $result }
    $uploaded = $result | ConvertFrom-Json
    if ($uploaded.url -notmatch '^https://') { throw 'Upload did not return an HTTPS URL.' }
    Write-Output $result
}
