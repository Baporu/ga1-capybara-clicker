# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 게임

세로 화면(1080×2400) 2D 클리커다. 카피바라를 눌러 골드를 벌고, 골드로 업그레이드를 산다. Unity 6000.3.22f1과 URP 2D Renderer를 기준으로 하며, 씬은 `Assets/00_Scene/GameScene.unity` 하나다.

## 범위

- 만드는 것: 카피바라 클릭, 오리 자동 공격, 골드와 젬, 손맛 연출과 대미지 플로터, 업그레이드 5종, 이메일 로그인과 회원가입, 출석체크 7칸, 게임 서버 저장
- 만들지 않는 것: 피버, 동료 3종과 동료 탭, 상점·결제·광고, 룰렛·퀘스트, 랭킹·공지·펀챗, 소셜 로그인, 보너스 카피바라, 통계 화면
- 요청에 없는 기능은 추가하지 않는다.

## 용어

| 기획의 말 | 코드 이름 |
| --- | --- |
| 카피바라 | Capybara |
| 오리의 자동 공격 | AutoClicker |
| 골드·젬 | CurrencyType.Gold, CurrencyType.Gem |
| 재화 | Currency |
| 클릭 파워·자동 파워 | ClickPower, AutoPower |
| 업그레이드 | UpgradeType, UpgradeSpec |
| 계정 | Account, PlayerId |
| 출석 | AttendanceManager |

## 파일 자리

- 새 에셋은 `Assets` 아래의 기존 번호 폴더에 둔다. 스크립트는 `01_Script`, 기획 값은 `07_Data`, 애니메이션은 `04_Animation`, 오디오는 `05_Audio`, 폰트는 `06_Font`, 스프라이트는 `03_Sprite`에 둔다.
- 프리팹은 `02_Prefab`의 `Ingame`(Stage, Capybara, Duck, DamageFloater)과 `UI`(HUD, UI_UpgradeItem, UI_Login, UI_AttendancePopup)로 나눈다.
- `04_Animation`의 클립과 Animator Controller는 요청 없이 고치지 않는다.
- GameScene의 Hierarchy는 `--- Manager ---`, `--- Click ---`, `--- Game ---`, `--- UI ---` 네 묶음이다. 새 오브젝트도 맞는 묶음 아래에 둔다. Main Camera와 Global Light 2D는 묶음 밖에, BGM은 Manager 아래에, EventSystem은 UI 아래에 있다.
- Stage, Capybara, Duck 프리팹은 `--- Game ---` 아래에 있다. Capybara의 루트에 Box Collider 2D가 있고 자식 Visual에 Sprite Renderer와 Animator가 있다.
- Unity가 생성한 파일과 폴더(`*.csproj`, `*.sln`, `Library`, `Temp`, `Logs`, `UserSettings`)는 손으로 고치지 않는다. 씬·프리팹 수정과 에셋 이동은 Unity Editor에서 하고 `.meta` 파일은 에셋과 함께 관리한다.

## 인게임 구조

클릭 한 번이 골드와 연출로 이어지는 흐름은 아래와 같다. 새 기능은 이 흐름에 맞춰 붙인다.

```
Clicker (손 클릭)  ─┐
                    ├─> Capybara.Hit(damage, position, ClickType)
AutoClicker (오리) ─┘        ├─> GameManager.AddGold(damage) ─> OnCurrencyChanged ─> UI_Currency
                             └─> FeedbackContainer.PlayAll(ClickInfo) ─> IFeedback들
```

| 클래스 | 폴더 (`01_Script` 아래) | 역할 |
| --- | --- | --- |
| Clicker | `Ingame/Click` | `Pointer.current` 누름을 월드 좌표로 바꿔 `Physics2D.OverlapPoint`로 Capybara를 찾고 `ClickPower`로 `Hit`을 부른다. ClickType은 Manual |
| AutoClicker | `Ingame/Click` | `_interval`마다 `AutoPower`로 `Hit`을 부른다. ClickType은 Auto |
| ClickInfo, ClickType | `Ingame/Click` | 한 번의 클릭 정보(대미지, 위치, 종류)를 담는 구조체와 열거형. 연출은 이 값만 보고 재생한다 |
| Capybara | `Ingame/Capybara` | `Hit`에서 0 이하 대미지를 거르고, 골드를 더하고, 자식 `IFeedback`을 모아 둔 `FeedbackContainer`로 연출을 재생한다 |
| IFeedback, FeedbackContainer | `Ingame/Feedback` | 피격 연출의 인터페이스(`Play(ClickInfo)`)와 이를 한 번에 재생하는 묶음 |
| 피드백 구현체 | `Ingame/Feedback` | ScaleFeedback, FlashFeedback, SoundFeedback, CameraShakeFeedback, DamageFloaterFeedback, EffectFeedback |
| DamageFloater | `Ingame/DamageFloater` | 대미지 숫자 프리팹. DOTween으로 튀어나오고 떠오르며 흐려진 뒤 풀로 반납한다 |
| IFactory, PooledPrefabFactory, PooledObject | `Core/Pool` | 프리팹을 `ObjectPool`로 꺼내 주는 팩토리와 반납·재사용 초기화를 맡는 컴포넌트 |
| GameManager | `Outgame` | 클릭 파워, 자동 파워, 골드, 젬을 가진 싱글톤. 재화가 바뀌면 `OnCurrencyChanged`만 발생시킨다 |

- 대미지는 모두 `Capybara.Hit(ClickInfo)` 한 곳으로 들어간다. 입력을 받는 클래스는 `ClickInfo`를 만들어 `Hit`에 넘기기만 하고, 골드를 직접 바꾸거나 연출을 직접 부르지 않는다.
- 골드는 `GameManager.AddGold`로만 바꾼다. 화면은 `OnCurrencyChanged`를 구독해 바뀔 때만 다시 그리고, `Update`에서 값을 읽지 않는다.
- 새 연출을 추가할 때는 `IFeedback` 구현 컴포넌트를 더하고 `Capybara`, `FeedbackContainer`, `IFeedback`을 고치지 않는다. 순서는 `add-feedback` Skill을 따른다.
- 화면에 보이는 큰 숫자는 `ToFormattedString()`으로 적는다.
- C# 파일을 만들거나 고친 뒤에는 `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 돌려 통과시킨다.

## UI

- 제공 UI 프리팹과 자식 이름을 그대로 사용한다. 코드로 UI를 새로 만들지 않는다.
- uGUI와 TextMeshPro를 사용한다. 기본 TMP 글꼴 대신 `Assets/06_Font`의 LILITAONE-REGULAR와 ONE-Mobile-POP SDF 에셋을 쓰고 세로 화면에서 배치를 확인한다.

## 입력

- 신형 Input System만 쓴다(`ProjectSettings`의 Active Input Handling도 Input System Package 전용이다). 누름은 `Pointer.current`로 받고 `Input.GetMouseButtonDown`은 쓰지 않는다.
- 액션 파일은 `Assets/Settings/InputSystem_Actions.inputactions`다. uGUI의 EventSystem에는 `InputSystemUIInputModule`을 쓰며, 씬의 EventSystem이 이미 그렇게 되어 있다.

## 코드 규칙

Microsoft .NET 코딩 컨벤션을 따른다.

| 대상 | 규칙 | 예 |
| --- | --- | --- |
| 클래스·메서드·프로퍼티·이벤트 | PascalCase | Capybara, Hit, ClickPower |
| private 필드 | _camelCase | _clickPower |
| 매개변수·지역 변수 | camelCase | damage |
| const·static readonly | PascalCase | MaxLevel |
| 인터페이스 | I + PascalCase | IFeedback |
| 들여쓰기 | 공백 4칸 | |
| 중괄호 | 새 줄에서 연다 | |

Unity에서 더 지키는 것:

- 인스펙터로 내보낼 필드는 `[SerializeField] private _camelCase`로 쓴다. public 필드를 쓰지 않는다.
- Awake, Update 같은 Unity 메서드에도 private을 적는다.
- 코드에 한국어 주석을 단다. 클래스 위에 무엇을 하는 클래스인지 한 줄, 메서드 안에는 단계마다 한 줄을 적는다.
- 클래스 안에서 변수(필드·프로퍼티) 선언이 끝나면 빈 줄 두 줄을 띄우고 첫 메서드를 시작한다. (개인 코드 스타일)
- 싱글톤은 `Assets/01_Script/Core/SingletonBehaviour<T>`를 상속해서 구현한다. `Instance`와 중복 제거 로직을 직접 쓰지 않는다. `Awake`가 필요하면 `override`하고 `base.Awake()`를 먼저 호출한다.
- 매니저는 UI를 몰라야 한다. 매니저는 UI 클래스를 참조하지 않고, 데이터가 바뀌면 `event`/`Action`(예: `OnCurrencyChanged`)만 발생시킨다. UI가 그 이벤트를 구독해서 스스로 갱신한다.

## Git

커밋 메시지는 `type: 설명` 형식이어야 한다. `.husky/commit-msg` 훅이 검사하며, 허용 type은 `asset|build|chore|ci|docs|feat|fix|perf|refactor|revert|style|test`이고 `(scope)`와 `!`는 선택이다. 기존 커밋은 한국어 설명을 쓴다. 형식이 틀리면 훅이 "커밋 메시지는 'type: 설명' 형식이어야 합니다."를 출력하고 커밋을 막는다.

커밋 메시지는 첫 줄에 `type: 한 줄 요약`, 그 다음에 빈 줄 하나, 그 다음 줄에 구현 또는 변경 사항 요약을 적는다.
커밋 전에 `.husky/pre-commit` 훅이 코드 규칙을 검사한다.

- 명령은 `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`이다. `Tools/Lint/Lint.csproj`는 `Assets/01_Script` 아래 `.cs`만 모아 검사하는 전용 프로젝트이며 빌드에는 쓰지 않는다.
- 규칙은 루트 `.editorconfig`에 있고 `Assets/01_Script/**.cs`에만 적용된다. 공백 4칸 들여쓰기, 새 줄 중괄호, 접근 제한자 명시(IDE0040), private 필드 `_camelCase`, private const·static readonly PascalCase(IDE1006)를 어기면 warning이라 커밋이 막힌다.
- 막히면 `dotnet format Tools/Lint/Lint.csproj --severity warn`으로 자동 수정한 뒤 다시 커밋한다. 이름 규칙 위반은 자동 수정이 안 될 수 있어 직접 고친다.
- 훅은 Husky.Net(`dotnet-tools.json`, husky 0.9.1)으로 동작한다. 처음 받았다면 `dotnet tool restore`와 `dotnet husky install`을 실행한다.
- `--no-verify`로 훅을 건너뛰지 않는다.

## 작업 방식

- 요청받은 범위 밖의 파일을 고치지 않는다.
- 코드를 고친 뒤에는 Console에 컴파일 오류가 없는지 확인한다.
