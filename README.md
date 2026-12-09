# EmuHub

Um launcher de emuladores para Windows, feito em **C# (.NET 10) + Avalonia**. Você aponta as pastas com suas ROMs,
o EmuHub varre tudo, descobre o console de cada jogo, mostra capas e abre o emulador certo com um clique.
Funciona com teclado, mouse e controle (Xbox Series, Xbox One, 360 e outros XInput).

> O EmuHub **não inclui** emuladores, ROMs, BIOS, firmware nem chaves. Você usa os seus próprios arquivos,
> de jogos e consoles que você possui.

## Recursos
- **Biblioteca automática:** varre pastas e subpastas e classifica cada arquivo por console (conteúdo, extensão e nome da pasta).
- **Visual feito para a sala:** tela cheia, consoles do mesmo tamanho preenchendo a tela (responsivo), capas dos jogos, fundo animado.
- **Capas automáticas** a partir dos repositórios abertos `libretro-thumbnails` (só o nome do arquivo é enviado).
- **Navegação por controle, teclado ou mouse**, e botão "Surpreenda-me" que abre um jogo aleatório.
- **Detecta emuladores sozinho**, na pasta do EmuHub ou nas suas pastas de ROMs, e usa o primeiro disponível para cada console.
- **Instalador** próprio (sem administrador) e versão portátil de um único `.exe`.

## Consoles suportados
Atari 2600 · NES · SNES · Nintendo 64 · Game Boy / Color / Advance · Nintendo DS · 3DS · GameCube · Wii · Wii U ·
PlayStation 1–4 · PSP · Mega Drive / Genesis · Master System · Saturn · Dreamcast · Xbox · Xbox 360 · PC Engine ·
Neo Geo Pocket · WonderSwan · Atari 7800 / Lynx / Jaguar · MSX · Arcade e outros (veja `EmuHub/Core/Catalog.cs`).

Emuladores usados (todos open source, baixados por você): Stella, Mesen, Snes9x, bsnes, Rosalie's Mupen GUI, mGBA,
SameBoy, melonDS, Azahar, Dolphin, Cemu, DuckStation, PCSX2, RPCS3, shadPS4, PPSSPP, Flycast, xemu, Xenia e
RetroArch (com núcleos libretro) para os demais.

## Como usar
1. Baixe `EmuHub-Setup.exe` (ou compile, veja abaixo) e instale, ou rode `EmuHub.exe` direto.
2. Clique em **📚 Biblioteca → Adicionar pasta…** e escolha a pasta das ROMs.
3. Coloque os emuladores em `%USERPROFILE%\EmuHub\emulators\` (ou deixe-os dentro das pastas de ROMs: o EmuHub acha). O script
   `scripts\download-emulators.ps1` baixa a maioria das releases oficiais do GitHub e confere o SHA-256 quando existe.
4. Escolha o console, depois o jogo, e aperte **JOGAR**.

BIOS, firmware e chaves (PS1/PS2, Dreamcast, Xbox, Wii U, PS3, PS4…) precisam ser copiados por você para a pasta de cada emulador.

## Controles
| Ação | Teclado | Controle (XInput) |
|---|---|---|
| Navegar | setas | D-pad / analógico esquerdo |
| Abrir / jogar | Enter | A |
| Voltar | Esc / Backspace | B |
| Configurar console | F2 | Start / Y |
| Página | PgUp / PgDn | LB / RB |
| Buscar | `/` ou Ctrl+F | — |
| Tela cheia | F11 | — |

Dentro do jogo, quem controla tudo é o emulador. Save/load usam os atalhos padrão de cada um.

## Pastas de dados
`%USERPROFILE%\EmuHub` (ou a variável `EMUHUB_HOME`): `emulators\`, `roms\`, `art\` (capas), `config.json` e `library.json`.

## Compilar
Requer o [.NET SDK 10](https://dotnet.microsoft.com/download).
```powershell
dotnet run --project EmuHub                                   # executar
powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1   # gera dist\EmuHub-Setup.exe e dist\EmuHub.exe
```
Instalação silenciosa: `EmuHub-Setup.exe --silent [--dir "pasta"] [--no-desktop] [--no-startmenu] [--no-run]`.
O instalador não é assinado digitalmente, então o SmartScreen pode avisar na primeira execução.

## Estrutura
```
EmuHub/            código do aplicativo (Core = lógica, Views = telas)
scripts/           build do instalador e download dos emuladores
EmuHub.slnx        solução
```

## Contribuir
Pull requests são bem-vindos: novos consoles e emuladores entram em `EmuHub/Core/Catalog.cs`
(nome, executáveis, argumentos de linha de comando) e `EmuHub/Core/SystemInfo.cs` (extensões e pastas).

## Aviso legal
Cada emulador tem a sua própria licença e é um projeto independente. Respeite as leis de direitos autorais do seu país:
use apenas ROMs e BIOS de jogos e consoles que você possui. Este projeto não tem ligação com Nintendo, Sony, Sega, Microsoft,
Atari ou outras empresas citadas, e os nomes são usados apenas para identificar os sistemas.

## Licença
[MIT](LICENSE)
