# EmuHub

Launcher de emuladores em C# (.NET 10 + Avalonia). Você aponta pastas com ROMs, ele varre tudo,
descobre o console de cada jogo, mostra capas e abre o emulador certo.

## Rodar
```powershell
cd EmuHub
dotnet run
```

## Biblioteca
Botão **📚 Biblioteca** → **Adicionar pasta…** (pode escolher várias). Todas as subpastas são varridas.
O console de cada arquivo é descoberto, nesta ordem:
1. pelo **conteúdo**: cabeçalho de ISO/BIN/CUE (PS1, PS2, PSP, Saturn, Sega CD, Xbox, GameCube, Wii),
   cabeçalho de `.rvz`/`.wia`, ROM de Mega Drive/32X, e arquivos dentro de `.zip`;
2. pela **extensão** (`.sfc`, `.gba`, `.nes`… só um console usa);
3. pelo **nome da pasta** (`PS2`, `Super Nintendo`, `roms\gba`, `Sega Saturn`…).

Arquivos `.bin`/faixas citados por um `.cue` ou `.gdi` não aparecem em duplicado. Pastas de PS3 e PS4
são reconhecidas como jogo. O índice fica em `%USERPROFILE%\EmuHub\library.json` e a varredura seguinte
só reanalisa arquivos novos ou alterados. Arquivos sem console identificado aparecem num relatório na
janela da Biblioteca (dica: coloque-os numa pasta com o nome do console).

## Capas
Capas, capturas de tela e ícones dos consoles são baixados dos repositórios abertos
`libretro-thumbnails` e `retroarch-assets` (GitHub) e guardados em `%USERPROFILE%\EmuHub\art`.
Só o **nome do arquivo** do jogo é enviado na requisição. Para o nome casar, o arquivo deve seguir o
padrão No-Intro, ex.: `Super Mario World (USA).sfc`. Desligue em Biblioteca → "Baixar capas…".

## Controles
| Ação | Teclado | Controle (XInput) |
|---|---|---|
| Navegar | setas | D-pad / analógico esquerdo |
| Abrir / jogar | Enter | A |
| Voltar | Esc / Backspace | B |
| Configurar console | F2 | Start / Y |
| Página | PgUp / PgDn | LB / RB |
| Buscar | / ou Ctrl+F | — |

## Pastas (`%USERPROFILE%\EmuHub`, ou `EMUHUB_HOME`)
`emulators\` (descompacte os emuladores aqui), `roms\` (pasta padrão, sempre varrida), `art\`, `config.json`, `library.json`.

## RetroArch
Consoles retrô usam núcleos libretro. Instale o RetroArch em `emulators\` e baixe os núcleos pelo menu dele.

## Instalador
```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```
Gera `dist\EmuHub-Setup.exe` (assistente gráfico, sem administrador, atalhos, registro de desinstalação) e
`dist\EmuHub.exe` (portátil). O app vai autossuficiente em um único arquivo, sem precisar instalar o .NET.
Instalação silenciosa: `EmuHub-Setup.exe --silent [--dir "pasta"] [--no-desktop] [--no-startmenu] [--no-run]`.
A desinstalação (Configurações do Windows ou `EmuHub.exe --uninstall`) mantém por padrão a pasta de dados `%USERPROFILE%\EmuHub`.
O instalador não é assinado digitalmente, então o Windows SmartScreen pode avisar na primeira execução.

## Emuladores
O EmuHub procura o emulador em `%USERPROFILE%\EmuHub\emulators` e também nas pastas da biblioteca (até 4 níveis de subpasta). Para cada console usa o primeiro emulador encontrado.
`tools\download-emulators.ps1` baixa os emuladores open source das releases oficiais (confere o SHA-256 quando publicado). O Dolphin precisa ser baixado à mão em dolphin-emu.org.
BIOS, firmware e chaves não são baixados: copie para a pasta de cada emulador.

## Tela e atalhos
Abre em tela cheia (F11 alterna). Os consoles preenchem a tela e se reajustam ao redimensionar.
Save/load dentro do jogo usa os atalhos padrão de cada emulador. PCSX2: F1 salva, F3 carrega, F2 troca o bloco. DuckStation: F2 salva, F1 carrega, F3/F4 trocam o bloco.
