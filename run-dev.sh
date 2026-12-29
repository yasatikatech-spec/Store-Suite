#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PIDS=()

cleanup() {
  echo ""
  echo "Stopping StoreSuiteSM dev servers..."
  for pid in "${PIDS[@]:-}"; do
    if kill -0 "$pid" 2>/dev/null; then
      kill "$pid" 2>/dev/null || true
    fi
  done
  wait 2>/dev/null || true
}

trap cleanup INT TERM EXIT

START_API=true
if [[ "${1:-}" == "--no-api" ]]; then
  START_API=false
fi

# Clean up any stale dev processes on ports 5173, 5174, 5275
for port in 5173 5174; do
  stale_pids="$(lsof -ti :"$port" 2>/dev/null || true)"
  if [[ -n "$stale_pids" ]]; then
    echo "Stopping existing process on port $port..."
    echo "$stale_pids" | xargs kill 2>/dev/null || true
    sleep 0.5
  fi
done
if [[ "$START_API" == true ]]; then
  stale_api="$(lsof -ti :5275 2>/dev/null || true)"
  if [[ -n "$stale_api" ]]; then
    echo "Stopping existing API process on port 5275..."
    echo "$stale_api" | xargs kill 2>/dev/null || true
    sleep 0.5
  fi
fi

if [[ "$START_API" == true ]]; then
  echo "Starting StoreSuiteSM.Api on http://localhost:5275 ..."
  dotnet run --project "$ROOT_DIR/src/StoreSuiteSM.Api/StoreSuiteSM.Api.csproj" --launch-profile http &
  PIDS+=($!)
fi

echo "Starting Storefront (React) on http://localhost:5173 ..."
npm --prefix "$ROOT_DIR/apps/storefront" run dev -- --port 5173 --strictPort &
PIDS+=($!)

echo "Starting Admin (React) on http://localhost:5174 ..."
npm --prefix "$ROOT_DIR/apps/admin" run dev &
PIDS+=($!)

echo ""
echo "All services starting:"
if [[ "$START_API" == true ]]; then
  echo "  API:        http://localhost:5275"
fi
echo "  Storefront: http://localhost:5173"
echo "  Admin:      http://localhost:5174"
echo "  SuperAdmin: http://localhost:5174/superadmin"
echo ""
echo "Press Ctrl+C to stop all processes."

wait
