param(
  [Parameter(Mandatory=$true)][string]$Server,
  [Parameter(Mandatory=$true)][string]$BackupFile,
  [Parameter(Mandatory=$true)][string]$TestDatabase,
  [string]$SqlUser = "",
  [string]$SqlPassword = ""
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $BackupFile)) { throw "Backup file not found: $BackupFile" }
$escaped = $BackupFile.Replace("'", "''")
$query = "RESTORE VERIFYONLY FROM DISK = N'$escaped' WITH CHECKSUM; RESTORE DATABASE [$TestDatabase] FROM DISK = N'$escaped' WITH REPLACE, RECOVERY; DBCC CHECKDB ([$TestDatabase]) WITH NO_INFOMSGS;"
if ($SqlUser) { & sqlcmd -S $Server -U $SqlUser -P $SqlPassword -b -Q $query }
else { & sqlcmd -S $Server -E -b -Q $query }
if ($LASTEXITCODE -ne 0) { throw "Restore validation failed with exit code $LASTEXITCODE" }
Write-Output "Restore and DBCC CHECKDB completed for $TestDatabase. Remove the test database after review."
