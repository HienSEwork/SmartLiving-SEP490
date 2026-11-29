#!/usr/bin/env bash
# Daily backup of SmartLiving only (cron of user smartliving). Keeps the last 7 of each in /opt/smartliving/backups:
#   SmartLiving_*.bak  SQL Server database (verified)   files_*.tar.gz  uploaded files   env_*  production settings
set -euo pipefail
umask 077
ROOT=/opt/smartliving
DEST=$ROOT/backups
KEEP=7
P=$(grep '^SQL_SA_PASSWORD=' "$ROOT/.env" | cut -d= -f2-)
STAMP=$(date +%Y%m%d_%H%M%S)
NAME="SmartLiving_$STAMP.bak"
mkdir -p "$DEST"

sql() { docker exec sl-sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$P" -b -Q "$1"; }
docker exec sl-sqlserver mkdir -p /var/opt/mssql/backup
out=$(sql "BACKUP DATABASE [SmartLiving] TO DISK = N'/var/opt/mssql/backup/$NAME' WITH INIT, CHECKSUM") || { echo "$out"; exit 1; }
out=$(sql "RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/$NAME' WITH CHECKSUM") || { echo "$out"; exit 1; }
docker cp "sl-sqlserver:/var/opt/mssql/backup/$NAME" "$DEST/$NAME"
docker exec sl-sqlserver rm -f "/var/opt/mssql/backup/$NAME"

FILES="files_$STAMP.tar.gz"
docker exec sl-core-api tar -czf - -C /app storage > "$DEST/$FILES"
count=$(tar -tzf "$DEST/$FILES" | grep -vc '/$')

cp "$ROOT/.env" "$DEST/env_$STAMP"
chmod 600 "$DEST/$NAME" "$DEST/$FILES" "$DEST/env_$STAMP"
for pattern in 'SmartLiving_*.bak' 'files_*.tar.gz' 'env_*'; do
  ls -1t "$DEST"/$pattern 2>/dev/null | tail -n +$((KEEP + 1)) | xargs -r rm -f
done
echo "$(date -Is) backup ok: $NAME ($(du -h "$DEST/$NAME" | cut -f1), verified), $FILES ($count files), env_$STAMP"
