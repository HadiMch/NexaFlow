param(
    [Parameter(Mandatory)]
    [string]$StoragePath,

    [Parameter(Mandatory)]
    [string]$DatabaseName,

    [string]$DatabaseHost = "localhost",

    [int]$DatabasePort = 5432,

    [Parameter(Mandatory)]
    [string]$DatabaseUser,

    [switch]$Quarantine,

    [switch]$AllPhotoWritersStopped
)

$ErrorActionPreference = "Stop"

if ($Quarantine -and -not $AllPhotoWritersStopped) {
    throw "Stop all API instances and photo writers before quarantine."
}

$psql = Get-Command psql -ErrorAction Stop

if (-not (Test-Path -LiteralPath $StoragePath -PathType Container)) {
    throw "Profile photo storage directory does not exist."
}

$root = Get-Item -LiteralPath $StoragePath

if ($root.Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw "Storage root must not be a symbolic link."
}

$sql = @"
SELECT replace("ProfilePhotoId"::text, '-', '')
FROM "AspNetUsers"
WHERE "ProfilePhotoId" IS NOT NULL;
"@

$rows = & $psql.Source `
    -X -q -A -t `
    -v ON_ERROR_STOP=1 `
    -h $DatabaseHost `
    -p $DatabasePort `
    -U $DatabaseUser `
    -d $DatabaseName `
    -c $sql

if ($LASTEXITCODE -ne 0) {
    throw "Database reference query failed. No files were moved."
}

$referenced = [System.Collections.Generic.HashSet[string]]::new(
    [System.StringComparer]::OrdinalIgnoreCase
)

foreach ($row in $rows) {
    $value = "$row".Trim()

    if (-not $value) {
        continue
    }

    if ($value -notmatch '^[0-9a-fA-F]{32}$') {
        throw "Unexpected database reference format."
    }

    [void]$referenced.Add($value)
}

$cutoff = [DateTime]::UtcNow.AddHours(-48)

$candidates = @(
    Get-ChildItem -LiteralPath $root.FullName -File -Force |
        Where-Object {
            $_.Name -match '^[0-9a-fA-F]{32}\.jpg$' -and
            -not ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -and
            $_.LastWriteTimeUtc -lt $cutoff -and
            -not $referenced.Contains($_.BaseName)
        }
)

Write-Host "Referenced photos: $($referenced.Count)"
Write-Host "Orphan candidates: $($candidates.Count)"

$candidates |
    Select-Object Name, Length, LastWriteTimeUtc |
    Format-Table -AutoSize

if (-not $Quarantine) {
    Write-Host "Report only. No files were modified."
    return
}

if ($candidates.Count -eq 0) {
    return
}

$confirmation = Read-Host "Confirm database/storage pairing and stopped writers by typing QUARANTINE"

if ($confirmation -cne "QUARANTINE") {
    throw "Operation cancelled."
}

$destination = Join-Path $root.FullName (
    "quarantine-" + [Guid]::NewGuid().ToString("N")
)

New-Item -ItemType Directory -Path $destination |
    Out-Null

foreach ($candidate in $candidates) {
    Move-Item -LiteralPath $candidate.FullName `
        -Destination $destination
}

Write-Host "Quarantined $($candidates.Count) files."
Write-Host "No files were permanently deleted."
