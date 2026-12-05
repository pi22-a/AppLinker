# AppLinker

**[한국어](#한국어) | [English](#english)**

---

## 한국어

어떤 프로그램(트리거)이 켜지면, 연결해 둔 다른 프로그램을 자동으로 같이 켜주는 작은 Windows 트레이 앱입니다.

예: 게임을 켜면 디스코드도 켜기 / 작업 툴을 켜면 메신저도 켜기 / 녹화 프로그램을 켜면 오디오 믹서도 켜기

![설정 창](docs/main-ko.png)

### 특징
- **설치 필요 없음** — exe 하나. Windows 10/11에 기본 내장된 .NET Framework 4.8로 실행됩니다.
- 트레이에 상주하며 2초마다 확인 (CPU 사용량 거의 없음)
- 트리거가 켜진 뒤 **지연 실행**, **이미 켜져 있으면 건너뛰기**, **트리거가 꺼지면 같이 닫기**
- 같이 닫기는 **AppLinker가 직접 켠 프로그램만** 닫습니다. 원래 켜 두었던 창은 건드리지 않습니다.
- 실행 중인 프로그램 목록에서 골라서 등록
- Windows 시작 시 자동 실행 (관리자 권한 불필요)
- 한국어 / 영어 UI (Windows 언어에 따라 자동)

### 사용법
1. [Releases](../../releases)에서 `AppLinker.exe`를 받아 원하는 폴더에 둡니다.
2. 실행하면 설정 창이 뜹니다. **추가...** 를 누릅니다.
3. **트리거 프로그램**: 감시할 프로그램. `실행 중에서...` 로 고르거나 `notepad.exe`처럼 파일 이름만 적어도 됩니다.
4. **같이 켤 프로그램**: 자동으로 켤 프로그램의 경로. `찾아보기...` 로 exe나 **바로가기**를 고르면 됩니다.
5. 필요하면 **Windows 시작 시 자동 실행** 을 체크합니다.
6. 창을 닫아도 트레이에서 계속 감시합니다. 완전히 끄려면 트레이 아이콘 우클릭 → **종료**.

![연결 추가 창](docs/edit-ko.png)

### 바로가기로 켜는 앱 (오버울프 앱, 스팀 게임 등)
MetaTFT 같은 오버울프 앱이나 스팀 게임은 전용 exe가 따로 없고, 바로가기가 `OverwolfLauncher.exe -launchapp ...`, `steam://rungameid/...` 처럼 **실행기 + 인수**로 켭니다.
**같이 켤 프로그램**의 `찾아보기...` 에서 바탕화면 바로가기(`.lnk` / `.url`)를 고르면 경로·실행 인수·작업 폴더가 자동으로 채워집니다.

### 런처를 거쳐 켜지는 프로그램
디스코드처럼 `Update.exe` 같은 런처가 실제 프로그램을 띄우고 바로 종료되는 경우가 있습니다.
이럴 때는 **고급** 칸에 실제 프로세스 이름(예: `Discord`)을 적으세요.
- **실행 여부 확인용 프로세스**: "이미 켜져 있나" 판단에 쓸 이름
- **닫을 프로세스**: "같이 닫기" 때 닫을 이름

### 처음 실행할 때 "Windows의 PC 보호" 창이 뜨면
코드 서명 인증서가 없는 개인 제작 프로그램이라 SmartScreen 경고가 뜰 수 있습니다.
**추가 정보 → 실행** 을 누르면 됩니다. 소스 코드는 이 저장소에 모두 공개돼 있고, 직접 빌드할 수도 있습니다(아래 참고).

### 설정·로그 위치
- 기본: `%APPDATA%\AppLinker\config.json`, `applinker.log`
- **포터블 모드**: exe와 같은 폴더에 `config.json`이 있으면 그 파일을 씁니다(USB 등에 들고 다닐 때).
- 로그는 설정 창의 **로그 보기** 로 열 수 있습니다.

### 삭제
1. **Windows 시작 시 자동 실행** 체크를 끕니다.
2. 트레이 아이콘 우클릭 → **종료**.
3. `AppLinker.exe`와 `%APPDATA%\AppLinker` 폴더를 지웁니다.

---

## English

A tiny Windows tray app: when a *trigger* program starts, AppLinker launches the program you linked to it.

e.g. start Discord when a game starts / start your messenger when your work tool starts

![Settings window](docs/main-en.png)

### Features
- **No install** — a single exe running on .NET Framework 4.8, which ships with Windows 10/11.
- Lives in the tray and checks every 2 seconds (negligible CPU).
- **Delay**, **skip if already running**, **close it when the trigger exits**.
- "Close too" only closes what **AppLinker itself launched**; windows you opened yourself are left alone.
- Pick programs from the list of running processes.
- Start with Windows (per user, no admin rights).
- English / Korean UI, chosen from the Windows display language.

### Usage
1. Download `AppLinker.exe` from [Releases](../../releases) and put it anywhere.
2. Run it and click **Add...**.
3. **Trigger program**: the program to watch. Pick it with `From running...` or just type a file name such as `notepad.exe`.
4. **Program to launch**: the full path of the program to start. Use `Browse...` to pick an exe or a **shortcut**.
5. Tick **Start with Windows** if you want it running all the time.
6. Closing the window keeps AppLinker running in the tray. Right-click the tray icon → **Exit** to quit.

![Add link dialog](docs/edit-en.png)

### Apps started from a shortcut (Overwolf apps, Steam games, ...)
Overwolf apps such as MetaTFT and Steam games have no exe of their own; their shortcut runs a **launcher with arguments**,
e.g. `OverwolfLauncher.exe -launchapp ...` or `steam://rungameid/...`.
Pick the desktop shortcut (`.lnk` / `.url`) with `Browse...` under **Program to launch** and the path, arguments and working folder are filled in for you.

### Programs started through a launcher
Some programs (e.g. Discord via `Update.exe`) start through a launcher that exits right away.
Enter the real process name (e.g. `Discord`) in the **Advanced** fields:
- **Process to check** — used for "already running?"
- **Process to close** — closed by "close it when the trigger exits"

### "Windows protected your PC"
The exe is not code-signed, so SmartScreen may warn on first run. Click **More info → Run anyway**.
All source code is in this repository and you can build it yourself.

### Settings and log
- Default: `%APPDATA%\AppLinker\config.json` and `applinker.log`
- **Portable mode**: if a `config.json` sits next to the exe, that file is used instead.

### Uninstall
Untick **Start with Windows**, exit from the tray menu, then delete the exe and `%APPDATA%\AppLinker`.

---

## Build from source / 소스에서 빌드

Uses the C# compiler that ships with Windows. No Visual Studio or .NET SDK needed.
Windows 기본 내장 C# 컴파일러를 사용합니다. Visual Studio나 .NET SDK가 필요 없습니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1
```

Output: `dist\AppLinker.exe`

| Path | Contents |
|---|---|
| `src/` | C# sources (WinForms, C# 5) |
| `assets/` | icon, application manifest (DPI aware, asInvoker) |
| `tools/make-icon.ps1` | regenerates `assets/app.ico` |

Command line: `AppLinker.exe [--tray] [--lang=en|ko]`

## License

[MIT](LICENSE)
