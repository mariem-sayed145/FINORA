#!/usr/bin/env bash
# Container health probe for the FINORA API.
# Asks Kestrel for /health/live over plain HTTP. /health/live touches nothing but
# the web server, so a slow database does not mark the API container unhealthy.
# Uses bash's /dev/tcp because the .NET runtime image has neither curl nor wget.
set -u

host=127.0.0.1
port="${PORT:-8080}"
status_line=""

# A failing `exec` redirection ends a non-interactive bash, so the connect is
# attempted in a subshell whose exit code is what we test.
if ! (exec 3<>"/dev/tcp/${host}/${port}") 2>/dev/null; then
  echo "unhealthy: cannot connect to ${host}:${port}"
  exit 1
fi

{
  printf 'GET /health/live HTTP/1.1\r\nHost: %s\r\nConnection: close\r\n\r\n' "${host}" >&3
  IFS= read -r -t 5 -u 3 status_line
} 3<>"/dev/tcp/${host}/${port}" || { echo "unhealthy: no response from ${host}:${port}"; exit 1; }

case "${status_line}" in
  *" 200"*) exit 0 ;;
  *) echo "unhealthy: ${status_line:-empty response}"; exit 1 ;;
esac
