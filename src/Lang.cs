using System;
using System.Collections.Generic;
using System.Globalization;

namespace AppLinker
{
    /// <summary>UI strings. Index 0 = English, 1 = Korean.</summary>
    static class L
    {
        static bool ko;

        public static bool IsKorean { get { return ko; } }

        /// <param name="pref">"auto", "ko" or "en"</param>
        public static void Init(string pref)
        {
            if (string.Equals(pref, "ko", StringComparison.OrdinalIgnoreCase)) ko = true;
            else if (string.Equals(pref, "en", StringComparison.OrdinalIgnoreCase)) ko = false;
            else ko = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";
        }

        public static string T(string key)
        {
            string[] v;
            if (M.TryGetValue(key, out v)) return ko ? v[1] : v[0];
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        static readonly Dictionary<string, string[]> M = new Dictionary<string, string[]>
        {
            // tray
            { "TipWatching",   new[] { "AppLinker - watching {0} item(s)", "AppLinker - {0}개 감시 중" } },
            { "TipPaused",     new[] { "AppLinker - paused", "AppLinker - 일시정지됨" } },
            { "MenuOpen",      new[] { "Open settings", "설정 열기" } },
            { "MenuPause",     new[] { "Pause watching", "감시 일시정지" } },
            { "MenuStartup",   new[] { "Run at Windows startup", "Windows 시작 시 실행" } },
            { "MenuLog",       new[] { "Open log", "로그 열기" } },
            { "MenuExit",      new[] { "Exit", "종료" } },
            { "TrayHint",      new[] { "AppLinker keeps watching from the tray. Right-click the tray icon to exit.",
                                       "AppLinker는 트레이에서 계속 감시합니다. 완전히 끄려면 트레이 아이콘을 우클릭하세요." } },
            { "ConfigLoadError", new[] { "The settings file could not be read and was backed up: {0}",
                                         "설정 파일을 읽지 못해 백업해 두고 새로 시작합니다: {0}" } },

            // main window
            { "MainTitle",     new[] { "AppLinker", "AppLinker" } },
            { "MainHint",      new[] { "Link: when the trigger starts, its programs start too.  Group: start any one of them and the rest start.",
                                       "연결: 트리거가 켜지면 연결된 프로그램들을 켭니다.   그룹: 아무거나 하나를 켜면 나머지를 켭니다." } },
            { "ColName",       new[] { "Name", "이름" } },
            { "ColKind",       new[] { "Type", "종류" } },
            { "ColPrograms",   new[] { "Programs", "프로그램" } },
            { "ColClose",      new[] { "Close too", "같이 닫기" } },
            { "KindLink",      new[] { "Link", "연결" } },
            { "KindGroup",     new[] { "Group", "그룹" } },
            { "MenuAddLink",   new[] { "Add link (trigger → programs)...", "연결 추가 (트리거 → 프로그램들)..." } },
            { "MenuAddGroup",  new[] { "Add group (any one → the rest)...", "그룹 추가 (아무거나 → 나머지)..." } },
            { "ColStatus",     new[] { "Status", "상태" } },
            { "BtnAdd",        new[] { "&Add...", "추가(&A)..." } },
            { "BtnEdit",       new[] { "&Edit...", "편집(&E)..." } },
            { "BtnRemove",     new[] { "&Remove", "삭제(&R)" } },
            { "BtnLog",        new[] { "Open &log", "로그 보기(&L)" } },
            { "BtnClose",      new[] { "Close", "닫기" } },
            { "ChkStartup",    new[] { "Start with Windows", "Windows 시작 시 자동 실행" } },
            { "ChkPause",      new[] { "Pause watching", "감시 일시정지" } },
            { "Yes",           new[] { "Yes", "예" } },
            { "No",            new[] { "No", "아니오" } },
            { "ConfirmRemove", new[] { "Remove '{0}'?", "'{0}'을(를) 삭제할까요?" } },
            { "BarEmpty",      new[] { "Nothing yet. Click [Add...] to create a link or a group.", "아직 아무것도 없습니다. [추가...]를 눌러 연결이나 그룹을 만들어 보세요." } },
            { "BarWatching",   new[] { "Watching {0} active item(s)", "켜진 항목 {0}개 감시 중" } },
            { "BarPaused",     new[] { "Paused", "일시정지됨" } },
            { "SaveError",     new[] { "Could not save settings: {0}", "설정을 저장하지 못했습니다: {0}" } },
            { "StartupError",  new[] { "Could not change the startup setting: {0}", "시작 프로그램 설정을 바꾸지 못했습니다: {0}" } },

            // status column
            { "StatusDisabled",  new[] { "Off", "꺼짐" } },
            { "StatusPaused",    new[] { "Paused", "일시정지" } },
            { "StatusIdle",      new[] { "Waiting for trigger", "트리거 대기 중" } },
            { "StatusTriggerUp", new[] { "Trigger running", "트리거 실행 중" } },
            { "StatusPending",   new[] { "Launching in {0}s", "{0}초 후 실행" } },
            { "StatusLaunchedList", new[] { "Launched: {0}", "실행함: {0}" } },
            { "StatusGroupIdle", new[] { "Waiting", "대기 중" } },
            { "StatusGroupRunning", new[] { "{0} of {1} running", "{1}개 중 {0}개 실행 중" } },
            { "StatusSkipped",   new[] { "Already running, skipped", "이미 실행 중이라 건너뜀" } },
            { "StatusError",     new[] { "Failed: {0}", "실행 실패: {0}" } },

            // edit dialog
            { "EditTitleAdd",  new[] { "Add link", "연결 추가" } },
            { "EditTitleEdit", new[] { "Edit link", "연결 편집" } },
            { "GroupTitleAdd", new[] { "Add group", "그룹 추가" } },
            { "GroupTitleEdit", new[] { "Edit group", "그룹 편집" } },
            { "LblName",       new[] { "Name", "이름" } },
            { "LblTrigger",    new[] { "Trigger program", "트리거 프로그램" } },
            { "HintTrigger",   new[] { "AppLinker watches for this program. A file name such as notepad.exe is enough.",
                                       "이 프로그램이 켜지는 것을 감지합니다. notepad.exe 같은 파일 이름만 있으면 됩니다." } },
            { "HintTriggerRow", new[] { "When this program starts, every program in the list below is started.",
                                        "이 프로그램이 켜지면 아래 목록의 프로그램을 모두 켭니다." } },
            { "BtnSetTrigger", new[] { "Set...", "설정..." } },
            { "TriggerNone",   new[] { "(not set yet)", "(아직 설정 안 함)" } },
            { "HintGroup",     new[] { "Start any one of these programs yourself and AppLinker starts the others that aren't running. Programs AppLinker started don't set the group off again.",
                                       "이 중 아무거나 직접 켜면, 꺼져 있는 나머지를 AppLinker가 켭니다. AppLinker가 켠 프로그램은 그룹을 다시 발동시키지 않습니다." } },
            { "LblLaunchList", new[] { "Programs to launch", "같이 켤 프로그램" } },
            { "LblMembers",    new[] { "Programs", "그룹 프로그램" } },
            { "ColProgName",   new[] { "Program", "프로그램" } },
            { "ColProgDelay",  new[] { "Delay (s)", "지연(초)" } },
            { "ColProgDetect", new[] { "Detected by", "감지 방법" } },
            { "ColProgLaunch", new[] { "Command", "실행 명령" } },
            { "BtnAddProg",    new[] { "Add...", "추가..." } },
            { "BtnUp",         new[] { "Move up", "위로" } },
            { "BtnDown",       new[] { "Move down", "아래로" } },
            { "TitleContains", new[] { "window \"{0}\"", "창 제목 \"{0}\"" } },
            { "ChkCloseGroup", new[] { "When the program you started exits, close the ones AppLinker started",
                                       "직접 켠 프로그램이 꺼지면, AppLinker가 켠 나머지도 같이 닫기" } },
            { "ErrGroupSize",  new[] { "A group needs at least two programs.", "그룹에는 프로그램이 2개 이상 필요합니다." } },
            { "ErrGroupSame",  new[] { "Two programs in this group are detected the same way, so AppLinker can't tell them apart. Set a different process or window title under 'How to tell it is running'.",
                                       "이 그룹에 같은 방법으로 감지되는 프로그램이 2개 있어 서로 구분할 수 없습니다. '켜졌는지 감지하는 방법'에서 프로세스나 창 제목을 다르게 정하세요." } },
            { "ErrTriggerForm", new[] { "Set the trigger program.", "트리거 프로그램을 설정하세요." } },

            // program dialog
            { "ProgTitleTrigger", new[] { "Trigger program", "트리거 프로그램" } },
            { "ProgTitleTarget",  new[] { "Program to launch", "같이 켤 프로그램" } },
            { "ProgTitleMember",  new[] { "Group program", "그룹 프로그램" } },
            { "LblLabel",      new[] { "Display name", "표시 이름" } },
            { "CueLabel",      new[] { "(filled in automatically)", "(비우면 자동으로 채움)" } },
            { "LblLaunchOne",  new[] { "Program to launch", "실행할 프로그램" } },
            { "LblTitle",      new[] { "Window title contains", "창 제목에 포함" } },
            { "BtnPickWindow", new[] { "From windows...", "창에서 고르기..." } },
            { "HintTitle",     new[] { "Optional. For apps without a process of their own (e.g. Overwolf apps such as MetaTFT): the program counts as running while a window whose title contains this text is open. Part of the title is enough.",
                                       "선택 사항. 자기 프로세스가 없는 앱(예: MetaTFT 같은 오버울프 앱)용입니다. 제목에 이 글자가 들어간 창이 떠 있는 동안 켜진 것으로 봅니다. 제목 일부만 적어도 됩니다." } },
            { "GrpDetectMember", new[] { "How to tell it is running", "켜졌는지 감지하는 방법" } },
            { "CueProcess",    new[] { "(empty: the program to launch)", "(비우면 실행할 프로그램 이름)" } },
            { "HintDetectMember", new[] { "Leave empty for normal programs. Games started through a launcher: enter the game's real process (e.g. TFTClient-Win64-Shipping). Apps without a process of their own (Overwolf apps): use the window title, together with the process that owns the window (Overwolf) so a browser tab with the same name doesn't count. 'From windows...' fills in both.",
                                          "일반 프로그램은 비워 두면 됩니다. 런처로 켜는 게임은 실제 게임 프로세스(예: TFTClient-Win64-Shipping)를 적으세요. 자기 프로세스가 없는 앱(오버울프 앱)은 창 제목을 쓰고, 같은 이름의 브라우저 탭과 헷갈리지 않게 창 주인 프로세스(Overwolf)도 같이 적으세요. '창에서 고르기'를 쓰면 둘 다 채워집니다." } },
            { "ErrDetectUrl",  new[] { "This program is started from a URL, so AppLinker can't tell when it runs. Enter its process name or window title under 'How to tell it is running'.",
                                       "주소(URL)로 켜는 프로그램이라 켜졌는지 알 수 없습니다. '켜졌는지 감지하는 방법'에 프로세스 이름이나 창 제목을 적으세요." } },
            { "ErrLaunchPath", new[] { "Enter the program to launch.", "실행할 프로그램을 입력하세요." } },
            { "LblLaunch",     new[] { "Program to launch", "같이 켤 프로그램" } },
            { "LblArgs",       new[] { "Arguments", "실행 인자" } },
            { "LblWorkDir",    new[] { "Working folder", "작업 폴더" } },
            { "CueOptional",   new[] { "(optional)", "(선택 사항)" } },
            { "CueWorkDir",    new[] { "(optional, default: the program's folder)", "(선택 사항, 비우면 프로그램이 있는 폴더)" } },
            { "CueName",       new[] { "(optional, filled in automatically)", "(선택 사항, 비우면 자동으로 채움)" } },
            { "LblWindow",     new[] { "Window", "창 상태" } },
            { "WinNormal",     new[] { "Normal", "보통" } },
            { "WinMinimized",  new[] { "Minimized", "최소화" } },
            { "WinMaximized",  new[] { "Maximized", "최대화" } },
            { "WinHidden",     new[] { "Hidden", "숨김" } },
            { "LblDelay",      new[] { "Delay (seconds)", "실행 지연(초)" } },
            { "ChkSkip",       new[] { "Don't launch if it is already running", "이미 실행 중이면 새로 켜지 않기" } },
            { "ChkCloseWith",  new[] { "Close it when the trigger exits (only if AppLinker launched it)",
                                       "트리거가 꺼지면 같이 닫기 (AppLinker가 켠 경우에만)" } },
            { "GrpAdvanced",   new[] { "Advanced: for programs started through a launcher", "고급: 런처를 거쳐 켜지는 프로그램용" } },
            { "LblCheckProc",  new[] { "Process to check", "감지할 프로세스" } },
            { "LblCloseProc",  new[] { "Process to close", "닫을 프로세스" } },
            { "HintAdvanced",  new[] { "Leave these empty in most cases. Some programs start through a launcher with a different name (e.g. Discord starts via Update.exe, but the real process is Discord). Enter the real process name here. Apps without a process of their own (Overwolf apps) can be detected by window title.",
                                       "대부분은 비워 두면 됩니다. 일부 프로그램은 이름이 다른 런처를 거쳐 켜집니다(예: 디스코드는 Update.exe로 켜지지만 실제 프로세스는 Discord). 그럴 때 실제 프로세스 이름을 적으세요. 자기 프로세스가 없는 앱(오버울프 앱)은 창 제목으로 감지할 수 있습니다." } },
            { "BtnPick",       new[] { "From running...", "실행 중에서..." } },
            { "BtnBrowse",     new[] { "Browse...", "찾아보기..." } },
            { "BtnOK",         new[] { "OK", "확인" } },
            { "BtnCancel",     new[] { "Cancel", "취소" } },
            { "ErrTrigger",    new[] { "Enter the trigger program or a window title.", "트리거 프로그램이나 창 제목을 입력하세요." } },
            { "ErrLaunch",     new[] { "Add at least one program to launch.", "같이 켤 프로그램을 하나 이상 추가하세요." } },
            { "ErrSame",       new[] { "The trigger and the launched program are the same process. Pick a different program.",
                                       "트리거와 같이 켤 프로그램이 같은 프로세스입니다. 다른 프로그램을 고르세요." } },
            { "WarnMissing",   new[] { "The file '{0}' was not found. Save anyway?", "'{0}' 파일을 찾을 수 없습니다. 그래도 저장할까요?" } },
            { "FilterLaunch",  new[] { "Programs and shortcuts (*.exe;*.lnk;*.url)|*.exe;*.lnk;*.url|All files (*.*)|*.*",
                                       "프로그램·바로가기 (*.exe;*.lnk;*.url)|*.exe;*.lnk;*.url|모든 파일 (*.*)|*.*" } },
            { "FilterTrigger", new[] { "Programs and shortcuts (*.exe;*.lnk)|*.exe;*.lnk|All files (*.*)|*.*",
                                       "프로그램·바로가기 (*.exe;*.lnk)|*.exe;*.lnk|모든 파일 (*.*)|*.*" } },
            { "HintLaunch",    new[] { "Tip: picking a shortcut (.lnk / .url) also fills in its arguments. Use the desktop shortcut for apps that run inside another program, such as Overwolf apps or Steam games.",
                                       "팁: 바로가기(.lnk / .url)를 고르면 실행 인수까지 자동으로 채워집니다. 오버울프 앱·스팀 게임처럼 다른 프로그램 안에서 켜지는 앱은 바탕화면 바로가기를 고르세요." } },
            { "ErrShortcut",   new[] { "Couldn't read the shortcut '{0}'.", "바로가기 '{0}'을(를) 읽을 수 없습니다." } },
            { "ErrShortcutTrigger", new[] { "This shortcut doesn't point to a program (.exe), so it can't be watched. Pick the program itself, or use \"From running...\".",
                                            "이 바로가기는 프로그램(.exe)을 가리키지 않아 감시할 수 없습니다. 프로그램 자체를 고르거나 '실행 중에서...'를 쓰세요." } },

            // process picker
            { "PickTitle",     new[] { "Pick a running program", "실행 중인 프로그램에서 선택" } },
            { "PickWindowTitle", new[] { "Pick an open window", "열려 있는 창에서 선택" } },
            { "PickSearch",    new[] { "Search:", "검색:" } },
            { "PickShowAll",   new[] { "Show background processes too", "창 없는 백그라운드 프로세스도 표시" } },
            { "PickColName",   new[] { "Process", "프로세스" } },
            { "PickColTitle",  new[] { "Window title", "창 제목" } },
            { "PickColPath",   new[] { "Path", "경로" } },
            { "PickRefresh",   new[] { "Refresh", "새로고침" } },
        };
    }
}
