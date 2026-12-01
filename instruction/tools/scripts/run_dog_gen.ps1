# 32x32 の犬の絵（横向き）→ %TEMP%\mumu_gen\dog\dog_32.png、プレビュー dog_preview.png
# 使い方: powershell -ExecutionPolicy Bypass -File run_dog_gen.ps1 [-NoInstall]
param(
    [switch]$NoInstall,
    [string]$Project = 'D:\exampleURPPipeline\client'
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'SpriteMeta.ps1')

Add-Type -Path (Join-Path $PSScriptRoot '..\art\DogGen.cs') -ReferencedAssemblies System.Drawing
$out = Join-Path $env:TEMP 'mumu_gen\dog'
New-Item -ItemType Directory -Force $out | Out-Null
[DogGen]::Run($out) | Out-Null
if ($NoInstall) { Write-Host "done (not installed): $out"; return }

$target = Join-Path $Project 'Assets\mumu\Resources\Sprites\Common\dog.png'
Copy-Item "$out\dog_32.png" $target -Force
Write-SingleMeta $target
Write-Host "done."
