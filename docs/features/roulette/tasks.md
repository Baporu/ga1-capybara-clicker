# 룰렛 작업 분할

- 기준 문서: [spec-fixed.md](spec-fixed.md), [adr.md](adr.md)
- 수직 슬라이싱: 작업 하나가 필요한 만큼의 계층을 모두 거쳐, 끝나면 화면에서 보이는 동작이 하나 생긴다.
- 순서: 번호 순서대로 진행한다.

| 순서 | 작업 | 끝나면 보여 줄 수 있는 동작 | 다루는 스펙 |
| --- | --- | --- | --- |
| 1 | 돌리면 보상을 받는다 (걷는 뼈대) | HUD 룰렛 버튼으로 창을 열고, 6칸의 보상이 보이며, 돌리기를 누르면 가중치대로 뽑은 칸의 보상이 HUD 재화에 더해지고 획득 안내가 뜬다. 회전 연출과 횟수 제한은 아직 없다. | R1 R2 R3 R4 R11 R16(열기) E7 E8 |
| 2 | 하루 3번과 저장 | 남은 횟수가 보이고 돌릴 때마다 줄며 3번을 쓰면 소진 안내가 뜬다. 앱을 다시 켜도 계정별로 유지되고 날짜가 바뀌면 3번으로 돌아오며 RedDot이 따라간다. | R5 R6 R12 R13 R14 R15 R16(RedDot) E1 E2 E3 E4 E9 E10 |
| 3 | 회전 연출 | 룰렛이 등속 1.5초 후 2.5초 감속해 당첨 칸 중앙에 핀이 오도록 멈추고, 회전 중에는 버튼이 잠기며, HUD 재화 숫자는 멈춘 뒤에 오른다. | R7 R8 R9 R10 R17 E5 E6 E11 E12 |

## 공통 완료 조건

모든 작업에 적용한다.

- Unity Console에 컴파일 오류가 없다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`이 통과한다.
- EditMode 테스트가 모두 통과한다. 실패하면 테스트를 고치지 않고 어떤 테스트가 왜 실패했는지 알린다.
- 스펙의 "하지 않는 것"을 더하지 않는다.

---

## 작업 1. 돌리면 보상을 받는다 (걷는 뼈대)

### 설명

HUD 룰렛 버튼으로 `UI_RoulettePopup`을 열고, 6칸의 아이콘·수량을 보고, `SpinButton`을 누르면 가중치로 뽑은 칸의 보상이 지급되고 `MessageText`에 획득 안내가 뜨는 가장 얇은 흐름이다. `Wheel`은 돌지 않고(결과만 즉시 보인다), 하루 3번 제한·남은 횟수·RedDot·저장은 작업 2, 회전 연출은 작업 3에서 만든다. 이 작업에서는 횟수 제한이 없어 계속 돌릴 수 있다.

### 만드는 것

- 4.Domain (`Outgame/Roulette/4.Domain`):
  - `RouletteSlot`(칸 하나의 재화 종류·수량·가중치, 직렬화 클래스), `RouletteTableSO`, `RouletteSpinResult`(칸 번호 + `Currency` 보상), `Roulette` 엔티티(칸 6개 검증과 `roll`로 칸 뽑기 `Pick(double roll)`), `IReadOnlyRoulette`. 사용 횟수·날짜 규칙은 작업 2에서 더한다.
- 3.Manager: `RouletteManager`(`SingletonBehaviour<T>`; 보상표로 `Roulette`를 만들고 `UnityEngine.Random.value`로 `Pick`을 부른다. 저장은 아직 없다).
- 2.UseCase: `SpinRouletteUseCase`(`RouletteManager`로 결과를 뽑고 `CurrencyManager.Add`로 지급).
- 1.Presentation (`UI/Roulette`): `UI_RoulettePopup`(칸 6개 표시, 돌리기·닫기 버튼, 획득 안내; `OnEnable`에서 다시 그림), `UI_RouletteButton`(클릭 시 창 열기).
- 에셋과 씬:
  - `Assets/07_Data/RouletteTable.asset`을 만들고 테스트 값(젬 1 / 1 / 3 / 5 / 20 / 50, 가중치 전부 1)을 넣는다.
  - GameScene `--- Manager ---` 아래에 `RouletteManager` 오브젝트, HUD에 `UI_RouletteButton` 프리팹, `--- UI ---` 아래에 `UI_RoulettePopup` 프리팹을 둔다.
  - `UI_RoulettePopup` 프리팹에 컴포넌트를 붙이고 `Amount0–5`, `GemIcon0–5`, `SpinButton`, `CloseButton`, `MessageText`, 골드·젬 스프라이트를 연결한다.

### 관련 결정

ADR-001, ADR-002(칸 검증과 뽑기), ADR-004(뽑기와 지급 순서), ADR-009(안내 글자). 스펙 R1, R2, R3, R4, R11, R16(창 열기), E7, E8.

### 완료 조건 (EditMode)

테스트는 `Assets/01_Script/Test/Editor/Roulette/RouletteTest.cs`에 둔다.

- Given 6칸이 있고 가중치가 전부 1일 때, When `roll`이 0이면, Then 0번 칸이 뽑힌다.
- Given 같은 조건일 때, When `roll`이 0.5이면, Then 3번 칸이 뽑힌다.
- Given 같은 조건일 때, When `roll`이 0.999이면, Then 5번 칸이 뽑힌다.
- Given 가중치가 0 / 1 / 1 / 1 / 1 / 1일 때, When `roll`이 0이면, Then 1번 칸이 뽑히고 0번 칸은 어떤 `roll`에서도 뽑히지 않는다.
- Given 가중치가 1 / 3 / 0 / 0 / 0 / 0일 때, When `roll`이 0.24이면, Then 0번 칸이, `roll`이 0.25이면 1번 칸이 뽑힌다.
- Given 2번 칸이 젬 3일 때, When 2번 칸이 뽑히면, Then 결과의 칸 번호는 2이고 보상은 젬 3(`Currency(Gem, 3)`)이다.
- Given 칸이 5개인 표일 때, When `Roulette`를 만들면, Then 검증 오류(예외)가 난다.
- Given 칸이 7개인 표일 때, When `Roulette`를 만들면, Then 검증 오류가 난다.
- Given 한 칸의 수량이 0일 때, When `Roulette`를 만들면, Then 검증 오류가 난다.
- Given 한 칸의 가중치가 -1일 때, When `Roulette`를 만들면, Then 검증 오류가 난다.
- Given 가중치가 전부 0일 때, When `Roulette`를 만들면, Then 검증 오류가 난다.

### 완료 조건 (Play로 확인)

- Given 로그인해서 GameScene에 들어왔을 때, When HUD의 `UI_RouletteButton`을 누르면, Then `UI_RoulettePopup`이 열린다.
- Given 창이 열렸을 때, When 6칸을 보면, Then 칸마다 아이콘과 수량이 보이고 수량은 `RouletteTable.asset`의 1 / 1 / 3 / 5 / 20 / 50과 같다.
- Given 창을 처음 열었을 때, When 화면을 보면, Then `Wheel`은 0°이고 `MessageText`는 비어 있다.
- Given 창이 열렸을 때, When `SpinButton`을 누르면, Then `MessageText`에 `젬 N을(를) 획득했어요!`가 뜨고 N은 6칸 중 한 칸의 수량이다.
- Given 젬이 G개일 때, When 돌려서 N을 받으면, Then HUD 젬 숫자가 G+N이 된다.
- Given `RouletteTable.asset`의 한 칸을 골드로 바꾸고 가중치를 그 칸만 1, 나머지는 0으로 했을 때, When 돌리기를 누르면, Then 그 칸의 아이콘이 골드이고 `MessageText`는 `골드 N을(를) 획득했어요!`이며 HUD 골드 숫자가 N 오른다(R3).
- Given 한 칸만 가중치가 1이고 나머지는 0일 때, When `SpinButton`을 10번 누르면, Then 매번 같은 칸의 보상이 나온다.
- Given 결과 안내가 떠 있을 때, When `CloseButton`을 누르고 다시 열면, Then 창이 닫혔다 열리고 `MessageText`는 비어 있다.
- Given `RouletteTable.asset`의 칸을 5개로 줄였을 때, When Play를 시작하면, Then Console에 `RouletteManager`의 검증 오류가 보인다(확인 후 원래대로 되돌린다).
- Given 작업을 마쳤을 때, When Console을 보면, Then 컴파일 오류와 룰렛 관련 오류가 없다.

---

## 작업 2. 하루 3번과 저장

### 설명

하루 3번 제한, 남은 횟수 표시, 소진 안내, 계정별 저장, 날짜 변경 처리, HUD 버튼의 RedDot을 만든다. 회전 연출은 아직 없다(작업 3). 이 작업에서 시간 공급자를 `Core`로 옮긴다(ADR-003).

### 만드는 것

- 시간 공급자 이동: `ITimeProvider`와 `SystemTimeProvider`를 Unity Editor에서 `Assets/01_Script/Core/Time/`으로 옮긴다(내용은 바꾸지 않고 `.meta`와 함께 옮긴다). 출석 동작이 그대로인지 확인한다.
- 4.Domain: `Roulette`에 사용 횟수, 센 날짜, `GetRemainingCount(today)`, `CanSpin(today)`, `TrySpin(today, roll, out RouletteSpinResult)`, 손상 처리를 더한다. `IRouletteRepository`.
- 5.Repository: `PlayerPrefsRouletteRepository`(`{이메일}_Roulette_UsedCount`, `{이메일}_Roulette_UsedDate`).
- 3.Manager: `RouletteManager`에 저장소 조립, 저장, `OnRouletteChanged` 이벤트, 조회(`CanSpin`, `GetRemainingCount`), `OnApplicationFocus`에서 이벤트 재발생을 더한다.
- 2.UseCase: `SpinRouletteUseCase`가 `CanExecute`로 횟수를 묻고, 상태 저장 후 재화를 지급하도록 바꾼다.
- 1.Presentation: `UI_RoulettePopup`에 `RemainingText` 표시, 횟수 0이면 `SpinButton` 비활성과 소진 안내를 더한다. `UI_RouletteButton`에 `RedDot` 갱신(이벤트 구독, `Start`에서 한 번 그림, 파괴 시 구독 해제)을 더한다.

### 관련 결정

ADR-002(날짜·횟수·손상 규칙), ADR-003, ADR-004(저장 후 지급), ADR-007(저장), ADR-008(날짜 재확인·RedDot). 스펙 R5, R6, R12, R13, R14, R15, R16(RedDot), E1, E2, E3, E4, E9, E10.

### 완료 조건 (EditMode)

테스트는 `RouletteTest.cs`에 더한다. 날짜는 가짜 `ITimeProvider` 없이 `today`를 직접 넘겨 쓰고(엔티티가 `today`를 인자로 받는다), 예시 날짜는 2026-12-09이다.

- Given 저장 기록이 없을 때, When 2026-12-09의 남은 횟수를 물으면, Then 3이고 `CanSpin`은 true다.
- Given 저장 기록이 없을 때, When 2026-12-09에 한 번 돌리면, Then 남은 횟수는 2, 사용 횟수는 1, 센 날짜는 2026-12-09다.
- Given 같은 날 3번 돌렸을 때, When 남은 횟수를 물으면, Then 0이고 `CanSpin`은 false다.
- Given 같은 날 3번 돌렸을 때, When 4번째 `TrySpin`을 하면, Then false이고 사용 횟수와 센 날짜는 그대로다(E1).
- Given 2026-12-09에 3번 돌렸을 때, When 2026-12-10의 남은 횟수를 물으면, Then 3이다(E2).
- Given 2026-12-09에 3번 돌렸고 2026-12-10에 `TrySpin`을 하면, Then 성공하고 사용 횟수는 1, 센 날짜는 2026-12-10이다.
- Given 사용 횟수 3, 센 날짜 2026-12-10일 때, When 2026-12-09의 남은 횟수를 물으면, Then 0이다(E3).
- Given 사용 횟수 2, 센 날짜 2026-12-10일 때, When 2026-12-09에 `TrySpin`을 하면, Then 성공하고 사용 횟수는 3이며 센 날짜는 2026-12-10 그대로다(E3).
- Given 사용 횟수가 -1 또는 4로 불러와졌을 때, When 2026-12-09의 남은 횟수를 물으면, Then 0이고(E9) 2026-12-10에는 3이다.
- Given 센 날짜를 읽지 못했다는 표시(손상)로 불러왔을 때, When 2026-12-09의 남은 횟수를 물으면, Then 0이고 2026-12-10에는 3이다(E9).
- Given 가중치 1 / 3 / 0 / 0 / 0 / 0과 `roll` 0.25일 때, When `TrySpin`을 하면, Then 결과 칸이 1번이고 횟수가 1 늘어난다(작업 1의 뽑기와 연결).

### 완료 조건 (Play로 확인)

- Given 처음 로그인한 계정으로 창을 열었을 때, When 화면을 보면, Then `RemainingText`가 `남은 횟수 3/3`이고 `UI_RouletteButton`의 `RedDot`이 켜져 있다.
- Given 남은 횟수 3일 때, When `SpinButton`을 한 번 누르면, Then `RemainingText`가 `남은 횟수 2/3`이 된다.
- Given 남은 횟수 1일 때, When `SpinButton`을 누르면, Then `MessageText`에는 획득 안내가 뜨고, `RemainingText`는 `남은 횟수 0/3`, `SpinButton`은 비활성(회색), `RedDot`은 꺼지며 `CloseButton`은 활성이다(R13, R16).
- Given 3번을 모두 썼을 때, When 창을 닫고 다시 열면, Then `MessageText`에 `오늘은 모두 사용했어요. 내일 다시 돌릴 수 있어요.`가 뜬다.
- Given 3번을 모두 썼을 때, When Play를 끄고 다시 시작해 로그인하면, Then 남은 횟수가 여전히 0/3이다(R15).
- Given 계정 A가 3번을 모두 썼을 때, When 다른 계정 B로 로그인하면, Then B의 남은 횟수는 3/3이고, 다시 A로 로그인하면 0/3이다(E10).
- Given 3번을 모두 썼을 때, When 오늘 날짜를 다음 날로 바꾸고(테스트용으로 시계를 바꾼다) 앱이 포커스를 되찾으면, Then `RedDot`이 켜지고 창을 열면 `남은 횟수 3/3`이다(R14, E4).
- Given 같은 상태에서 날짜를 다음 날로 바꾼 뒤 다시 어제 날짜로 되돌리면, When 창을 열면, Then 남은 횟수는 0/3으로 유지된다(E3).
- Given `{이메일}_Roulette_UsedCount`를 9로, 또는 `{이메일}_Roulette_UsedDate`를 `abc`로 바꾼 뒤 Play를 시작했을 때, When 창을 열면, Then 남은 횟수가 0/3이고 소진 안내가 뜬다(E9).
- Given 시간 공급자를 옮긴 뒤, When 출석 팝업을 열고 받으면, Then 출석이 이전과 똑같이 동작한다.
- Given 작업을 마쳤을 때, When Console을 보면, Then 컴파일 오류와 룰렛·출석 관련 오류가 없다.

---

## 작업 3. 회전 연출

### 설명

`Wheel`이 등속 1.5초 후 2.5초 감속하며 돌아 당첨 칸 중앙에 핀이 오도록 멈춘다. 회전 중에는 `SpinButton`과 `CloseButton`이 잠기고, HUD 재화 숫자는 멈춘 뒤에 오른다. 횟수 차감과 지급은 작업 2대로 돌리기를 누르는 순간 끝나 있다.

### 만드는 것

- 4.Domain: `RouletteSpinSettings`(등속 시간, 감속 시간, 최소 회전, `RouletteTableSO`에 포함), `RouletteSpinPlan`(값 객체: 시작 각도와 칸 번호로 총 회전량, 등속 각도, 감속 각도 계산).
- 1.Presentation:
  - `UI_RoulettePopup`에 DOTween 회전(등속 Linear → 감속 OutQuad), 회전 중 두 버튼 비활성, 멈춘 뒤 안내 글자와 버튼 상태 갱신, 파괴 시 `Kill`을 더한다. 정지 각도를 0–360으로 줄여 다음 시작 각도로 쓴다.
  - `UI_Currency`에 `HoldDisplay()`와 `ReleaseDisplay()`를 더한다. 팝업은 돌리기 직전에 보류하고 멈출 때(또는 비활성·파괴·돌리기 실패 때) 해제한다.
- 에셋: `RouletteTable.asset`에 회전 설정(등속 1.5초, 감속 2.5초, 최소 1800°)을 넣는다. 회전 방향은 시계 방향이다.

### 관련 결정

ADR-005(각도 계산과 재생), ADR-006(HUD 표시 보류), ADR-009(버튼 잠금), ADR-010(테스트). 스펙 R7, R8, R9, R10, R17, E5, E6, E11, E12.

### 완료 조건 (EditMode)

테스트는 `Assets/01_Script/Test/Editor/Roulette/RouletteSpinPlanTest.cs`에 둔다. 설정은 등속 1.5초, 감속 2.5초, 최소 1800°다. 시작 각도는 시계 방향으로 돈 각도이며 칸 번호는 반시계 방향으로 늘어나며(프리팹 배치, 0번 칸 중앙은 위쪽 기준 -30°) 칸 `i`가 핀에 올 때의 정지 각도는 `(30 + 60×i) mod 360`이다.

- Given 시작 각도 0°일 때, When 0번 칸으로 계획하면, Then 총 회전량은 1830°다.
- Given 시작 각도 0°일 때, When 1번 칸으로 계획하면, Then 총 회전량은 1890°이고 (시작 + 총 회전량) mod 360이 90이다.
- Given 시작 각도 0°일 때, When 4번 칸으로 계획하면, Then 총 회전량은 2070°이고 (시작 + 총 회전량) mod 360이 270이다.
- Given 시작 각도 100°일 때, When 2번 칸으로 계획하면, Then 총 회전량은 1850°이고 (시작 + 총 회전량) mod 360이 150이다.
- Given 직전에 1번 칸에서 멈춰 시작 각도가 90°일 때, When 다시 1번 칸으로 계획하면, Then 총 회전량은 1800°이다(제자리에 서지 않고 5바퀴를 돈다, E12).
- Given 임의의 시작 각도와 칸 번호 0–5의 모든 조합일 때, When 계획하면, Then 총 회전량은 1800° 이상 2160° 미만이고 (시작 + 총 회전량) mod 360이 정지 각도와 같다(R8, R9).
- Given 총 회전량 2070°일 때, When 구간을 나누면, Then 등속 각도와 감속 각도의 합이 2070°이고 등속 각도는 2070 × 1.5 ÷ 2.75(약 1129.09°)이다(오차 0.001° 이내).
- Given 같은 계획일 때, When 두 구간의 속도를 비교하면, Then 등속 속도(등속 각도 ÷ 1.5)와 감속 시작 속도(감속 각도 × 2 ÷ 2.5)가 같다(오차 0.001 이내).
- Given 등속 시간이 0 이하일 때, When 계획을 만들면, Then 검증 오류가 난다.
- Given 감속 시간이 0 이하일 때, When 계획을 만들면, Then 검증 오류가 난다.
- Given 최소 회전이 360° 미만일 때, When 계획을 만들면, Then 검증 오류가 난다.
- Given 시작 각도가 360° 이상 또는 음수이거나 칸 번호가 0–5 밖일 때, When 계획을 만들면, Then 검증 오류가 난다.

### 완료 조건 (Play로 확인)

- Given 남은 횟수가 있을 때, When `SpinButton`을 누르면, Then `Wheel`이 시계 방향으로 일정한 속도로 약 1.5초 돌다가 약 2.5초 동안 서서히 느려져 멈춘다(총 약 4초).
- Given 한 칸만 가중치 1이고 나머지는 0일 때, When 6칸을 번갈아 그 칸으로 바꿔 가며 돌리면, Then 멈췄을 때 핀이 항상 그 칸의 정중앙을 가리키고 `MessageText`의 보상이 그 칸의 수량과 같다(R8).
- Given 같은 칸이 연속으로 당첨될 때, When 두 번째로 돌리면, Then `Wheel`이 최소 5바퀴를 돈 뒤 같은 칸에 멈춘다(E12).
- Given 한 번 멈춘 뒤, When 다시 돌리면, Then 이전에 멈춘 각도에서 이어서 돈다(튀지 않는다, R9).
- Given 회전 중일 때, When `SpinButton`과 `CloseButton`을 눌러 보면, Then 둘 다 비활성(회색)이고 아무 일도 일어나지 않으며 `MessageText`는 비어 있다(R10, E11).
- Given 젬이 G개일 때, When 돌려서 N을 받으면, Then 회전 중에는 HUD 젬 숫자가 G 그대로이고 멈춘 뒤에 G+N으로 오른다(R17).
- Given 남은 횟수가 있을 때, When 회전이 끝나면, Then `MessageText`에 획득 안내가 뜨고 `CloseButton`이 다시 활성이며 `SpinButton`은 남은 횟수가 있을 때만 활성이다(R10, R13).
- Given 마지막 3번째 회전이 끝났을 때, When 화면을 보면, Then 획득 안내가 보이고 `RemainingText`는 `남은 횟수 0/3`, `SpinButton`은 비활성이다.
- Given 회전 중일 때, When Play를 끄고 다시 시작하면, Then 남은 횟수는 이미 줄어 있고 HUD 젬 숫자는 지급이 반영된 값이며 되돌려 다시 돌릴 수 없다(E5, E6).
- Given 창을 닫았다 다시 열었을 때, When 화면을 보면, Then `Wheel`은 0°이고 HUD 재화 숫자가 실제 잔액과 같다(E6).
- Given 회전 중일 때, When 팝업 오브젝트가 꺼지거나 씬이 바뀌어도, Then HUD 재화 표시가 보류 상태로 남지 않는다(`ReleaseDisplay`가 불린다).
- Given 작업을 마쳤을 때, When Console을 보면, Then 컴파일 오류와 룰렛 관련 오류가 없다.

---

## 스펙 대응 확인

| 스펙 | 작업 | 스펙 | 작업 |
| --- | --- | --- | --- |
| R1 R2 R3 R4 | 1 | E1 E2 E3 | 2 |
| R5 R6 | 2 | E4 | 2 |
| R7 R8 R9 R10 | 3 | E5 | 3 (저장은 작업 2) |
| R11 | 1 | E6 | 3 |
| R12 R13 R14 R15 | 2 | E7 E8 | 1 |
| R16 | 1(열기), 2(RedDot) | E9 E10 | 2 |
| R17 | 3 | E11 E12 | 3 |
