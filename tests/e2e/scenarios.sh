#!/usr/bin/env bash
# End-to-end checks through the Gateway. Requires: curl, python3.
# Usage:
#   TRAVELHUB_E2E_GATEWAY=http://localhost:18088 tests/e2e/scenarios.sh
# Scenario 1: successful reservation + payment -> Confirmed.
# Scenario 2: declined payment (amount ends with .99) -> reservation stays Pending.
set -euo pipefail

GW="${TRAVELHUB_E2E_GATEWAY:-http://localhost:18088}"
PASS="${TRAVELHUB_E2E_PASSWORD:-TravelHub!2026}"
STAMP="$(date +%s)"
AGENT_TENANT="11111111-1111-1111-1111-111111111111"

field() {
  python -c 'import json,sys; print(json.load(sys.stdin)[sys.argv[1]])' "$1"
}

wait_gateway() {
  for _ in $(seq 1 30); do
    if curl -fsS "$GW/health" >/dev/null 2>&1; then
      return 0
    fi
    sleep 2
  done
  echo "Gateway is not ready at $GW/health" >&2
  exit 1
}

wait_gateway

ADMIN="$(curl -fsS -X POST "$GW/identity/token" \
  -d "grant_type=password&username=admin@travelhub.test&password=$PASS" | field access_token)"
AGENT="$(curl -fsS -X POST "$GW/identity/token" \
  -d "grant_type=password&username=agent@travelhub.test&password=$PASS" | field access_token)"

# --- Scenario 1: successful booking and payment ---
GSA_ID="$(curl -fsS -X POST "$GW/api/gsas" \
  -H "Authorization: Bearer $ADMIN" -H "Content-Type: application/json" \
  -d "{\"name\":\"E2E GSA\",\"code\":\"GSA-E2E-$STAMP\"}" | field id)"

TENANT_ID="$(curl -fsS -X POST "$GW/api/gsas/$GSA_ID/tenants" \
  -H "Authorization: Bearer $ADMIN" -H "Content-Type: application/json" \
  -d "{\"code\":\"E2E-$STAMP\",\"name\":\"E2E Travel\",\"contact\":{\"email\":\"ops@example.com\",\"phone\":\"+989121234567\",\"address\":\"Tehran\"}}" \
  | field id)"

curl -fsS -X POST "$GW/api/tenants/$TENANT_ID/activate" \
  -H "Authorization: Bearer $ADMIN" >/dev/null

WALLET_ID="$(curl -fsS -X POST "$GW/api/wallets" \
  -H "Authorization: Bearer $AGENT" -H "Content-Type: application/json" \
  -d "{\"ownerId\":\"$AGENT_TENANT\",\"ownerType\":1,\"currency\":\"USD\"}" | field id)"

curl -fsS -X POST "$GW/api/wallets/$WALLET_ID/deposits" \
  -H "Authorization: Bearer $AGENT" -H "Content-Type: application/json" \
  -H "Idempotency-Key: e2e-deposit-$STAMP" \
  -d "{\"amount\":500,\"currency\":\"USD\",\"reference\":\"BANK-E2E-$STAMP\"}" >/dev/null

RESERVATION_CODE="RUN-E2E-$STAMP"
RES_ID="$(curl -fsS -X POST "$GW/api/reservations" \
  -H "Authorization: Bearer $AGENT" -H "Content-Type: application/json" \
  -d "{\"tenantId\":\"$AGENT_TENANT\",\"code\":\"$RESERVATION_CODE\",\"customerEmail\":\"guest@example.com\",\"items\":[{\"description\":\"Flight\",\"start\":\"2026-05-01T08:00:00Z\",\"end\":\"2026-05-01T10:00:00Z\",\"amount\":100,\"currency\":\"USD\"}]}" \
  | field id)"

PAYMENT_STATUS="$(curl -fsS -X POST "$GW/api/payments" \
  -H "Authorization: Bearer $AGENT" -H "Content-Type: application/json" \
  -H "Idempotency-Key: e2e-payment-$STAMP" \
  -d "{\"tenantId\":\"$AGENT_TENANT\",\"amount\":100,\"currency\":\"USD\",\"reference\":\"$RESERVATION_CODE\"}" \
  | field status)"
[ "$PAYMENT_STATUS" = "Succeeded" ] || { echo "Scenario 1: payment status $PAYMENT_STATUS"; exit 1; }

STATUS="Pending"
for _ in $(seq 1 30); do
  STATUS="$(curl -fsS "$GW/api/reservations/$RES_ID" -H "Authorization: Bearer $AGENT" | field status)"
  [ "$STATUS" = "Confirmed" ] && break
  sleep 1
done
[ "$STATUS" = "Confirmed" ] || { echo "Scenario 1: reservation status $STATUS (expected Confirmed)"; exit 1; }
echo "SCENARIO1_OK"

# --- Scenario 2: declined payment (amount ends with .99) ---
FAILED_CODE="FAIL-E2E-$STAMP"
FAILED_RES_ID="$(curl -fsS -X POST "$GW/api/reservations" \
  -H "Authorization: Bearer $AGENT" -H "Content-Type: application/json" \
  -d "{\"tenantId\":\"$AGENT_TENANT\",\"code\":\"$FAILED_CODE\",\"customerEmail\":\"guest2@example.com\",\"items\":[{\"description\":\"Hotel\",\"start\":\"2026-06-01T08:00:00Z\",\"end\":\"2026-06-03T10:00:00Z\",\"amount\":99.99,\"currency\":\"USD\"}]}" \
  | field id)"

FAILED_PAYMENT_STATUS="$(curl -fsS -X POST "$GW/api/payments" \
  -H "Authorization: Bearer $AGENT" -H "Content-Type: application/json" \
  -H "Idempotency-Key: e2e-payment-fail-$STAMP" \
  -d "{\"tenantId\":\"$AGENT_TENANT\",\"amount\":99.99,\"currency\":\"USD\",\"reference\":\"$FAILED_CODE\"}" \
  | field status)"
[ "$FAILED_PAYMENT_STATUS" = "Failed" ] || { echo "Scenario 2: payment status $FAILED_PAYMENT_STATUS"; exit 1; }

sleep 2
FAILED_STATUS="$(curl -fsS "$GW/api/reservations/$FAILED_RES_ID" -H "Authorization: Bearer $AGENT" | field status)"
[ "$FAILED_STATUS" = "Pending" ] || { echo "Scenario 2: reservation status $FAILED_STATUS (expected Pending)"; exit 1; }
echo "SCENARIO2_OK"
