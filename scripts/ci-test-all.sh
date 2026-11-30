#!/usr/bin/env bash
set -euo pipefail

# ==============================================================================
# TicketReserver.IO - CI Test Runner & Coverage Collector
# Runs unit tests for all 11 solutions and collects OpenCover coverage reports
# ==============================================================================

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$PROJECT_ROOT"

RESULTS_DIR="${1:-$PROJECT_ROOT/TestResults}"
rm -rf "$RESULTS_DIR"
mkdir -p "$RESULTS_DIR"

export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

echo "================================================================="
echo " TicketReserver.IO - Multi-Solution Test Runner"
echo " Results directory: ${RESULTS_DIR}"
echo "================================================================="

TOTAL_FAILURES=0

SOLUTIONS=$(find components -name "*.sln" | sort)

for sln in $SOLUTIONS; do
  SLN_NAME=$(basename "$sln" .sln)
  echo "[*] Testing solution: ${SLN_NAME}..."
  
  TARGET_OUT="$RESULTS_DIR/$SLN_NAME"
  mkdir -p "$TARGET_OUT"
  
  if ! dotnet test "$sln" \
    --nologo \
    -v q \
    --collect:"XPlat Code Coverage;Format=opencover" \
    --results-directory "$TARGET_OUT"; then
    echo "[FAIL] Tests failed in ${SLN_NAME}!"
    TOTAL_FAILURES=$((TOTAL_FAILURES + 1))
  else
    echo "[OK] ${SLN_NAME} passed successfully."
  fi
done

echo ""
echo "================================================================="
if [ "$TOTAL_FAILURES" -gt 0 ]; then
  echo "[ERROR] ${TOTAL_FAILURES} solution(s) had test failures."
  echo "================================================================="
  exit 1
fi

COVERAGE_COUNT=$(find "$RESULTS_DIR" -name "coverage.opencover.xml" | wc -l)
echo "[SUCCESS] All unit tests passed across all solutions."
echo " Collected ${COVERAGE_COUNT} OpenCover coverage reports in ${RESULTS_DIR}."
echo "================================================================="
exit 0
