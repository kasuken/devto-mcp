#!/usr/bin/env bash
# Smoke-tests a deployed devto-mcp endpoint: MCP handshake, tool listing and one public tool call.
# Usage: scripts/smoke-test.sh https://<app>.azurewebsites.net/runtime/webhooks/mcp [expected-tool-count]
set -euo pipefail

URL="${1:?usage: smoke-test.sh <mcp-endpoint-url> [expected-tool-count]}"
EXPECTED_TOOLS="${2:-17}"
HEADERS_FILE="$(mktemp)"
trap 'rm -f "$HEADERS_FILE"' EXIT

post() {
  curl -sS --max-time 60 \
    -H 'Content-Type: application/json' \
    -H 'Accept: application/json, text/event-stream' \
    ${SESSION_ID:+-H "Mcp-Session-Id: $SESSION_ID"} \
    "$@" "$URL"
}

# A freshly deployed Flex app can need a minute before the MCP endpoint answers.
INIT='{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"smoke-test","version":"1"}}}'
status=""
for attempt in $(seq 1 12); do
  status=$(post -D "$HEADERS_FILE" -o /dev/null -w '%{http_code}' -d "$INIT" || true)
  [ "$status" = "200" ] && break
  echo "initialize returned '$status' (attempt $attempt), retrying in 10s..."
  sleep 10
done
[ "$status" = "200" ] || { echo "MCP initialize failed with status $status"; exit 1; }

SESSION_ID=$(grep -i '^mcp-session-id:' "$HEADERS_FILE" | awk '{print $2}' | tr -d '\r')
[ -n "$SESSION_ID" ] || { echo "No Mcp-Session-Id header in initialize response"; exit 1; }

post -o /dev/null -d '{"jsonrpc":"2.0","method":"notifications/initialized"}'

tools=$(post -d '{"jsonrpc":"2.0","id":2,"method":"tools/list"}' | grep -o '"name":"[a-z_]*"' | wc -l | tr -d ' ')
echo "tools/list returned $tools tools"
[ "$tools" -ge "$EXPECTED_TOOLS" ] || { echo "Expected at least $EXPECTED_TOOLS tools"; exit 1; }

result=$(post -d '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"list_tags","arguments":{"per_page":1}}}')
if echo "$result" | grep -q '"isError":true\|Error: dev.to returned'; then
  echo "list_tags failed: $result"
  exit 1
fi
echo "$result" | grep -q 'name' || { echo "list_tags returned no data: $result"; exit 1; }

echo "Smoke test passed for $URL"
