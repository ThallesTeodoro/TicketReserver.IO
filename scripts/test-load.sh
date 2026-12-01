#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
BASE_URL="${BASE_URL:-http://localhost:80}"
SCENARIO="${1:-contention}"
VUS="${VUS:-50}"
DURATION="${DURATION:-30s}"

case "${SCENARIO}" in
  contention|thundering-herd)
    SCRIPT_NAME="load-seat-contention.js"
    ;;
  search|catalog|read)
    SCRIPT_NAME="load-catalog-search.js"
    ;;
  *)
    echo "Uso: $0 [contention|search]" >&2
    exit 1
    ;;
esac

SCRIPT_PATH="${ROOT_DIR}/tests/e2e-load/${SCRIPT_NAME}"

echo "=================================================================="
echo " TicketReserver.IO - Load Test (${SCRIPT_NAME})"
echo " Target BASE_URL: ${BASE_URL} | VUS: ${VUS} | DURATION: ${DURATION}"
echo "=================================================================="

if command -v k6 >/dev/null 2>&1; then
  exec k6 run \
    -e "BASE_URL=${BASE_URL}" \
    -e "VUS=${VUS}" \
    -e "DURATION=${DURATION}" \
    "${SCRIPT_PATH}"
else
  exec docker run --rm --network host \
    -v "${ROOT_DIR}/tests/e2e-load:/scripts:ro" \
    -e "BASE_URL=${BASE_URL}" \
    -e "VUS=${VUS}" \
    -e "DURATION=${DURATION}" \
    grafana/k6:latest run "/scripts/${SCRIPT_NAME}"
fi
