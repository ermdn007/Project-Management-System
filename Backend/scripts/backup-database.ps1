# Manual/scheduled backup for the local SQLite database. Once the project is on
# PostgreSQL (see Database:Provider in appsettings), replace the Copy-Item step below
# with `pg_dump` and point $BackupDir at the same rotation logic.
#
# To automate: Windows Task Scheduler -> daily trigger -> action:
#   powershell.exe -NoProfile -File "<path>\backup-database.ps1"

param(
    [string]$DbPath = (Join-Path $PSScriptRoot "..\projetakip.db"),
    [string]$BackupDir = (Join-Path $PSScriptRoot "..\backups"),
    [int]$RetentionDays = 30
)

if (-not (Test-Path $DbPath)) {
    Write-Error "Database file not found at $DbPath"
    exit 1
}

if (-not (Test-Path $BackupDir)) {
    New-Item -ItemType Directory -Path $BackupDir | Out-Null
}

$timestamp = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"
$destination = Join-Path $BackupDir "projetakip_$timestamp.db"
Copy-Item -Path $DbPath -Destination $destination

$cutoff = (Get-Date).AddDays(-$RetentionDays)
Get-ChildItem -Path $BackupDir -Filter "projetakip_*.db" |
    Where-Object { $_.LastWriteTime -lt $cutoff } |
    Remove-Item -Force

Write-Output "Backed up to $destination"
