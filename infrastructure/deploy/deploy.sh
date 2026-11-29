#!/usr/bin/env bash
# Build and (re)start the SmartLiving stack on the shared VPS. Run as user "smartliving" from /opt/smartliving/deploy.
# Safe for the CRM on the same host: only touches compose project "smartliving" (containers sl-*), never crm-*,
# never ports 80/443, never "docker system prune", never restarts the Docker daemon.
set -euo pipefail
cd "$(dirname "$0")"
ROOT=/opt/smartliving
COMPOSE=(docker compose -p smartliving --env-file "$ROOT/.env" -f docker-compose.prod.yml)

[[ -f "$ROOT/.env" ]] || { echo "Missing $ROOT/.env (copy .env.production.example)"; exit 1; }
grep -qE '^\s*-\s*"?(0\.0\.0\.0:)?(80|443):' docker-compose.prod.yml && { echo "Refusing: ports 80/443 belong to the CRM"; exit 1; }

# TLS: self-signed until a real certificate is placed in $ROOT/certs (fullchain.pem + privkey.pem).
mkdir -p "$ROOT/certs"
if [[ ! -s "$ROOT/certs/fullchain.pem" ]]; then
  openssl req -x509 -nodes -newkey rsa:2048 -days 825 -subj "/CN=smartlivinghome.online" \
    -addext "subjectAltName=DNS:smartlivinghome.online,DNS:www.smartlivinghome.online" \
    -keyout "$ROOT/certs/privkey.pem" -out "$ROOT/certs/fullchain.pem"
  chmod 640 "$ROOT/certs/privkey.pem"
fi

# Build one image at a time so the build never competes with the CRM for every CPU.
# ./deploy.sh --no-build   only re-applies compose/config changes without rebuilding images.
if [[ "${1:-}" != "--no-build" ]]; then
  COMPOSE_PARALLEL_LIMIT=1 nice -n 10 "${COMPOSE[@]}" build ${1:-}
fi
"${COMPOSE[@]}" up -d --remove-orphans

# CRM guard: the host runs vm.overcommit_memory=2, so SmartLiving must never eat the shared commit budget.
for i in $(seq 1 12); do
  limit=$(awk '/CommitLimit/{print $2}' /proc/meminfo); used=$(awk '/Committed_AS/{print $2}' /proc/meminfo)
  if (( used * 100 > limit * 75 )); then
    echo "Committed_AS ${used}kB > 75% of CommitLimit ${limit}kB: stopping SmartLiving to protect the CRM."
    touch "$ROOT/monitor.off"   # keep monitor.sh from starting the stack again
    "${COMPOSE[@]}" stop; exit 1
  fi
  sleep 5
done
echo "Commit OK: $(awk '/Committed_AS/{u=$2} /CommitLimit/{l=$2} END{printf "%.0f%% of limit", u*100/l}' /proc/meminfo)"
"${COMPOSE[@]}" ps

echo "Waiting for the API (migrations + seed can take a minute)..."
for i in $(seq 1 60); do
  if curl -fsS -o /dev/null http://127.0.0.1:8090/api/v1/health 2>/dev/null || \
     docker logs sl-core-api 2>&1 | grep -q "Application started"; then
    echo "API is up."; break
  fi
  sleep 5
done
echo "Waiting for every container to report healthy..."
for i in $(seq 1 36); do
  pending=""
  for c in sl-sqlserver sl-redis sl-ai sl-core-api sl-gateway sl-web; do
    [[ $(docker inspect -f '{{if .State.Health}}{{.State.Health.Status}}{{end}}' "$c" 2>/dev/null) == healthy ]] || pending+="$c "
  done
  [[ -z "$pending" ]] && break
  sleep 5
done
if [[ -z "$pending" ]]; then rm -f "$ROOT/monitor.off"; echo "All containers healthy."; else echo "NOT healthy yet: $pending"; fi
curl -s -o /dev/null -w "web http :8090 -> %{http_code}\n" http://127.0.0.1:8090/
curl -sk -o /dev/null -w "web https :8443 -> %{http_code}\n" https://127.0.0.1:8443/
