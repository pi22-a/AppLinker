# AppLinker

**[한국어](#한국어) | [English](#english)**

---

## 한국어

어떤 프로그램이 켜지면 다른 프로그램들을 자동으로 같이 켜주는 작은 Windows 트레이 앱입니다.

- **연결** — 트리거 프로그램이 켜지면, 연결해 둔 프로그램 **여러 개**를 켭니다.
  예: 게임을 켜면 디스코드와 전적 앱 켜기 / 작업 툴을 켜면 메신저 켜기
- **그룹** — 묶어 둔 프로그램 중 **아무거나 하나**를 켜면 나머지를 켭니다.
  예: TFT를 켜도, MetaTFT를 켜도 둘 다 켜지게

![설정 창](docs/main-ko.png)

### 특징
- **설치 필요 없음** — exe 하나. Windows 10/11에 기본 내장된 .NET Framework 4.8로 실행됩니다.
- 트레이에 상주하며 2초마다 확인 (CPU 사용량 거의 없음)
- 프로그램마다 **지연 실행**, **이미 켜져 있으면 건너뛰기**, **같이 닫기**
- 같이 닫기는 **AppLinker가 직접 켠 프로그램만** 닫습니다. 원래 켜 두었던 창은 건드리지 않습니다.
- 바로가기(`.lnk` / `.url`)를 고르면 실행 인수까지 자동으로 채움 — 오버울프 앱, 스팀 게임도 OK
- 자기 프로세스가 없는 앱(오버울프 앱 등)은 **창 제목으로 감지**
- Windows 시작 시 자동 실행 (관리자 권한 불필요)
- 한국어 / 영어 UI (Windows 언어에 따라 자동)

### 사용법
1. [Releases](../../releases)에서 `AppLinker.exe`를 받아 원하는 폴더에 둡니다.
2. 실행하면 설정 창이 뜹니다. **추가...** → **연결 추가** 또는 **그룹 추가** 를 고릅니다.
3. **연결**: 트리거 프로그램을 **설정...** 하고, 같이 켤 프로그램을 **추가...** 합니다(여러 개 가능).
4. **그룹**: 묶을 프로그램을 2개 이상 **추가...** 합니다.
5. 필요하면 **Windows 시작 시 자동 실행** 을 체크합니다.
6. 창을 닫아도 트레이에서 계속 감시합니다. 완전히 끄려면 트레이 아이콘 우클릭 → **종료**.

![연결 편집 창](docs/edit-ko.png)

### 그룹은 이렇게 동작합니다
![그룹 편집 창](docs/group-ko.png)

- 그룹의 프로그램 중 하나를 **직접** 켜면, 꺼져 있는 나머지를 켭니다.
- **AppLinker가 켠 프로그램은 그룹을 다시 발동시키지 않습니다**(서로 계속 켜는 일이 없음).
- AppLinker를 켤 때 이미 켜져 있던 프로그램으로는 발동하지 않습니다. 디스코드처럼 늘 켜 두는 프로그램을 넣어도 됩니다.
- **같이 닫기**를 켜면, 직접 켠 프로그램이 꺼질 때 AppLinker가 켠 나머지를 닫습니다.

### 프로그램 하나 설정하기
![프로그램 편집 창](docs/program-ko.png)

- **실행할 프로그램**: `실행 중에서...` 로 고르거나, `찾아보기...` 로 exe 또는 **바탕화면 바로가기**를 고릅니다.
  MetaTFT 같은 오버울프 앱이나 스팀 게임은 전용 exe가 없고 `OverwolfLauncher.exe -launchapp ...`, `steam://rungameid/...` 처럼
  **실행기 + 인수**로 켜집니다. 바로가기를 고르면 경로·인수·작업 폴더가 자동으로 채워집니다.
- **켜졌는지 감지하는 방법** (대부분은 비워 두면 됩니다)
  - **감지할 프로세스**: 런처로 켜는 프로그램은 실제 프로세스 이름을 적습니다.
    예: TFT는 라이엇 클라이언트로 켜지만 실제 게임은 `TFTClient-Win64-Shipping`, 디스코드는 `Update.exe`로 켜지만 실제는 `Discord`
  - **창 제목에 포함**: 자기 프로세스가 없는 앱용입니다. MetaTFT는 오버울프 안에서 돌아서, 프로세스 `Overwolf` + 창 제목 `MetaTFT` 로 감지합니다.
    `창에서 고르기...` 를 쓰면 둘 다 채워집니다.
  - **닫을 프로세스**: "같이 닫기" 때 닫을 이름(비우면 AppLinker가 켠 것을 닫음)
- 그룹에서는 "켜졌는지"가 중요합니다. 스팀처럼 주소(URL)로 켜는 프로그램은 감지할 프로세스나 창 제목을 꼭 적어야 합니다.

### 알아 둘 점 (런처를 거치는 게임)
- 라이엇·배틀넷·스팀·에픽 게임은 런처를 거쳐 켜집니다. 런처가 **로그인 유지** 상태여야 바로 게임까지 넘어갑니다.
- 예: TFT를 켜는 명령 — `RiotClientServices.exe --launch-product=teamfighttactics --launch-patchline=live`
- 관리자 권한이 필요한 프로그램은 켤 때마다 UAC 확인 창이 뜹니다.

### 처음 실행할 때 "Windows의 PC 보호" 창이 뜨면
코드 서명 인증서가 없는 개인 제작 프로그램이라 SmartScreen 경고가 뜰 수 있습니다.
**추가 정보 → 실행** 을 누르면 됩니다. 소스 코드는 이 저장소에 모두 공개돼 있고, 직접 빌드할 수도 있습니다(아래 참고).

### 설정·로그 위치
- 기본: `%APPDATA%\AppLinker\config.json`, `applinker.log`
- **포터블 모드**: exe와 같은 폴더에 `config.json`이 있으면 그 파일을 씁니다(USB 등에 들고 다닐 때).
- 로그는 설정 창의 **로그 보기** 로 열 수 있습니다.
- 1.0.x 버전의 설정은 처음 실행할 때 자동으로 새 형식으로 바뀝니다.

### 삭제
1. **Windows 시작 시 자동 실행** 체크를 끕니다.
2. 트레이 아이콘 우클릭 → **종료**.
3. `AppLinker.exe`와 `%APPDATA%\AppLinker` 폴더를 지웁니다.

---

## English

A tiny Windows tray app that starts programs together.

- **Link** — when a *trigger* program starts, AppLinker launches **one or more** programs you linked to it.
  e.g. start Discord and a stats app when a game starts
- **Group** — start **any one** of the grouped programs and AppLinker starts the rest.
  e.g. start TFT *or* MetaTFT and both come up

![Settings window](docs/main-en.png)

### Features
- **No install** — a single exe running on .NET Framework 4.8, which ships with Windows 10/11.
- Lives in the tray and checks every 2 seconds (negligible CPU).
- Per program: **delay**, **skip if already running**, **close together**.
- "Close too" only closes what **AppLinker itself launched**; windows you opened yourself are left alone.
- Picking a shortcut (`.lnk` / `.url`) fills in its arguments too — works for Overwolf apps and Steam games.
- Apps without a process of their own (Overwolf apps) can be **detected by window title**.
- Start with Windows (per user, no admin rights).
- English / Korean UI, chosen from the Windows display language.

### Usage
1. Download `AppLinker.exe` from [Releases](../../releases) and put it anywhere.
2. Run it, click **Add...** and choose **Add link** or **Add group**.
3. **Link**: **Set...** the trigger program, then **Add...** the programs to launch (as many as you like).
4. **Group**: **Add...** two or more programs.
5. Tick **Start with Windows** if you want it running all the time.
6. Closing the window keeps AppLinker running in the tray. Right-click the tray icon → **Exit** to quit.

![Edit link dialog](docs/edit-en.png)

### How groups work
![Edit group dialog](docs/group-en.png)

- Start one of the programs **yourself** and AppLinker starts the others that aren't running.
- **Programs AppLinker started don't set the group off again** (no ping-pong).
- Programs already running when AppLinker starts don't set it off either, so an always-on app such as Discord is fine in a group.
- With **close together**, when the program you started exits, the ones AppLinker started are closed.

### Setting up one program
![Program dialog](docs/program-en.png)

- **Program to launch**: pick it with `From running...`, or use `Browse...` to pick an exe or a **desktop shortcut**.
  Overwolf apps such as MetaTFT and Steam games have no exe of their own; they start as a **launcher with arguments**
  (`OverwolfLauncher.exe -launchapp ...`, `steam://rungameid/...`). Picking the shortcut fills in path, arguments and working folder.
- **How to tell it is running** (leave empty in most cases)
  - **Process to check**: for programs started through a launcher, the real process.
    e.g. TFT starts through the Riot Client but runs as `TFTClient-Win64-Shipping`; Discord starts via `Update.exe` but runs as `Discord`.
  - **Window title contains**: for apps without a process of their own. MetaTFT runs inside Overwolf, so it is detected as
    process `Overwolf` + window title `MetaTFT`. `From windows...` fills in both.
  - **Process to close**: what "close together" closes (empty: what AppLinker launched).
- In a group, detection matters: programs started from a URL (Steam) need a process or window title.

### Good to know (games started through a launcher)
- Riot, Battle.net, Steam and Epic games start through their launcher, which must be **signed in** to go straight into the game.
- e.g. starting TFT: `RiotClientServices.exe --launch-product=teamfighttactics --launch-patchline=live`
- Programs that need admin rights show a UAC prompt every time they are started.

### "Windows protected your PC"
The exe is not code-signed, so SmartScreen may warn on first run. Click **More info → Run anyway**.
All source code is in this repository and you can build it yourself.

### Settings and log
- Default: `%APPDATA%\AppLinker\config.json` and `applinker.log`
- **Portable mode**: if a `config.json` sits next to the exe, that file is used instead.
- Settings from 1.0.x are converted automatically on first run.

### Uninstall
Untick **Start with Windows**, exit from the tray menu, then delete the exe and `%APPDATA%\AppLinker`.

---

## Build from source / 소스에서 빌드

Uses the C# compiler that ships with Windows. No Visual Studio or .NET SDK needed.
Windows 기본 내장 C# 컴파일러를 사용합니다. Visual Studio나 .NET SDK가 필요 없습니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 [-OutDir <folder>]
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
