#!/usr/bin/env bash
# Health monitor (cron of user smartliving, every 5 minutes). Looks at SmartLiving only.
# Restarts an unhealthy or stopped sl-* container, unless /opt/smartliving/monitor.off exists or the shared
# commit budget is high (the host is shared: never add load when memory is tight). Log: logs/monitor.log
set -uo pipefail
ROOT=/opt/smartliving
LOG=$ROOT/logs/monitor.log
mkdir -p "$ROOT/logs"
problems=()
commit=$(awk '/Committed_AS/{u=$2} /CommitLimit/{l=$2} END{printf "%d", u*100/l}' /proc/meminfo)
disk=$(df --output=pcent / | tail -1 | tr -dc '0-9')
heal=1
[[ -e $ROOT/monitor.off ]] && heal=0
(( commit >= 75 )) && { heal=0; problems+=("commit=${commit}%"); }
(( disk >= 85 )) && problems+=("disk=${disk}%")

for c in sl-sqlserver sl-redis sl-ai sl-core-api sl-gateway sl-web; do
  read -r status health < <(docker inspect -f '{{.State.Status}} {{if .State.Health}}{{.State.Health.Status}}{{else}}none{{end}}' "$c" 2>/dev/null || echo "missing none")
  if [[ $status != running || $health == unhealthy ]]; then
    problems+=("$c=$status/$health")
    if (( heal )) && [[ $status != missing ]]; then
      if docker restart "$c" >/dev/null 2>&1; then problems+=("restarted:$c"); else problems+=("restart-failed:$c"); fi
    fi
  fi
done

web=$(curl -ks -o /dev/null -w '%{http_code}' --max-time 10 https://127.0.0.1:8443/)
api=$(curl -ks -o /dev/null -w '%{http_code}' --max-time 10 https://127.0.0.1:8443/api/v1/auth/me)
[[ $web == 200 ]] || problems+=("web=$web")
[[ $api == 401 ]] || problems+=("api=$api")          # 401 = gateway and API answered an anonymous call
newest=$(find "$ROOT/backups" -name 'SmartLiving_*.bak' -mmin -1560 | head -1)
[[ -n $newest ]] || problems+=("no-backup-26h")

if (( ${#problems[@]} )); then line="PROBLEM ${problems[*]}"; else line="OK"; fi
echo "$(date -Is) $line commit=${commit}% disk=${disk}% web=$web api=$api" >> "$LOG"
if (( $(stat -c %s "$LOG") > 5000000 )); then tail -n 20000 "$LOG" > "$LOG.tmp" && mv "$LOG.tmp" "$LOG"; fi
(( ${#problems[@]} == 0 ))
