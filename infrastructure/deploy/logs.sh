#!/usr/bin/env bash
# One view of every SmartLiving log.   ./logs.sh [since, default 1h] [pattern]
# examples:  ./logs.sh 24h 'fail|error'     ./logs.sh 10m
cd "$(dirname "$0")"
docker compose -p smartliving --env-file /opt/smartliving/.env -f docker-compose.prod.yml logs --no-color -t --since "${1:-1h}" \
  | { if [[ -n "${2:-}" ]]; then grep -i -E "$2"; else cat; fi; }
echo "--- monitor (last 5)"; tail -n 5 /opt/smartliving/logs/monitor.log 2>/dev/null
