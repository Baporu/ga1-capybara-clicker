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

인게임 코드(`Assets/01_Script/Ingame`)를 만들거나 고치기 전에 `.claude/rules/ingame.md`를 읽고 따른다.

## 아웃게임 구조

아웃게임 코드(`Assets/01_Script/Outgame`, `Assets/01_Script/UI`)를 만들거나 고치기 전에 `.claude/rules/outgame.md`를 읽고 따른다.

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
- 함수 호출 안에 다른 함수 호출을 넣는 것은 지양한다. 안쪽 호출은 지역 변수로 먼저 받고 그 변수를 넘긴다. 예: `PlayerPrefs.GetString(GetKey(type))` 대신 `string key = GetKey(type);` 다음 `PlayerPrefs.GetString(key)`. 저장소 접근처럼 중요한 호출은 풀어서 쓰고, `if (!upgrade.TryLevelUp())` 같은 단순 조건문이나 한눈에 읽히는 부분은 중첩해도 된다. (개인 코드 스타일)
- 같은 데이터를 가리키는 매개변수·지역 변수의 이름은 이미 쓰는 이름에 맞춘다. 예: CurrencyManager가 `_balances`로 잔액을 표기하므로 저장소 인터페이스의 매개변수도 `amount`가 아니라 `balance`로 쓴다. (개인 코드 스타일)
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
- C# 파일을 만들거나 고친 뒤에는 `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 돌려 통과시킨다.

## TDD 이슈 사이클

`docs/features/{기능}/issues.md`의 이슈는 한 이슈씩 이 순서로 만든다. N은 이슈 번호다.

1. `/test-scenarios N`: 시그니처와 테스트 시나리오를 정한다 (Skill)
2. `/tdd-red N`: 실패하는 테스트와 stub을 쓴다 (Skill)
3. `/tdd-green N`: 테스트가 모두 통과하는 만큼만 구현한다 (Skill)
4. 화면 연결과 Play 확인: Green이 만들지 않은 화면을 연결하고, 「Play로 확인」 완료 조건은 사람이 Play에서 본다
5. `ac-verifier` 에이전트: 완료 조건을 따로 검증한다. 테스트 통과가 완료 조건 충족은 아니다
6. `/tdd-refactor N`: 테스트를 지키며 구조를 고친다. 테스트가 깨지면 바로 되돌린다
7. 커밋

단계마다 사람이 결과를 본다. 사람이 부르지 않은 다음 단계를 스스로 시작하지 않는다.
완료 조건 검증이나 Play에서 빠진 곳이 나오면, EditMode 테스트로 확인할 수 있는 것은 실패하는 테스트부터 더한다(2단계로 돌아간다).

## 단위 테스트
- `Domain`이나 명세 코드를 고친 뒤에는 EditMode 테스트를 돌려 모두 통과해야 끝난 것이다. 테스트가 실패하면 테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다.
- 테스트는 `Assets/01_Script/Test/Editor`에 둔다.