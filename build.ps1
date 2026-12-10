# Сборка KeyMixer.
#
# ВАЖНО: проект лежит на диске G: (Google Drive). На файловых системах
# Google Drive нельзя создавать отображённые в память файлы (memory-mapped
# files), а задача MSBuild CreateAppHost именно это делает при создании .exe.
# Поэтому сборка выполняется с промежуточным и конечным каталогами на локальном
# диске, а готовый результат копируется обратно в проект.

$ErrorActionPreference = "Stop"

$project = Join-Path $PSScriptRoot "src\KeyMixer\KeyMixer.csproj"
$localObj = (Join-Path $env:TEMP "KeyMixerObj") + "\"
$localOut = Join-Path $env:TEMP "KeyMixerOut"
$finalOut = Join-Path $PSScriptRoot "src\KeyMixer\bin\Release\net8.0-windows"

Write-Host "Сборка $project ..." -ForegroundColor Cyan

dotnet build $project -c Release --nologo `
    "-p:BaseIntermediateOutputPath=$localObj" `
    "-o=$localOut"

if ($LASTEXITCODE -ne 0) {
    Write-Host "Ошибка сборки." -ForegroundColor Red
    exit 1
}

New-Item -ItemType Directory -Force -Path $finalOut | Out-Null
Copy-Item (Join-Path $localOut "*") $finalOut -Force

Write-Host ""
Write-Host "Готово. Исполняемый файл:" -ForegroundColor Green
Write-Host "  $finalOut\KeyMixer.exe" -ForegroundColor Green