using System.Globalization;

namespace EmuHub.Core;

/// <summary>
/// UI localization. English is the native language; Portuguese, Spanish, Japanese and Chinese are
/// picked automatically from the Windows display language (or from the Language setting).
/// Each entry is { en, pt, es, ja, zh }. A missing translation falls back to English.
/// </summary>
public static class Loc
{
    public static readonly (string Code, string Name)[] Languages =
    [
        ("en", "English"), ("pt", "Português"), ("es", "Español"), ("ja", "日本語"), ("zh", "中文"),
    ];

    static int _lang; // index into Languages

    public static string Current => Languages[_lang].Code;

    /// <summary>Selects the language: an explicit code ("en", "pt"…) or null/"" for the system language.</summary>
    public static void Init(string? setting)
    {
        var code = string.IsNullOrWhiteSpace(setting) || setting == "auto"
            ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
            : setting;
        var i = Array.FindIndex(Languages, l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        _lang = i < 0 ? 0 : i;
    }

    /// <summary>Translated text for a key; extra arguments are applied with string.Format.</summary>
    public static string T(string key, params object[] args)
    {
        string s = key;
        if (Table.TryGetValue(key, out var v))
            s = _lang < v.Length && !string.IsNullOrEmpty(v[_lang]) ? v[_lang] : v[0];
        return args.Length == 0 ? s : string.Format(s, args);
    }

    /// <summary>"1 game" / "N games" with the right plural form.</summary>
    public static string Games(int n) => n switch
    {
        0 => T("games_zero"),
        1 => T("games_one"),
        _ => T("games_many", n),
    };

    static readonly Dictionary<string, string[]> Table = new()
    {
        // ---------------------------------------------------------------- main window
        ["btn_surprise"] = ["🎲  Surprise me!", "🎲  Surpreenda-me!", "🎲  ¡Sorpréndeme!", "🎲  おまかせ！", "🎲  随机游戏！"],
        ["chk_only"] = ["Only with games", "Só com jogos", "Solo con juegos", "ゲームがあるものだけ", "仅显示有游戏的"],
        ["btn_library"] = ["📚  Library", "📚  Biblioteca", "📚  Biblioteca", "📚  ライブラリ", "📚  游戏库"],
        ["btn_setup"] = ["✨  Set up", "✨  Configurar", "✨  Configurar", "✨  自動設定", "✨  自动配置"],
        ["setup_title"] = ["Automatic setup", "Configuração automática", "Configuración automática", "自動セットアップ", "自动配置"],
        ["setup_ask"] = [
            "To play your games EmuHub will download and configure:\n\n{0}\n\nThis can take a few minutes. Continue?",
            "Para rodar seus jogos, o EmuHub vai baixar e configurar:\n\n{0}\n\nPode levar alguns minutos. Continuar?",
            "Para ejecutar tus juegos, EmuHub descargará y configurará:\n\n{0}\n\nPuede tardar unos minutos. ¿Continuar?",
            "ゲームを遊ぶために、EmuHub は次をダウンロードして設定します:\n\n{0}\n\n数分かかることがあります。続けますか？",
            "为了运行你的游戏，EmuHub 将下载并配置：\n\n{0}\n\n可能需要几分钟。是否继续？"],
        ["setup_configuring"] = ["Looking for BIOS files and configuring…", "Procurando BIOS e configurando…", "Buscando BIOS y configurando…", "BIOS を検索して設定中…", "正在查找 BIOS 并进行配置…"],
        ["setup_done"] = ["All set. Pick a game and play!", "Tudo pronto. É só escolher um jogo!", "Todo listo. ¡Elige un juego!", "準備完了です。ゲームを選んでください！", "一切就绪，选个游戏开玩吧！"],
        ["setup_partial"] = ["Setup finished with some problems:", "A configuração terminou com alguns problemas:", "La configuración terminó con algunos problemas:", "一部に問題がありました:", "配置完成，但有一些问题："],
        ["setup_bios"] = [
            "These consoles need a BIOS, which EmuHub does not download: {0}.\nPut the files from your own console in {1} and press Set up again.",
            "Estes consoles precisam de BIOS, que o EmuHub não baixa: {0}.\nColoque os arquivos do seu próprio console em {1} e clique em Configurar de novo.",
            "Estas consolas necesitan una BIOS que EmuHub no descarga: {0}.\nPon los archivos de tu propia consola en {1} y pulsa Configurar otra vez.",
            "次の本体には BIOS が必要です（EmuHub はダウンロードしません）: {0}\nお持ちの本体のファイルを {1} に置いて、もう一度「自動設定」を押してください。",
            "以下主机需要 BIOS（EmuHub 不会下载）：{0}。\n请将你自己主机的文件放入 {1}，然后再次点击“自动配置”。"],
        ["btn_console"] = ["⚙  Console", "⚙  Console", "⚙  Consola", "⚙  本体設定", "⚙  主机设置"],
        ["btn_exit"] = ["✕  Exit", "✕  Sair", "✕  Salir", "✕  終了", "✕  退出"],
        ["tip_fullscreen"] = ["Full screen (F11)", "Tela cheia (F11)", "Pantalla completa (F11)", "全画面 (F11)", "全屏 (F11)"],
        ["btn_back"] = ["←  Consoles", "←  Consoles", "←  Consolas", "←  本体一覧", "←  主机列表"],
        ["btn_play"] = ["▶  PLAY", "▶  JOGAR", "▶  JUGAR", "▶  プレイ", "▶  开始游戏"],
        ["search_console"] = ["🔎  Search console…   ( / )", "🔎  Buscar console…   ( / )", "🔎  Buscar consola…   ( / )", "🔎  本体を検索…   ( / )", "🔎  搜索主机…   ( / )"],
        ["search_game"] = ["🔎  Search game…   ( / )", "🔎  Buscar jogo…   ( / )", "🔎  Buscar juego…   ( / )", "🔎  ゲームを検索…   ( / )", "🔎  搜索游戏…   ( / )"],
        ["onboard_title"] = ["Your library is empty", "Sua biblioteca está vazia", "Tu biblioteca está vacía", "ライブラリが空です", "游戏库是空的"],
        ["onboard_text"] = [
            "Point to a folder with your ROMs. EmuHub scans all subfolders, detects each game's console and fetches the covers.",
            "Aponte uma pasta com suas ROMs. O EmuHub varre todas as subpastas, descobre o console de cada jogo e busca as capas.",
            "Elige una carpeta con tus ROMs. EmuHub explora todas las subcarpetas, detecta la consola de cada juego y descarga las carátulas.",
            "ROM が入ったフォルダを指定してください。EmuHub はすべてのサブフォルダを調べ、各ゲームの本体を判別してカバー画像を取得します。",
            "请选择包含 ROM 的文件夹。EmuHub 会扫描所有子文件夹，识别每个游戏所属的主机并获取封面。"],
        ["onboard_add"] = ["＋  Add ROM folder", "＋  Adicionar pasta de ROMs", "＋  Añadir carpeta de ROMs", "＋  ROM フォルダを追加", "＋  添加 ROM 文件夹"],

        ["games_zero"] = ["no games", "sem jogos", "sin juegos", "ゲームなし", "无游戏"],
        ["games_one"] = ["1 game", "1 jogo", "1 juego", "1 ゲーム", "1 个游戏"],
        ["games_many"] = ["{0} games", "{0} jogos", "{0} juegos", "{0} ゲーム", "{0} 个游戏"],
        ["ready"] = ["● Ready", "● Pronto", "● Listo", "● 準備完了", "● 就绪"],
        ["emu_missing"] = ["○ Emulator missing", "○ Falta emulador", "○ Falta el emulador", "○ エミュレータなし", "○ 缺少模拟器"],

        ["crumb_home"] = ["Game library", "Biblioteca de jogos", "Biblioteca de juegos", "ゲームライブラリ", "游戏库"],
        ["crumb_welcome"] = ["Welcome! Add your ROM folder", "Bem-vindo! Adicione sua pasta de ROMs", "¡Bienvenido! Añade tu carpeta de ROMs", "ようこそ！ROM フォルダを追加してください", "欢迎！请添加你的 ROM 文件夹"],
        ["crumb_stats"] = ["{0} games in {1} consoles", "{0} jogos em {1} consoles", "{0} juegos en {1} consolas", "{1} 本体に {0} ゲーム", "{1} 台主机共 {0} 个游戏"],
        ["crumb_system"] = ["{0}  ·  {1} games", "{0}  ·  {1} jogos", "{0}  ·  {1} juegos", "{0}  ·  {1} ゲーム", "{0}  ·  {1} 个游戏"],
        ["hint_systems"] = [
            "←→↑↓ navigate  ·  Enter / A open  ·  F2 / Y configure console  ·  / search",
            "←→↑↓ navegar  ·  Enter / A abrir  ·  F2 / Y configurar console  ·  / buscar",
            "←→↑↓ navegar  ·  Enter / A abrir  ·  F2 / Y configurar consola  ·  / buscar",
            "←→↑↓ 移動  ·  Enter / A 開く  ·  F2 / Y 本体設定  ·  / 検索",
            "←→↑↓ 导航  ·  Enter / A 打开  ·  F2 / Y 主机设置  ·  / 搜索"],
        ["hint_games"] = [
            "←→↑↓ navigate  ·  Enter / A play  ·  Esc / B back  ·  LB RB page  ·  F2 / Y configure",
            "←→↑↓ navegar  ·  Enter / A jogar  ·  Esc / B voltar  ·  LB RB página  ·  F2 / Y configurar",
            "←→↑↓ navegar  ·  Enter / A jugar  ·  Esc / B volver  ·  LB RB página  ·  F2 / Y configurar",
            "←→↑↓ 移動  ·  Enter / A プレイ  ·  Esc / B 戻る  ·  LB RB ページ  ·  F2 / Y 設定",
            "←→↑↓ 导航  ·  Enter / A 开始  ·  Esc / B 返回  ·  LB RB 翻页  ·  F2 / Y 设置"],

        ["status_updating"] = ["Updating library…", "Atualizando biblioteca…", "Actualizando la biblioteca…", "ライブラリを更新中…", "正在更新游戏库…"],
        ["status_scanning"] = ["Scanning… {0} files · {1} games", "Varrendo… {0} arquivos · {1} jogos", "Explorando… {0} archivos · {1} juegos", "スキャン中… {0} ファイル · {1} ゲーム", "扫描中… {0} 个文件 · {1} 个游戏"],
        ["status_scan_fail"] = ["Scan failed: {0}", "Falha ao varrer: {0}", "Error al explorar: {0}", "スキャンに失敗しました: {0}", "扫描失败：{0}"],
        ["status_cant_start"] = ["Could not start the game.", "Não foi possível iniciar o jogo.", "No se pudo iniciar el juego.", "ゲームを起動できませんでした。", "无法启动游戏。"],
        ["err_unknown"] = ["Unknown error.", "Erro desconhecido.", "Error desconocido.", "不明なエラー。", "未知错误。"],
        ["status_playing"] = ["▶ Playing: {0}  ({1})", "▶ Jogando: {0}  ({1})", "▶ Jugando: {0}  ({1})", "▶ プレイ中: {0}  ({1})", "▶ 正在游玩：{0}  ({1})"],
        ["quit_hint"] = ["hold Start + Select to quit", "segure Start + Select para sair", "mantén Start + Select para salir", "Start + Select 長押しで終了", "长按 Start + Select 退出"],
        ["pad_none"] = ["no controller detected (keyboard active)", "nenhum controle detectado (teclado ativo)", "ningún mando detectado (teclado activo)", "コントローラー未検出（キーボード有効）", "未检测到手柄（键盘可用）"],
        ["pad_one"] = ["🎮 1 controller connected", "🎮 1 controle conectado", "🎮 1 mando conectado", "🎮 コントローラー 1 台接続", "🎮 已连接 1 个手柄"],
        ["pad_many"] = ["🎮 {0} controllers connected", "🎮 {0} controles conectados", "🎮 {0} mandos conectados", "🎮 コントローラー {0} 台接続", "🎮 已连接 {0} 个手柄"],
        ["status_summary"] = ["{0} games in {1} consoles  ·  {2}", "{0} jogos em {1} consoles  ·  {2}", "{0} juegos en {1} consolas  ·  {2}", "{1} 本体 {0} ゲーム  ·  {2}", "{1} 台主机 {0} 个游戏  ·  {2}"],
        ["empty_no_games"] = [
            "No {0} games in the library.\n\nUse 📚 Library to add a folder with ROMs.",
            "Nenhum jogo de {0} na biblioteca.\n\nUse 📚 Biblioteca para adicionar uma pasta com as ROMs.",
            "No hay juegos de {0} en la biblioteca.\n\nUsa 📚 Biblioteca para añadir una carpeta con ROMs.",
            "ライブラリに {0} のゲームがありません。\n\n📚 ライブラリから ROM フォルダを追加してください。",
            "游戏库中没有 {0} 的游戏。\n\n请使用 📚 游戏库添加 ROM 文件夹。"],
        ["empty_no_match"] = ["No games match the search.", "Nenhum jogo corresponde à busca.", "Ningún juego coincide con la búsqueda.", "検索に一致するゲームがありません。", "没有符合搜索条件的游戏。"],
        ["msg_none_ready"] = ["No game with a ready emulator yet.", "Nenhum jogo com emulador pronto ainda.", "Aún no hay juegos con un emulador listo.", "利用できるエミュレータのあるゲームがまだありません。", "还没有可用模拟器的游戏。"],

        // ---------------------------------------------------------------- launcher errors
        ["err_emu_missing"] = [
            "Emulator \"{0}\" not found.\n\nDownload it from:\n{1}\n\nExtract it into:\n{2}\n(or point to the .exe in Configure).",
            "Emulador \"{0}\" não encontrado.\n\nBaixe em:\n{1}\n\nDescompacte dentro de:\n{2}\n(ou aponte o .exe em Configurar).",
            "Emulador \"{0}\" no encontrado.\n\nDescárgalo en:\n{1}\n\nDescomprímelo en:\n{2}\n(o indica el .exe en Configurar).",
            "エミュレータ「{0}」が見つかりません。\n\nダウンロード先:\n{1}\n\n展開先:\n{2}\n（または「設定」で .exe を指定してください）。",
            "未找到模拟器“{0}”。\n\n下载地址：\n{1}\n\n请解压到：\n{2}\n（或在“设置”中指定 .exe）。"],
        ["err_game_gone"] = ["The game file no longer exists:\n{0}", "O arquivo do jogo não existe mais:\n{0}", "El archivo del juego ya no existe:\n{0}", "ゲームファイルが存在しません:\n{0}", "游戏文件已不存在：\n{0}"],
        ["err_core_missing"] = [
            "Core \"{0}\" not found in RetroArch.\n\nOpen RetroArch › Main Menu › Load Core › Download a Core, and install \"{0}\".\n\nExpected at:\n{1}",
            "Núcleo \"{0}\" não encontrado no RetroArch.\n\nAbra o RetroArch › Menu Principal › Carregar Núcleo › Baixar um Núcleo, e instale \"{0}\".\n\nEsperado em:\n{1}",
            "No se encontró el núcleo \"{0}\" en RetroArch.\n\nAbre RetroArch › Menú principal › Cargar núcleo › Descargar un núcleo, e instala \"{0}\".\n\nSe esperaba en:\n{1}",
            "RetroArch にコア「{0}」が見つかりません。\n\nRetroArch › メインメニュー › コアを読み込む › コアのダウンロード で「{0}」をインストールしてください。\n\n想定パス:\n{1}",
            "RetroArch 中未找到核心“{0}”。\n\n请打开 RetroArch › 主菜单 › 加载核心 › 下载核心，并安装“{0}”。\n\n预期位置：\n{1}"],
        ["err_launch_error"] = ["Error starting the emulator:\n{0}", "Erro ao iniciar o emulador:\n{0}", "Error al iniciar el emulador:\n{0}", "エミュレータの起動エラー:\n{0}", "启动模拟器出错：\n{0}"],
        ["err_start_fail"] = ["Could not start the emulator.", "Não foi possível iniciar o emulador.", "No se pudo iniciar el emulador.", "エミュレータを起動できませんでした。", "无法启动模拟器。"],

        // ---------------------------------------------------------------- library window
        ["lib_scan"] = ["🔍  Scan now", "🔍  Varrer agora", "🔍  Explorar ahora", "🔍  今すぐスキャン", "🔍  立即扫描"],
        ["close"] = ["Close", "Fechar", "Cerrar", "閉じる", "关闭"],
        ["lib_title"] = ["ROM library", "Biblioteca de ROMs", "Biblioteca de ROMs", "ROM ライブラリ", "ROM 游戏库"],
        ["lib_add"] = ["＋  Add folder…", "＋  Adicionar pasta…", "＋  Añadir carpeta…", "＋  フォルダを追加…", "＋  添加文件夹…"],
        ["lib_pick"] = [
            "Choose a folder with ROMs (subfolders are scanned too)",
            "Escolha uma pasta com ROMs (as subpastas também serão varridas)",
            "Elige una carpeta con ROMs (también se exploran las subcarpetas)",
            "ROM が入ったフォルダを選択（サブフォルダもスキャンされます）",
            "选择包含 ROM 的文件夹（子文件夹也会被扫描）"],
        ["lib_remove"] = ["Remove selected", "Remover selecionada", "Quitar la seleccionada", "選択を削除", "移除所选"],
        ["lib_open_default"] = ["Open default folder", "Abrir pasta padrão", "Abrir la carpeta predeterminada", "既定のフォルダを開く", "打开默认文件夹"],
        ["lib_art"] = [
            "Download game covers and images from the internet (libretro-thumbnails, only the file name is sent)",
            "Baixar capas e imagens dos jogos da internet (libretro-thumbnails, só o nome do arquivo é enviado)",
            "Descargar carátulas e imágenes de los juegos de internet (libretro-thumbnails, solo se envía el nombre del archivo)",
            "インターネットからカバーや画像をダウンロード（libretro-thumbnails、送信されるのはファイル名のみ）",
            "从网络下载游戏封面和图片（libretro-thumbnails，仅发送文件名）"],
        ["lib_auto"] = ["Refresh the library when the app starts", "Atualizar a biblioteca ao abrir o programa", "Actualizar la biblioteca al abrir el programa", "起動時にライブラリを更新する", "启动程序时刷新游戏库"],
        ["lib_heading"] = ["📚  Library", "📚  Biblioteca", "📚  Biblioteca", "📚  ライブラリ", "📚  游戏库"],
        ["lib_help"] = [
            "Point to folders with your ROMs. The app scans all subfolders and detects each file's console by its content, extension or folder name.",
            "Aponte pastas com suas ROMs. O programa varre todas as subpastas e descobre o console de cada arquivo pelo conteúdo, pela extensão ou pelo nome da pasta.",
            "Indica las carpetas con tus ROMs. El programa explora todas las subcarpetas y detecta la consola de cada archivo por su contenido, extensión o nombre de carpeta.",
            "ROM が入ったフォルダを指定してください。すべてのサブフォルダをスキャンし、内容・拡張子・フォルダ名から本体を判別します。",
            "请指定包含 ROM 的文件夹。程序会扫描所有子文件夹，并根据内容、扩展名或文件夹名识别主机。"],
        ["lib_default"] = ["Default folder (always scanned):  {0}", "Pasta padrão (sempre varrida):  {0}", "Carpeta predeterminada (siempre se explora):  {0}", "既定のフォルダ（常にスキャン）:  {0}", "默认文件夹（始终扫描）：{0}"],
        ["lib_indexed"] = ["{0} games in the index.", "{0} jogos no índice.", "{0} juegos en el índice.", "インデックスに {0} ゲーム。", "索引中有 {0} 个游戏。"],
        ["lib_progress"] = [
            "Scanning…  {0} files checked · {1} games found\n{2}",
            "Varrendo…  {0} arquivos verificados · {1} jogos encontrados\n{2}",
            "Explorando…  {0} archivos revisados · {1} juegos encontrados\n{2}",
            "スキャン中…  {0} ファイル確認 · {1} ゲーム検出\n{2}",
            "扫描中…  已检查 {0} 个文件 · 找到 {1} 个游戏\n{2}"],
        ["lib_done"] = [
            "✔ {0} games indexed ({1} files checked, {2} already known).",
            "✔ {0} jogos indexados ({1} arquivos verificados, {2} já conhecidos).",
            "✔ {0} juegos indexados ({1} archivos revisados, {2} ya conocidos).",
            "✔ {0} ゲームを登録（{1} ファイル確認、{2} は既知）。",
            "✔ 已索引 {0} 个游戏（检查 {1} 个文件，{2} 个已存在）。"],
        ["lib_none"] = ["No games found in the folders.", "Nenhum jogo encontrado nas pastas.", "No se encontraron juegos en las carpetas.", "フォルダにゲームが見つかりません。", "文件夹中未找到游戏。"],
        ["lib_unid"] = [
            "{0} file(s) with no identified console (tip: put them in a folder named after the console, e.g. \"PS2\" or \"Saturn\"):",
            "{0} arquivo(s) sem console identificado (dica: ponha em uma pasta com o nome do console, ex.: \"PS2\" ou \"Saturn\"):",
            "{0} archivo(s) sin consola identificada (consejo: ponlos en una carpeta con el nombre de la consola, p. ej. \"PS2\" o \"Saturn\"):",
            "{0} 個のファイルで本体を判別できませんでした（ヒント: 「PS2」「Saturn」など本体名のフォルダに入れてください）:",
            "{0} 个文件无法识别主机（提示：请放入以主机命名的文件夹，例如“PS2”或“Saturn”）："],
        ["lib_more"] = ["  … and {0} more", "  … e mais {0}", "  … y {0} más", "  … 他 {0} 件", "  … 还有 {0} 个"],
        ["lib_err"] = ["Scan error: {0}", "Erro na varredura: {0}", "Error de exploración: {0}", "スキャンエラー: {0}", "扫描出错：{0}"],
        ["lib_language"] = ["Language", "Idioma", "Idioma", "言語", "语言"],
        ["lib_language_auto"] = ["Automatic (system)", "Automático (sistema)", "Automático (sistema)", "自動（システム）", "自动（跟随系统）"],
        ["lib_language_note"] = ["Restart EmuHub to apply the language.", "Reinicie o EmuHub para aplicar o idioma.", "Reinicia EmuHub para aplicar el idioma.", "言語を適用するには EmuHub を再起動してください。", "重启 EmuHub 后语言生效。"],

        // ---------------------------------------------------------------- console settings
        ["set_fullscreen"] = [
            "Start games in full screen (when the emulator supports it)",
            "Iniciar jogos em tela cheia (quando o emulador aceitar)",
            "Iniciar los juegos a pantalla completa (si el emulador lo admite)",
            "ゲームを全画面で起動（エミュレータが対応している場合）",
            "以全屏启动游戏（模拟器支持时）"],
        ["set_title"] = ["Configure · {0}", "Configurar · {0}", "Configurar · {0}", "設定 · {0}", "设置 · {0}"],
        ["set_browse"] = ["Browse…", "Procurar…", "Examinar…", "参照…", "浏览…"],
        ["set_exe_title"] = ["Emulator executable", "Executável do emulador", "Ejecutable del emulador", "エミュレータの実行ファイル", "模拟器可执行文件"],
        ["set_exe_type"] = ["Executable", "Executável", "Ejecutable", "実行ファイル", "可执行文件"],
        ["set_site"] = ["Download emulator (opens website)", "Baixar emulador (abre o site)", "Descargar emulador (abre el sitio web)", "エミュレータをダウンロード（サイトを開く）", "下载模拟器（打开网站）"],
        ["save"] = ["Save", "Salvar", "Guardar", "保存", "保存"],
        ["cancel"] = ["Cancel", "Cancelar", "Cancelar", "キャンセル", "取消"],
        ["set_emulator"] = ["Emulator", "Emulador", "Emulador", "エミュレータ", "模拟器"],
        ["set_exe_label"] = [
            "Emulator executable (leave empty to search in emulators\\)",
            "Executável do emulador (deixe vazio para procurar em emulators\\)",
            "Ejecutable del emulador (déjalo vacío para buscar en emulators\\)",
            "エミュレータの実行ファイル（空欄なら emulators\\ から検索）",
            "模拟器可执行文件（留空则在 emulators\\ 中查找）"],
        ["set_not_found"] = ["✖ Executable not found.", "✖ Executável não encontrado.", "✖ Ejecutable no encontrado.", "✖ 実行ファイルが見つかりません。", "✖ 未找到可执行文件。"],
        ["set_core_missing"] = [
            "\n⚠ Missing core \"{0}\": in RetroArch use Load Core › Download a Core.",
            "\n⚠ Falta o núcleo \"{0}\": no RetroArch use Carregar Núcleo › Baixar um Núcleo.",
            "\n⚠ Falta el núcleo \"{0}\": en RetroArch usa Cargar núcleo › Descargar un núcleo.",
            "\n⚠ コア「{0}」がありません: RetroArch の「コアを読み込む › コアのダウンロード」を使用してください。",
            "\n⚠ 缺少核心“{0}”：请在 RetroArch 中使用 加载核心 › 下载核心。"],

        // ---------------------------------------------------------------- automatic emulator download
        ["inst_ask"] = [
            "\"{0}\" is not installed.\n\nDownload and install it now from its official source? An internet connection is required (about {1} MB).",
            "\"{0}\" não está instalado.\n\nBaixar e instalar agora a partir da fonte oficial? É preciso internet (cerca de {1} MB).",
            "\"{0}\" no está instalado.\n\n¿Descargarlo e instalarlo ahora desde su fuente oficial? Se necesita conexión a internet (unos {1} MB).",
            "「{0}」はインストールされていません。\n\n公式配布元から今すぐダウンロードしてインストールしますか？インターネット接続が必要です（約 {1} MB）。",
            "未安装“{0}”。\n\n是否立即从官方来源下载并安装？需要联网（约 {1} MB）。"],
        ["inst_yes"] = ["Download and install", "Baixar e instalar", "Descargar e instalar", "ダウンロードしてインストール", "下载并安装"],
        ["inst_no"] = ["Not now", "Agora não", "Ahora no", "今はしない", "暂不"],
        ["inst_dl_title"] = ["Installing emulator", "Instalando emulador", "Instalando emulador", "エミュレータをインストール中", "正在安装模拟器"],
        ["inst_downloading"] = ["Downloading {0}…  {1} / {2} MB", "Baixando {0}…  {1} / {2} MB", "Descargando {0}…  {1} / {2} MB", "{0} をダウンロード中…  {1} / {2} MB", "正在下载 {0}…  {1} / {2} MB"],
        ["inst_extracting"] = ["Extracting…", "Extraindo…", "Extrayendo…", "展開中…", "正在解压…"],
        ["inst_ok"] = ["✔ {0} installed.", "✔ {0} instalado.", "✔ {0} instalado.", "✔ {0} をインストールしました。", "✔ 已安装 {0}。"],
        ["set_auto"] = ["⬇  Download and install automatically", "⬇  Baixar e instalar automaticamente", "⬇  Descargar e instalar automáticamente", "⬇  自動でダウンロードしてインストール", "⬇  自动下载并安装"],
        ["err_no_auto"] = [
            "{0} has no automatic download. Use \"Download emulator\" to open its website.",
            "{0} não tem download automático. Use \"Baixar emulador\" para abrir o site dele.",
            "{0} no tiene descarga automática. Usa \"Descargar emulador\" para abrir su sitio web.",
            "{0} には自動ダウンロードがありません。「エミュレータをダウンロード」でサイトを開いてください。",
            "{0} 没有自动下载。请使用“下载模拟器”打开其网站。"],
        ["err_no_asset"] = ["No compatible download was found for {0}.", "Nenhum download compatível foi encontrado para {0}.", "No se encontró una descarga compatible para {0}.", "{0} に対応するダウンロードが見つかりません。", "未找到适用于 {0} 的下载。"],
        ["err_checksum"] = [
            "The downloaded file for {0} is corrupted (checksum mismatch). Try again.",
            "O arquivo baixado de {0} está corrompido (checksum diferente). Tente de novo.",
            "El archivo descargado de {0} está dañado (la suma de verificación no coincide). Inténtalo de nuevo.",
            "{0} のダウンロードファイルが破損しています（チェックサム不一致）。もう一度お試しください。",
            "{0} 的下载文件已损坏（校验和不匹配）。请重试。"],
        ["err_cancelled"] = ["Download cancelled.", "Download cancelado.", "Descarga cancelada.", "ダウンロードをキャンセルしました。", "下载已取消。"],
        ["err_download"] = ["Could not download {0}:\n{1}", "Não foi possível baixar {0}:\n{1}", "No se pudo descargar {0}:\n{1}", "{0} をダウンロードできませんでした:\n{1}", "无法下载 {0}：\n{1}"],

        // ---------------------------------------------------------------- installer
        ["setup_version"] = ["version {0}", "versão {0}", "versión {0}", "バージョン {0}", "版本 {0}"],
        ["setup_desktop"] = ["Create a Desktop shortcut", "Criar atalho na Área de Trabalho", "Crear acceso directo en el Escritorio", "デスクトップにショートカットを作成", "创建桌面快捷方式"],
        ["setup_startmenu"] = ["Create a Start Menu shortcut", "Criar atalho no Menu Iniciar", "Crear acceso directo en el menú Inicio", "スタートメニューにショートカットを作成", "创建开始菜单快捷方式"],
        ["setup_run"] = ["Open EmuHub when finished", "Abrir o EmuHub ao terminar", "Abrir EmuHub al terminar", "完了後に EmuHub を起動", "完成后打开 EmuHub"],
        ["setup_window"] = ["Install EmuHub", "Instalar EmuHub", "Instalar EmuHub", "EmuHub をインストール", "安装 EmuHub"],
        ["setup_tagline"] = [
            "Your consoles and games in one place, with covers and controller support.",
            "Seus consoles e jogos num lugar só, com capas e controle.",
            "Tus consolas y juegos en un solo lugar, con carátulas y mando.",
            "ゲーム機とゲームを 1 か所に。カバー画像とコントローラーに対応。",
            "主机与游戏集于一处，支持封面和手柄。"],
        ["setup_folder_title"] = ["Install folder", "Pasta de instalação", "Carpeta de instalación", "インストール先フォルダ", "安装文件夹"],
        ["setup_install"] = ["Install", "Instalar", "Instalar", "インストール", "安装"],
        ["setup_welcome"] = ["Welcome to the installer", "Bem-vindo ao instalador", "Bienvenido al instalador", "インストーラーへようこそ", "欢迎使用安装程序"],
        ["setup_welcome_text"] = [
            "No administrator rights needed. Emulators, library and covers live in your user folder (EmuHub) and stay there when you update the program.",
            "Não precisa de administrador. Os emuladores, a biblioteca e as capas ficam em sua pasta de usuário (EmuHub) e continuam ali se você atualizar o programa.",
            "No se necesitan permisos de administrador. Los emuladores, la biblioteca y las carátulas se guardan en tu carpeta de usuario (EmuHub) y se conservan al actualizar el programa.",
            "管理者権限は不要です。エミュレータ、ライブラリ、カバー画像はユーザーフォルダ（EmuHub）に保存され、アップデート後も残ります。",
            "无需管理员权限。模拟器、游戏库和封面保存在你的用户文件夹（EmuHub）中，更新程序后仍会保留。"],
        ["setup_install_in"] = ["Install to", "Instalar em", "Instalar en", "インストール先", "安装到"],
        ["setup_preparing"] = ["Preparing…", "Preparando…", "Preparando…", "準備中…", "准备中…"],
        ["setup_installing"] = ["Installing…", "Instalando…", "Instalando…", "インストール中…", "正在安装…"],
        ["setup_failed"] = ["Could not install", "Não foi possível instalar", "No se pudo instalar", "インストールできませんでした", "无法安装"],
        ["back"] = ["Back", "Voltar", "Atrás", "戻る", "返回"],
        ["finish"] = ["Finish", "Concluir", "Finalizar", "完了", "完成"],
        ["setup_done"] = ["EmuHub installed!", "EmuHub instalado!", "¡EmuHub instalado!", "EmuHub をインストールしました！", "EmuHub 已安装！"],
        ["setup_done_text"] = [
            "Installed to:\n{0}\n\nOpen it from the shortcut and use 📚 Library to point to your ROM folders.",
            "Instalado em:\n{0}\n\nAbra pelo atalho e use 📚 Biblioteca para apontar suas pastas de ROMs.",
            "Instalado en:\n{0}\n\nÁbrelo desde el acceso directo y usa 📚 Biblioteca para indicar tus carpetas de ROMs.",
            "インストール先:\n{0}\n\nショートカットから起動し、📚 ライブラリで ROM フォルダを指定してください。",
            "安装位置：\n{0}\n\n通过快捷方式打开，并使用 📚 游戏库指定 ROM 文件夹。"],
        ["uninstall_window"] = ["Uninstall EmuHub", "Desinstalar EmuHub", "Desinstalar EmuHub", "EmuHub をアンインストール", "卸载 EmuHub"],
        ["uninstall_tagline"] = ["Remove the program from this computer.", "Remover o programa deste computador.", "Quitar el programa de este equipo.", "このコンピューターからプログラムを削除します。", "从此电脑中移除该程序。"],
        ["uninstall_wipe"] = [
            "Also delete library, covers, settings and emulators\n({0})",
            "Apagar também biblioteca, capas, configurações e emuladores\n({0})",
            "Eliminar también la biblioteca, carátulas, ajustes y emuladores\n({0})",
            "ライブラリ、カバー画像、設定、エミュレータも削除\n({0})",
            "同时删除游戏库、封面、设置和模拟器\n({0})"],
        ["uninstall_btn"] = ["Uninstall", "Desinstalar", "Desinstalar", "アンインストール", "卸载"],
        ["uninstall_title"] = ["Uninstall EmuHub?", "Desinstalar o EmuHub?", "¿Desinstalar EmuHub?", "EmuHub をアンインストールしますか？", "卸载 EmuHub？"],
        ["uninstall_text"] = [
            "The program and shortcuts will be removed. By default your ROMs are never touched and the data folder (library, covers and emulators) is kept.",
            "O programa e os atalhos serão removidos. Por padrão, suas ROMs nunca são tocadas e a pasta de dados (biblioteca, capas e emuladores) é mantida.",
            "Se eliminarán el programa y los accesos directos. Por defecto tus ROMs no se tocan y la carpeta de datos (biblioteca, carátulas y emuladores) se conserva.",
            "プログラムとショートカットを削除します。既定では ROM には触れず、データフォルダ（ライブラリ、カバー画像、エミュレータ）も残します。",
            "将移除程序和快捷方式。默认不会触碰你的 ROM，并保留数据文件夹（游戏库、封面和模拟器）。"],
        ["inst_no_payload"] = ["This file does not contain the installer.", "Este arquivo não contém o instalador.", "Este archivo no contiene el instalador.", "このファイルにはインストーラーが含まれていません。", "此文件不包含安装程序。"],
        ["inst_copying"] = ["Copying files…", "Copiando arquivos…", "Copiando archivos…", "ファイルをコピー中…", "正在复制文件…"],
        ["inst_running"] = ["EmuHub is open. Close it and try again.", "O EmuHub está aberto. Feche-o e tente de novo.", "EmuHub está abierto. Ciérralo e inténtalo de nuevo.", "EmuHub が起動中です。閉じてからもう一度お試しください。", "EmuHub 正在运行。请关闭后重试。"],
        ["inst_shortcuts"] = ["Creating shortcuts…", "Criando atalhos…", "Creando accesos directos…", "ショートカットを作成中…", "正在创建快捷方式…"],
        ["inst_registering"] = ["Registering with Windows…", "Registrando no Windows…", "Registrando en Windows…", "Windows に登録中…", "正在向 Windows 注册…"],
        ["inst_done"] = ["Done!", "Pronto!", "¡Listo!", "完了！", "完成！"],
        ["inst_description"] = ["EmuHub - emulator launcher", "EmuHub - launcher de emuladores", "EmuHub - lanzador de emuladores", "EmuHub - エミュレータランチャー", "EmuHub - 模拟器启动器"],
    };
}
