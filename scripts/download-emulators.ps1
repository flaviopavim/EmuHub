# Baixa emuladores open source (releases oficiais do GitHub) para ~\EmuHub\emulators\<nome>
$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'
$root = Join-Path $env:USERPROFILE 'EmuHub\emulators'
$tmp  = Join-Path $env:TEMP 'emuhub-dl'
New-Item -ItemType Directory -Force $root, $tmp | Out-Null

# nome, repo, regex do asset (primeiro que casar, excluindo pdb/symbols/arm/linux)
$items = @(
  @{n='Mesen2';   r='SourMesen/Mesen2';        p='Windows.*\.zip$'},
  @{n='bsnes';    r='bsnes-emu/bsnes';         p='windows\.zip$'},
  @{n='RMG';      r='Rosalie241/RMG';          p='Portable-Windows64.*\.zip$'},
  @{n='melonDS';  r='melonDS-emu/melonDS';     p='windows-x86_64\.zip$'},
  @{n='Cemu';     r='cemu-project/Cemu';       p='windows-x64\.zip$'},
  @{n='Azahar';   r='azahar-emu/azahar';       p='windows.*(msvc|x86_64).*\.(zip|7z)$'},
  @{n='PCSX2';    r='PCSX2/pcsx2';             p='windows-x64-Qt\.7z$'},
  @{n='RPCS3';    r='RPCS3/rpcs3-binaries-win';p='win64_msvc\.7z$'},
  @{n='shadPS4';  r='shadps4-emu/shadPS4';     p='win64-sdl.*\.zip$'},
  @{n='Flycast';  r='flyinghead/flycast';      p='win64.*\.zip$'},
  @{n='xemu';     r='xemu-project/xemu';       p='^xemu-[\d\.]+-windows-x86_64\.zip$'},
  @{n='Xenia';    r='xenia-canary/xenia-canary-releases'; p='windows.*\.zip$'},
  @{n='PPSSPP';   r='hrydgard/ppsspp';         p='Windows-x64\.zip$'}
)

function Extract($file, $dest) {
  New-Item -ItemType Directory -Force $dest | Out-Null
  & tar -xf $file -C $dest
  return $LASTEXITCODE -eq 0
}

foreach ($it in $items) {
  $dest = Join-Path $root $it.n
  if ((Test-Path $dest) -and (Get-ChildItem $dest -Recurse -Filter *.exe -ErrorAction SilentlyContinue | Select-Object -First 1)) { "[skip] $($it.n) ja existe"; continue }
  try {
    $rel = gh api "repos/$($it.r)/releases/latest" | ConvertFrom-Json
    $a = $rel.assets | Where-Object { $_.name -match $it.p -and $_.name -notmatch 'pdb|symbols|arm|linux|dbg' } | Select-Object -First 1
    if (-not $a) { "[FALHA] $($it.n): nenhum asset casou ($($rel.tag_name))"; continue }
    $f = Join-Path $tmp $a.name
    "[baixando] $($it.n) $($rel.tag_name) $($a.name) $([math]::Round($a.size/1MB,1))MB"
    Invoke-WebRequest $a.browser_download_url -OutFile $f -UseBasicParsing
    if ($a.digest -match '^sha256:(.+)$') {
      $h = (Get-FileHash $f -Algorithm SHA256).Hash
      if ($h -ne $Matches[1].ToUpper()) { "[FALHA] $($it.n): sha256 diferente"; Remove-Item $f; continue }
      "   sha256 ok"
    } else { "   (sem digest publicado)" }
    if (Extract $f $dest) { "[ok] $($it.n)" } else { "[FALHA] $($it.n): extracao" }
  } catch { "[FALHA] $($it.n): $_" }
}

# Dolphin (nao usa GitHub releases)
$dolDest = Join-Path $root 'Dolphin'
if (-not (Test-Path $dolDest)) {
  try {
    $page = (Invoke-WebRequest 'https://dolphin-emu.org/download/' -UseBasicParsing).Content
    $m = [regex]::Match($page, 'https://dl\.dolphin-emu\.org/releases/[^"]+x64\.7z')
    if ($m.Success) {
      $f = Join-Path $tmp 'dolphin.7z'
      "[baixando] Dolphin $($m.Value)"
      Invoke-WebRequest $m.Value -OutFile $f -UseBasicParsing
      if (Extract $f $dolDest) { "[ok] Dolphin" } else { "[FALHA] Dolphin: extracao" }
    } else { "[FALHA] Dolphin: link nao encontrado" }
  } catch { "[FALHA] Dolphin: $_" }
} else { "[skip] Dolphin" }
"FIM"
