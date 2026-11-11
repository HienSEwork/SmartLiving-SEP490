$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

if (-not (Test-Path ".env.local") -and -not $env:GEMINI_API_KEY) {
    Write-Host "No AI_System\.env.local found: diagnosis will use the fallback guidance (no Gemini)." -ForegroundColor Yellow
}

$python = Join-Path $PSScriptRoot ".venv\Scripts\python.exe"
if (-not (Test-Path $python)) {
    Write-Host "Creating .venv ..."
    if (Get-Command py -ErrorAction SilentlyContinue) { & py -3 -m venv .venv }
    elseif (Get-Command python -ErrorAction SilentlyContinue) { & python -m venv .venv }
    else {
        Write-Host "Python 3.12+ is not installed. Get it from https://www.python.org/downloads/ (tick 'Add python.exe to PATH')." -ForegroundColor Red
        exit 1
    }
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$stamp = ".venv\requirements.sha"
$hash = (Get-FileHash "requirements.txt").Hash
if (-not (Test-Path $stamp) -or (Get-Content $stamp) -ne $hash) {
    Write-Host "Installing packages ..."
    & $python -m pip install --disable-pip-version-check -q -r requirements.txt
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Set-Content $stamp $hash
}

Write-Host "SmartLiving AI on http://localhost:8000 (check http://localhost:8000/health). Press Ctrl+C to stop." -ForegroundColor Green
& $python -m uvicorn app.main:app --host 127.0.0.1 --port 8000
