#!/bin/sh
set -e

export ASPNETCORE_HTTP_PORTS="${PORT:-8080}"

case "${MODO:-todo}" in
  api)
    cd /app/api && exec dotnet Huellitas.Web.Api.dll
    ;;
  worker)
    cd /app/worker && exec dotnet Huellitas.Web.Worker.dll
    ;;
  todo)
    (cd /app/worker && dotnet Huellitas.Web.Worker.dll) &
    cd /app/api && exec dotnet Huellitas.Web.Api.dll
    ;;
  *)
    echo "MODO desconocido: '$MODO'. Valores posibles: api, worker o todo." >&2
    exit 1
    ;;
esac
