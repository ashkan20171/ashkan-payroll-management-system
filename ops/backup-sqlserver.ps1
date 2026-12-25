param(
  [Parameter(Mandatory=$true)][string]$Server,
  [Parameter(Mandatory=$true)][string]$Database,
  [Parameter(Mandatory=$true)][string]$BackupDirectory,
  [string]$SqlUser = "",
  [string]$SqlPassword = ""
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $BackupDirectory | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$file = Join-Path $BackupDirectory "$Database-$stamp.bak"
$query = "BACKUP DATABASE [$Database] TO DISK = N'$($file.Replace("'","''"))' WITH COPY_ONLY, COMPRESSION, CHECKSUM, INIT; RESTORE VERIFYONLY FROM DISK = N'$($file.Replace("'","''"))' WITH CHECKSUM;"
if ($SqlUser) {
  if (-not $SqlPassword) { throw 'SqlPassword is required when SqlUser is provided.' }
  & sqlcmd -S $Server -U $SqlUser -P $SqlPassword -b -Q $query
} else {
  & sqlcmd -S $Server -E -b -Q $query
}
if ($LASTEXITCODE -ne 0) { throw "SQL backup/verification failed with exit code $LASTEXITCODE" }
Write-Output "Backup verified: $file"
