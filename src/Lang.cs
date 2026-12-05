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
            { "TipWatching",   new[] { "AppLinker - watching {0} link(s)", "AppLinker - 연결 {0}개 감시 중" } },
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
            { "MainHint",      new[] { "When the trigger program starts, AppLinker launches the linked program for you.",
                                       "트리거 프로그램이 켜지면 연결된 프로그램을 자동으로 같이 켜줍니다." } },
            { "ColName",       new[] { "Name", "이름" } },
            { "ColTrigger",    new[] { "Trigger", "트리거" } },
            { "ColLaunch",     new[] { "Launches", "같이 켤 프로그램" } },
            { "ColClose",      new[] { "Close too", "같이 닫기" } },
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
            { "ConfirmRemove", new[] { "Remove the link '{0}'?", "'{0}' 연결을 삭제할까요?" } },
            { "BarEmpty",      new[] { "No links yet. Click [Add...] to create one.", "아직 연결이 없습니다. [추가...]를 눌러 만들어 보세요." } },
            { "BarWatching",   new[] { "Watching {0} active link(s)", "활성 연결 {0}개 감시 중" } },
            { "BarPaused",     new[] { "Paused", "일시정지됨" } },
            { "SaveError",     new[] { "Could not save settings: {0}", "설정을 저장하지 못했습니다: {0}" } },
            { "StartupError",  new[] { "Could not change the startup setting: {0}", "시작 프로그램 설정을 바꾸지 못했습니다: {0}" } },

            // status column
            { "StatusDisabled",  new[] { "Off", "꺼짐" } },
            { "StatusPaused",    new[] { "Paused", "일시정지" } },
            { "StatusIdle",      new[] { "Waiting for trigger", "트리거 대기 중" } },
            { "StatusTriggerUp", new[] { "Trigger running", "트리거 실행 중" } },
            { "StatusPending",   new[] { "Launching in {0}s", "{0}초 후 실행" } },
            { "StatusLaunched",  new[] { "Launched (PID {0})", "실행함 (PID {0})" } },
            { "StatusLaunchedNoPid", new[] { "Launched", "실행함" } },
            { "StatusSkipped",   new[] { "Already running, skipped", "이미 실행 중이라 건너뜀" } },
            { "StatusError",     new[] { "Failed: {0}", "실행 실패: {0}" } },

            // edit dialog
            { "EditTitleAdd",  new[] { "Add link", "연결 추가" } },
            { "EditTitleEdit", new[] { "Edit link", "연결 편집" } },
            { "LblName",       new[] { "Name", "이름" } },
            { "LblTrigger",    new[] { "Trigger program", "트리거 프로그램" } },
            { "HintTrigger",   new[] { "AppLinker watches for this program. A file name such as notepad.exe is enough.",
                                       "이 프로그램이 켜지는 것을 감지합니다. notepad.exe 같은 파일 이름만 있으면 됩니다." } },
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
            { "LblCheckProc",  new[] { "Process to check", "실행 여부 확인용 프로세스" } },
            { "LblCloseProc",  new[] { "Process to close", "닫을 프로세스" } },
            { "HintAdvanced",  new[] { "Leave these empty in most cases. Some programs start through a launcher with a different name (e.g. Discord starts via Update.exe, but the real process is Discord). Enter the real process name here.",
                                       "대부분은 비워 두면 됩니다. 일부 프로그램은 이름이 다른 런처를 거쳐 켜집니다(예: 디스코드는 Update.exe로 켜지지만 실제 프로세스는 Discord). 그럴 때 실제 프로세스 이름을 적으세요." } },
            { "BtnPick",       new[] { "From running...", "실행 중에서..." } },
            { "BtnBrowse",     new[] { "Browse...", "찾아보기..." } },
            { "BtnOK",         new[] { "OK", "확인" } },
            { "BtnCancel",     new[] { "Cancel", "취소" } },
            { "ErrTrigger",    new[] { "Enter the trigger program.", "트리거 프로그램을 입력하세요." } },
            { "ErrLaunch",     new[] { "Enter the program to launch.", "같이 켤 프로그램을 입력하세요." } },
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
            { "PickSearch",    new[] { "Search:", "검색:" } },
            { "PickShowAll",   new[] { "Show background processes too", "창 없는 백그라운드 프로세스도 표시" } },
            { "PickColName",   new[] { "Process", "프로세스" } },
            { "PickColTitle",  new[] { "Window title", "창 제목" } },
            { "PickColPath",   new[] { "Path", "경로" } },
            { "PickRefresh",   new[] { "Refresh", "새로고침" } },
        };
    }
}
