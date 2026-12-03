# Regenerate the first N test stages with the 20 x 30 size limit (steps 2 and 3).
# - Checks that MapGenerator.cs has the size limit (step 2)
# - Keeps the hand-made stage 1 (map_000001.csv) and map_list.csv, the generator needs them
# - Runs tools\mapgen with MAPGEN_STAGES=N (overwrites maps 2..N and map_list.csv)
# - Checks every generated map fits inside 20 x 30
#
# Usage: powershell -ExecutionPolicy Bypass -File generatefix1203.ps1 [-Stages 10] [-Client D:\test2\testshader\client]
param(
    [int]$Stages = 10,
    [string]$Client = 'D:\test2\testshader\client',
    [string]$Backup = 'D:\test2\testshader\backup_mapdata_20261203'
)
$ErrorActionPreference = 'Stop'

$mapData = Join-Path $Client 'Assets\mumu\Resources\MapData'
$mapsFolder = Join-Path $mapData 'maps'
$generatorSource = Join-Path $Client 'Assets\mumu\Scripts\Data\Generator\MapGenerator.cs'
$mapgenFolder = Join-Path $PSScriptRoot '..\mapgen'
$maxWidth = 20
$maxHeight = 30

# Step 2 check: the size limit must be in the game's generator
if (-not (Select-String -Path $generatorSource -Pattern 'MaxWidth = 20' -Quiet) -or
    -not (Select-String -Path $generatorSource -Pattern 'MaxHeight = 30' -Quiet)) {
    throw "MapGenerator.cs does not have MaxWidth = 20 / MaxHeight = 30. Apply the size limit first."
}

# Inputs the generator needs: hand-made stage 1 and the map list. Restore from the backup if missing.
foreach ($name in @('maps\map_000001.csv', 'map_list.csv')) {
    $target = Join-Path $mapData $name
    if (-not (Test-Path $target)) {
        $source = Join-Path $Backup $name
        if (-not (Test-Path $source)) { throw "Missing $name and no backup at $source" }
        Copy-Item $source $target -Force
        Write-Host "restored $name from backup"
    }
}

# Run the generator with the stage count
$env:MAPGEN_STAGES = "$Stages"
Push-Location $mapgenFolder
try {
    dotnet run -c Release -- $mapData
    if ($LASTEXITCODE -ne 0) { throw "mapgen failed with exit code $LASTEXITCODE" }
}
finally {
    Pop-Location
    Remove-Item Env:MAPGEN_STAGES -ErrorAction SilentlyContinue
}

# Check every generated map against the limit
$failed = @()
$count = 0
foreach ($file in Get-ChildItem $mapsFolder -Filter 'map_*.csv') {
    $count++
    $maxX = 0; $maxY = 0
    foreach ($line in Get-Content $file.FullName | Select-Object -Skip 1) {
        $cols = $line.Split(',')
        if ($cols.Count -lt 2) { continue }
        $x = [int]$cols[0]; $y = [int]$cols[1]
        if ($x -gt $maxX) { $maxX = $x }
        if ($y -gt $maxY) { $maxY = $y }
    }
    $w = $maxX + 1; $h = $maxY + 1
    if ($w -gt $maxWidth -or $h -gt $maxHeight) { $failed += "$($file.Name) ${w}x${h}" }
}

Write-Host "maps written: $count (requested stages: $Stages)"
if ($failed.Count -gt 0) {
    throw "maps over ${maxWidth}x${maxHeight}: " + ($failed -join ', ')
}
Write-Host "OK: all maps fit ${maxWidth}x${maxHeight}"
