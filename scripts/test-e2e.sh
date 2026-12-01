#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
BASE_URL="${BASE_URL:-http://localhost:80}"
SCRIPT_NAME="${1:-e2e-saga.js}"
SCRIPT_PATH="${ROOT_DIR}/tests/e2e-load/${SCRIPT_NAME}"

if [[ ! -f "${SCRIPT_PATH}" ]]; then
  echo "Erro: script '${SCRIPT_PATH}' não encontrado." >&2
  exit 1
fi

echo "=================================================================="
echo " TicketReserver.IO - E2E Verification (${SCRIPT_NAME})"
echo " Target BASE_URL: ${BASE_URL}"
echo "=================================================================="

if command -v k6 >/dev/null 2>&1; then
  exec k6 run \
    -e "BASE_URL=${BASE_URL}" \
    -e "CDC_POLL_MAX_ATTEMPTS=${CDC_POLL_MAX_ATTEMPTS:-20}" \
    -e "SAGA_POLL_MAX_ATTEMPTS=${SAGA_POLL_MAX_ATTEMPTS:-15}" \
    "${SCRIPT_PATH}"
else
  exec docker run --rm --network host \
    -v "${ROOT_DIR}/tests/e2e-load:/scripts:ro" \
    -e "BASE_URL=${BASE_URL}" \
    -e "CDC_POLL_MAX_ATTEMPTS=${CDC_POLL_MAX_ATTEMPTS:-20}" \
    -e "SAGA_POLL_MAX_ATTEMPTS=${SAGA_POLL_MAX_ATTEMPTS:-15}" \
    grafana/k6:latest run "/scripts/${SCRIPT_NAME}"
fi
