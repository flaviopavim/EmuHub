<#
  Gera dist\EmuHub-Setup.exe (instalador) e dist\EmuHub.exe (versão portátil).
  Uso:  powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
  O app é publicado autossuficiente (não precisa instalar o .NET) em um único .exe.
#>
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$dist = Join-Path $root "dist"
$pub  = Join-Path $dist "publish"

Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $pub | Out-Null

dotnet publish "$root\EmuHub\EmuHub.csproj" -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o $pub
if ($LASTEXITCODE -ne 0) { throw "dotnet publish falhou" }

$exe = Join-Path $pub "EmuHub.exe"
Copy-Item $exe (Join-Path $dist "EmuHub.exe")

# Instalador = o próprio exe + rodapé de 24 bytes (tamanho original em int64 + assinatura de 16 bytes)
$setup = Join-Path $dist "EmuHub-Setup.exe"
Copy-Item $exe $setup
$len = (Get-Item $exe).Length
$fs = [System.IO.File]::Open($setup, [System.IO.FileMode]::Append)
try {
  $fs.Write([BitConverter]::GetBytes([int64]$len), 0, 8)
  $magic = [System.Text.Encoding]::ASCII.GetBytes("EMUHUB-SETUP-V1`0")
  $fs.Write($magic, 0, 16)
} finally { $fs.Dispose() }

Remove-Item $pub -Recurse -Force
Get-ChildItem $dist | Select-Object Name, @{n="MB";e={[math]::Round($_.Length/1MB,1)}} | Format-Table -AutoSize
