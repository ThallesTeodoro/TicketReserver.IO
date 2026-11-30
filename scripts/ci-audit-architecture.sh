#!/usr/bin/env bash
set -euo pipefail

# ==============================================================================
# TicketReserver.IO - CI Architectural Governance & Formatting Audit
# Enforces zero prohibited dependencies (MediatR/AutoMapper) and clean format
# ==============================================================================

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$PROJECT_ROOT"

echo "================================================================="
echo " TicketReserver.IO - Architecture & Governance Audit"
echo "================================================================="

EXIT_CODE=0

# 1. Prohibited Package Check (MediatR & AutoMapper)
echo "[*] Auditing components for prohibited libraries (MediatR, AutoMapper)..."
FORBIDDEN_MATCHES=$(grep -rnE "PackageReference.*(MediatR|AutoMapper)" components/ || true)

if [ -n "$FORBIDDEN_MATCHES" ]; then
  echo "[FAIL] Prohibited packages found in components/:"
  echo "$FORBIDDEN_MATCHES"
  echo "Per PROJECT.md, MediatR and AutoMapper are strictly prohibited. Use CQRS Lite and explicit extension methods."
  EXIT_CODE=1
else
  echo "[OK] No prohibited packages detected in components/."
fi

# 2. C# Code Formatting Check
echo "[*] Checking C# code formatting (dotnet format --verify-no-changes)..."
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

# Check each solution formatting
for sln in $(find components -name "*.sln"); do
  echo "  -> Verifying formatting in ${sln}..."
  if ! dotnet format "$sln" --verify-no-changes --verbosity quiet; then
    echo "[FAIL] Code formatting violations detected in ${sln}."
    EXIT_CODE=1
  fi
done

if [ "$EXIT_CODE" -eq 0 ]; then
  echo "[OK] All components comply with C# formatting rules."
fi

# 3. OpenSpec Validation
if command -v openspec >/dev/null 2>&1; then
  echo "[*] Validating OpenSpec specifications and changes..."
  if ! openspec doctor; then
    echo "[FAIL] OpenSpec doctor reported issues."
    EXIT_CODE=1
  else
    echo "[OK] OpenSpec doctor clean."
  fi
fi

if [ "$EXIT_CODE" -ne 0 ]; then
  echo "================================================================="
  echo "[ERROR] Architectural governance checks failed."
  echo "================================================================="
  exit 1
fi

echo "================================================================="
echo "[SUCCESS] All architectural governance checks passed cleanly."
echo "================================================================="
exit 0
