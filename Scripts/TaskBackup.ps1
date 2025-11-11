[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$TaskName,

    [string]$Description = "",

    [string]$SourcePath = "",

    [string]$BackupDirectory = "",

    [string[]]$Exclude = @(".git", ".vs", "bin", "obj", "Backups", "packages", "n8n", "logs")
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Resolve-FullPath {
    param([string]$Path)

    if ([string]::IsNullOrWhiteSpace($Path)) {
        throw "A valid path is required."
    }

    return (Resolve-Path -LiteralPath $Path).Path
}

function Initialize-LogFile {
    param([string]$LogFilePath)

    if (-not (Test-Path -LiteralPath $LogFilePath)) {
        $header = @(
            "Task Backup Log",
            "================",
            "Use .\Scripts\TaskBackup.ps1 -TaskName ""Task name"" -Description ""What changed"".",
            "Each entry keeps the archive path so you can restore any task snapshot.",
            ""
        )

        Set-Content -LiteralPath $LogFilePath -Value $header -Encoding ASCII
    }
}

function Get-NextEntryNumber {
    param([string]$LogFilePath)

    $lines = Get-Content -LiteralPath $LogFilePath -ErrorAction SilentlyContinue
    $next = 1

    foreach ($line in $lines) {
        if ($line -match '^\[(\d+)\]') {
            $next = [int]$matches[1] + 1
        }
    }

    return $next
}

function Get-GitHead {
    param([string]$RepoPath)

    try {
        $git = (Get-Command git -ErrorAction Stop).Source
        $hash = & $git -C $RepoPath rev-parse HEAD 2>$null
        if (($LASTEXITCODE -eq 0) -and (-not [string]::IsNullOrWhiteSpace($hash))) {
            return $hash.Trim()
        }
    }
    catch {
        return $null
    }

    return $null
}

if ([string]::IsNullOrWhiteSpace($SourcePath)) {
    $SourcePath = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
}
else {
    $SourcePath = Resolve-FullPath $SourcePath
}

if ([string]::IsNullOrWhiteSpace($BackupDirectory)) {
    $BackupDirectory = Join-Path $SourcePath "Backups"
}
elseif (-not [System.IO.Path]::IsPathRooted($BackupDirectory)) {
    $BackupDirectory = Join-Path $SourcePath $BackupDirectory
}

if (-not (Test-Path -LiteralPath $BackupDirectory)) {
    New-Item -ItemType Directory -Path $BackupDirectory | Out-Null
}

$BackupDirectory = Resolve-FullPath $BackupDirectory

$logPath = Join-Path $SourcePath "task_backup_log.txt"
Initialize-LogFile -LogFilePath $logPath

$timestamp = Get-Date
$timestampLabel = $timestamp.ToString("yyyy-MM-dd HH:mm:ss")
$fileTimestamp = $timestamp.ToString("yyyyMMdd_HHmmss")

$sanitizedTaskName = $TaskName -replace '[^A-Za-z0-9_-]', "-"
$sanitizedTaskName = $sanitizedTaskName.Trim("-")
if ([string]::IsNullOrWhiteSpace($sanitizedTaskName)) {
    $sanitizedTaskName = "task"
}

$archiveName = "{0}_{1}.zip" -f $fileTimestamp, $sanitizedTaskName
$archivePath = Join-Path $BackupDirectory $archiveName

$exclusions = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
foreach ($item in $Exclude) {
    if (-not [string]::IsNullOrWhiteSpace($item)) {
        $null = $exclusions.Add($item.Trim([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar))
    }
}

$itemsToCompress = @()
foreach ($child in (Get-ChildItem -LiteralPath $SourcePath -Force)) {
    if ($exclusions.Contains($child.Name)) {
        continue
    }

    $itemsToCompress += $child.FullName
}

if ($itemsToCompress.Count -eq 0) {
    throw "No files found to back up."
}

if (Test-Path -LiteralPath $archivePath) {
    Remove-Item -LiteralPath $archivePath -Force
}

Compress-Archive -Path $itemsToCompress -DestinationPath $archivePath -CompressionLevel Optimal

$relativeArchivePath = $archivePath
if ($relativeArchivePath.StartsWith($SourcePath, [System.StringComparison]::OrdinalIgnoreCase)) {
    $relativeArchivePath = $relativeArchivePath.Substring($SourcePath.Length).TrimStart("\", "/")
}

$gitHead = Get-GitHead -RepoPath $SourcePath
$entryNumber = Get-NextEntryNumber -LogFilePath $logPath
$cleanDescription = ($Description -replace '\r?\n', ' ').Trim()

$gitHeadValue = if (-not [string]::IsNullOrWhiteSpace($gitHead)) { $gitHead } else { "Not available" }
$noteValue = if ([string]::IsNullOrWhiteSpace($cleanDescription)) { "n/a" } else { $cleanDescription }

$entry = @(
    "",
    ("[{0}] {1} - {2}" -f $entryNumber, $timestampLabel, $TaskName),
    ("- Archive: {0}" -f $relativeArchivePath),
    ("- Git HEAD: {0}" -f $gitHeadValue),
    ("- Note: {0}" -f $noteValue)
)

Add-Content -LiteralPath $logPath -Value $entry -Encoding ASCII

Write-Host "Backup created: $relativeArchivePath" -ForegroundColor Green
Write-Host "Log updated: $logPath" -ForegroundColor Green
