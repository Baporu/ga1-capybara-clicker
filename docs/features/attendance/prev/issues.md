# 출석 체크 이슈 분해

- 기준 문서: [prd.md](prd.md), [spec.md](spec.md)
- 수직 슬라이싱: 이슈 하나가 도메인부터 화면까지 필요한 만큼만 만들고, 끝나면 화면에서 보여 줄 수 있는 동작이 하나 생긴다.
- 순서: 뒤 이슈는 앞 이슈의 결과 위에서 만든다. 번호 순서대로 진행한다.

| 순서 | 이슈 | 끝나면 보여 줄 수 있는 동작 |
| --- | --- | --- |
| 1 | 출석 창 열고 7일 보상 보기 | HUD 출석 버튼으로 창을 열고 닫으며, 7칸의 일차와 보상을 본다. |
| 2 | 오늘 보상 받기 | 1일차 보상을 받아 재화가 늘고, 체크가 생기고, 버튼이 회색이 된다. |
| 3 | 출석 상태 저장 | Play를 다시 시작해도 받은 칸과 회색 버튼이 유지된다. 계정마다 따로다. |
| 4 | 7일 한 바퀴 돌기 | 7일차를 받으면 7칸이 모두 체크되고, 다음 날 1일차부터 다시 받는다. |
| 5 | 앱 복귀 시 날짜 반영 | 백그라운드에서 날짜가 바뀐 뒤 돌아오면 수령 버튼이 다시 켜진다. |
| 6 | 게임 씬 진입 시 자동 열기 | 오늘 받을 보상이 있으면 게임 시작 때 창이 저절로 열린다. |

## 공통 완료 조건

모든 이슈에 적용한다.

- Unity Console에 컴파일 오류가 없다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`이 통과한다.
- EditMode 테스트가 모두 통과한다. 실패하면 테스트를 고치지 않고 어떤 테스트가 왜 실패했는지 알린다.
- `prd.md` 4장 Out of Scope의 항목을 더하지 않는다.
- 파일, 이름, 계층은 `prd.md` ADR-006의 표를 따른다.

---

## 이슈 1. 출석 창 열고 7일 보상 보기

### 설명

HUD의 출석 버튼을 누르면 출석 창이 열리고, 1일차부터 7일차까지의 칸과 칸마다 받을 보상이 보인다. 닫기 버튼으로 창을 닫는다. 이 이슈에서는 아직 보상을 받을 수 없다.

만드는 것:

- 4.Domain: `AttendanceReward`, `AttendanceRewardTableSO`, `Attendance`(보상 표 검증과 칸별 보상 조회, 받은 칸 수 0으로 시작), `IReadOnlyAttendance`
- 3.Manager: `AttendanceManager`(보상 표 연결, 엔티티 생성, 조회)
- UI: `UI_AttendanceButton`(버튼으로 창 열기), `UI_AttendancePopup`(창 그리기, 닫기), `UI_AttendanceSlot`(칸 하나 그리기)
- 에셋과 씬
  - `Assets/07_Data/AttendanceRewardTable.asset`에 기본 값(젬 10, 골드 500, 골드 1,000, 젬 40, 골드 2,000, 젬 60, 젬 100)을 넣는다.
  - GameScene의 `--- Manager ---` 아래에 `AttendanceManager`를 둔다.
  - `--- UI ---` 아래에 `UI_AttendancePopup`을 꺼진 상태로 둔다.
  - HUD의 `AttendanceButton`에 `UI_AttendanceButton`을 붙인다(씬 오버라이드).
- 테스트: `AttendanceTest`(보상 표 검증과 조회)

이 이슈에서 하지 않는 것: 수령, 날짜 판단, 저장.

관련 결정: ADR-003, ADR-006, ADR-007

### 완료 조건 (EditMode)

- Given 7줄짜리 보상 표가 있을 때, When `Attendance`를 만들면, Then 예외 없이 만들어지고 받은 칸 수는 0이다.
- Given 기본 값 보상 표로 만든 `Attendance`가 있을 때, When 1일차와 7일차 보상을 조회하면, Then 각각 젬 10과 젬 100이다.
- Given 기본 값 보상 표로 만든 `Attendance`가 있을 때, When 2일차 보상을 조회하면, Then 골드 500이다.
- Given 줄 수가 6이나 8인 보상 표가 있을 때, When `Attendance`를 만들면, Then 예외가 난다.
- Given 수량이 0, 음수, NaN, 무한대인 줄이 있는 보상 표가 있을 때, When `Attendance`를 만들면, Then 예외가 나고 메시지에 몇 일차가 잘못됐는지 적혀 있다.
- Given 보상 표가 null일 때, When `Attendance`를 만들면, Then 예외가 난다.

### 완료 조건 (Play로 확인)

- Given 게임 씬에 들어왔을 때, When 아무것도 누르지 않으면, Then 출석 창은 닫혀 있다.
- Given 게임 씬에서, When HUD의 출석 버튼을 누르면, Then 출석 창이 열린다.
- Given 출석 창이 열렸을 때, When 칸들을 보면, Then 7칸 모두 `Day`에 `N일차`가 적혀 있다.
- Given 출석 창이 열렸을 때, When 칸들을 보면, Then `Amount`에 `+수량`(`ToFormattedString()`)이 적혀 있고, `Coin`이 보상 종류에 맞는 골드 또는 젬 아이콘이다. `Slot7`도 다른 칸과 같다.
- Given 출석 창이 열렸을 때, When 칸들을 보면, Then 모든 칸의 `Check`가 꺼져 있고 1일차만 `Highlight`가 켜져 있다. 프리팹의 샘플 상태(`Slot1` 체크, `Slot2` 강조)는 남아 있지 않다.
- Given 출석 창이 열렸을 때, When 수령 버튼을 보면, Then 회색(비활성)이고 `MessageText`는 숨겨져 있다.
- Given 출석 창이 열렸을 때, When 닫기 버튼을 누르면, Then 창이 닫히고, 출석 버튼으로 다시 열 수 있다.
- Given 보상 표 에셋의 2일차 수량을 바꿨을 때, When 창을 열면, Then 바꾼 수량이 보인다.
- Given `AttendanceManager`에 보상 표가 연결되지 않았을 때, When Play를 시작하면, Then 보상 표가 연결되지 않았다는 예외가 Console에 난다.

---

## 이슈 2. 오늘 보상 받기

### 설명

출석 창에서 오늘 받을 칸의 보상을 받는다. 받으면 재화가 늘고, 받은 칸에 체크가 생기고, 수령 버튼이 회색이 된다. 같은 날에는 다시 받을 수 없고, 다음 날 다음 칸을 받는다. 하루를 걸러도 일차는 유지된다. 이 이슈에서는 상태를 메모리에만 들고 있어서 Play를 다시 시작하면 처음으로 돌아간다.

만드는 것:

- 4.Domain: `ITimeProvider`
- 4.Domain: `Attendance`의 규칙 메서드 `CanClaim(today)`, `TryClaim(today, out Currency reward)`, 칸 표시 계산(받은 칸, 이번에 받을 칸)
- 5.Repository: `SystemTimeProvider`(`DateTime.Now.Date`)
- 3.Manager: `AttendanceManager.CanClaim()`, `TryClaim(out Currency reward)`, `OnAttendanceChanged` 이벤트. 오늘 날짜는 `ITimeProvider`에 물어서 엔티티에 넘긴다.
- 2.UseCase: `ClaimAttendanceUseCase`(`CanExecute`, `Execute`)
- UI: `UI_AttendancePopup`의 수령 버튼 연결, 이벤트 구독, 체크·강조·버튼·`MessageText` 표시

구현 규칙:

- 수령 순서는 출석 상태 변경 다음 재화 지급이다(ADR-005). 매니저는 `CurrencyManager`를 부르지 않고 유스케이스가 엮는다.
- 7칸을 모두 받은 뒤의 수령(새 바퀴)은 이슈 4에서 만든다.
- 칸 표시 계산의 이름과 모양은 ADR-006을 따른다. 이 이슈에서는 `IsDayClaimed`가 `day <= ClaimedCount`, `GetHighlightedDay`가 `ClaimedCount + 1`까지만 만든다. `ClaimedCount`가 7일 때의 분기는 이슈 4에서 더한다.
- 테스트의 출발 상태(받은 칸 수, 마지막 수령일)는 생성자로 넣지 않는다(이슈 3에서 만든다). 앞 날짜부터 `TryClaim`을 차례로 불러 만든다. 예: 받은 칸 수 2, 마지막 수령일 12월 8일은 12월 7일과 12월 8일로 한 번씩 `TryClaim`한다.
- 완료 조건의 날짜(12월 8일 등)는 2026년으로 쓴다. 이슈 3, 4도 같다.

관련 결정: ADR-001, ADR-002, ADR-005, ADR-006, ADR-007

### 완료 조건 (EditMode)

- Given 받은 칸 수 0, 마지막 수령일 없음일 때, When 12월 8일로 `CanClaim`을 물으면, Then `true`다.
- Given 받은 칸 수 0, 마지막 수령일 없음일 때, When 12월 8일로 `TryClaim`을 하면, Then 성공하고, 보상은 젬 10이고, 받은 칸 수는 1, 마지막 수령일은 12월 8일이다.
- Given 12월 8일에 수령했을 때, When 12월 8일로 `CanClaim`을 물으면, Then `false`다.
- Given 12월 8일에 수령했을 때, When 12월 8일로 `TryClaim`을 하면, Then 실패하고 받은 칸 수와 마지막 수령일이 그대로다.
- Given 마지막 수령일이 12월 8일일 때, When 12월 5일(시계를 과거로 돌림)로 `CanClaim`을 물으면, Then `false`다.
- Given 마지막 수령일이 12월 8일일 때, When 12월 5일로 `TryClaim`을 하면, Then 실패하고 받은 칸 수와 마지막 수령일이 그대로다.
- Given 받은 칸 수 1, 마지막 수령일 12월 8일일 때, When 12월 9일로 `TryClaim`을 하면, Then 보상은 골드 500(2일차)이고 받은 칸 수는 2다.
- Given 받은 칸 수 2, 마지막 수령일 12월 8일일 때, When 사흘을 건너 12월 12일로 `TryClaim`을 하면, Then 보상은 골드 1,000(3일차)이고 받은 칸 수는 3이다.
- Given 받은 칸 수 3일 때, When 칸 표시를 계산하면, Then 1~3일차는 받은 칸, 4~7일차는 받지 않은 칸이다.
- Given 받은 칸 수 3이고 오늘 수령할 수 있을 때, When 이번에 받을 칸을 계산하면, Then 4일차다.
- Given 받은 칸 수 3이고 오늘 이미 받았을 때, When 이번에 받을 칸을 계산하면, Then 4일차다(강조는 다음에 받을 칸으로 옮긴다).

### 완료 조건 (Play로 확인)

- Given 처음 출석 창을 열었을 때, When 화면을 보면, Then 1일차가 강조되고, 수령 버튼이 활성이고, `MessageText`("오늘 출석 보상을 받으세요.")가 보인다.
- Given 출석 창에서, When 수령 버튼을 누르면, Then HUD의 젬이 10 늘어난다.
- Given 수령한 직후, When 창을 보면, Then 1일차에 체크가 켜지고, 2일차가 강조되고, 수령 버튼이 회색이고, `MessageText`가 숨겨진다.
- Given 오늘 이미 받았을 때, When 창을 닫았다가 다시 열면, Then 같은 상태(1일차 체크, 2일차 강조, 회색 버튼)로 보인다.
- Given 오늘 이미 받았을 때, When 회색 수령 버튼을 누르면, Then 아무 일도 일어나지 않고 재화도 그대로다.
- Given 1일차를 받았을 때, When Play를 다시 시작하면, Then 처음 상태로 돌아간다(저장은 이슈 3).

---

## 이슈 3. 출석 상태 저장

### 설명

받은 칸 수와 마지막 수령일을 계정마다 저장한다. Play를 다시 시작해도 출석 상태가 유지된다. 저장된 날짜가 손상되었으면 수령할 수 없게 한다.

만드는 것:

- 4.Domain: `IAttendanceRepository`(`LoadClaimedCount`, `TryLoadLastClaimDate`, `Save`)
- 4.Domain: `Attendance` 생성자가 받은 칸 수, 마지막 수령일, 손상 여부를 받는다. 기존 생성자는 남기고 오버로드를 더한다(이름과 모양은 ADR-006).
- 5.Repository: `PlayerPrefsAttendanceRepository`
  - 키는 `{이메일}_Attendance_ClaimedCount`, `{이메일}_Attendance_LastClaimDate`다.
  - 날짜는 `yyyy-MM-dd` InvariantCulture 문자열로 저장한다.
  - 받은 칸 수는 불러올 때 0~7로 맞춘다.
- 3.Manager: `Awake`에서 로그인한 이메일로 저장소를 만들고 상태를 불러온다.
  - 로그인 정보가 없으면 LoginScene을 연다.
  - 날짜가 손상되었으면 경고 로그를 남긴다.
  - 수령에 성공하면 두 값을 함께 저장한다.

관련 결정: ADR-004, ADR-005

### 완료 조건 (EditMode)

- Given 받은 칸 수 2, 마지막 수령일 12월 8일로 `Attendance`를 만들었을 때, When 12월 9일로 `CanClaim`을 물으면, Then `true`이고 칸 표시는 1~2일차가 받은 칸이다.
- Given 날짜가 손상된 상태로 `Attendance`를 만들었을 때, When 어떤 날짜로 `CanClaim`을 물어도, Then `false`다.
- Given 날짜가 손상된 상태로 `Attendance`를 만들었을 때, When `TryClaim`을 하면, Then 실패하고 받은 칸 수가 그대로다.
- Given 받은 칸 수 3, 날짜가 손상된 상태로 `Attendance`를 만들었을 때, When 칸 표시를 계산하면, Then 1~3일차가 받은 칸이다.
- Given 받은 칸 수가 -1이나 8일 때, When `Attendance`를 만들면, Then 예외가 난다(범위 보정은 저장소가 먼저 한다).

### 완료 조건 (Play로 확인)

- Given 1일차를 받았을 때, When Play를 멈췄다가 다시 시작해 같은 계정으로 들어오면, Then 1일차 체크, 2일차 강조, 회색 버튼이 그대로다.
- Given 계정 A로 1일차를 받았을 때, When 계정 B로 로그인하면, Then 계정 B는 처음 상태(체크 없음, 1일차 강조, 활성 버튼)다.
- Given 수령한 뒤, When PlayerPrefs를 보면, Then `{이메일}_Attendance_ClaimedCount`와 `{이메일}_Attendance_LastClaimDate`(`yyyy-MM-dd`)가 저장되어 있다.
- Given 저장된 마지막 수령일을 어제 날짜로 바꿨을 때, When Play를 시작해 창을 열면, Then 다음 칸을 받을 수 있다.
- Given 저장된 마지막 수령일을 날짜가 아닌 글자로 바꿨을 때, When Play를 시작하면, Then Console에 경고가 나고, 창의 수령 버튼이 회색이고, 받은 칸 체크는 그대로 보인다.
- Given 저장된 받은 칸 수를 -3이나 20으로 바꿨을 때, When Play를 시작하면, Then 각각 0과 7로 보정되어 오류 없이 창이 그려진다.
- Given 로그인하지 않은 상태로 GameScene에서 Play를 시작했을 때, When 매니저가 깨어나면, Then 경고와 함께 LoginScene이 열린다.

---

## 이슈 4. 7일 한 바퀴 돌기

### 설명

7일차를 받으면 그날은 7칸이 모두 체크된다. 다음 날 수령할 수 있게 되면 새 바퀴로 보고 체크를 모두 지우고 1일차를 강조한다. 새 바퀴의 첫 수령은 1일차 보상을 주고 받은 칸 수를 1로 만든다.

만드는 것:

- 4.Domain: `Attendance`의 받은 칸 수 7에서의 수령(새 바퀴)과 칸 표시 계산
- UI: 칸 표시 계산 결과를 그대로 그린다(이슈 2의 화면에 추가 코드가 필요 없으면 바꾸지 않는다).

강조 규칙: 7일차를 받기 전에는 7일차를 강조한다. 7일차를 받은 날에는 7칸 모두 체크되므로 강조는 어느 칸에도 켜지 않는다. 받은 칸 수가 1~6일 때의 "오늘 이미 받으면 강조는 다음 칸으로 옮긴다"는 7일차를 받은 날에는 적용하지 않는다.

관련 결정: ADR-002

### 완료 조건 (EditMode)

- Given 받은 칸 수 6, 마지막 수령일 12월 8일일 때, When 12월 9일로 칸 표시를 계산하면, Then 1~6일차는 받은 칸이고 이번에 받을 칸(강조)은 7일차다.
- Given 받은 칸 수 6, 마지막 수령일 12월 8일일 때, When 12월 9일로 `TryClaim`을 하면, Then 보상은 젬 100(7일차)이고 받은 칸 수는 7이다.
- Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 12월 9일로 칸 표시를 계산하면, Then 7칸 모두 받은 칸이고 강조할 칸은 없다.
- Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 12월 10일로 칸 표시를 계산하면, Then 받은 칸이 없고 이번에 받을 칸은 1일차다.
- Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 12월 10일로 `TryClaim`을 하면, Then 보상은 젬 10(1일차)이고 받은 칸 수는 1이다.
- Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 12월 9일로 `TryClaim`을 하면, Then 실패하고 받은 칸 수는 7 그대로다.
- Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 며칠을 건너 12월 20일로 `TryClaim`을 하면, Then 보상은 1일차 보상이고 받은 칸 수는 1이다.

### 완료 조건 (Play로 확인)

- Given 저장된 받은 칸 수를 6, 마지막 수령일을 어제로 바꿨을 때, When 창을 열면, Then 1~6일차가 체크되고 7일차가 강조되고 수령 버튼이 활성이다.
- Given 위 상태에서, When 수령 버튼을 누르면, Then 젬이 100 늘고, 7칸 모두 체크되고, 어느 칸도 강조되지 않고, 수령 버튼이 회색이다.
- Given 7일차를 받은 상태에서 저장된 마지막 수령일을 어제로 바꿨을 때, When Play를 시작해 창을 열면, Then 체크가 모두 꺼지고, 1일차가 강조되고, 수령 버튼이 활성이다.
- Given 위 상태에서, When 수령 버튼을 누르면, Then 젬이 10 늘고 1일차만 체크된다.

---

## 이슈 5. 앱 복귀 시 날짜 반영

### 설명

앱이 백그라운드에 있는 동안 날짜가 바뀌면, 돌아왔을 때 출석 창과 수령 가능 여부가 새 날짜에 맞게 바뀐다. 앱이 포커스를 다시 얻으면 `AttendanceManager`가 `OnAttendanceChanged`를 한 번 낸다. 앱을 떠나지 않고 창을 열어 둔 채 자정을 넘기는 경우의 자동 갱신은 만들지 않는다(ADR-007의 알려진 단점).

만드는 것:

- 3.Manager: 포커스를 다시 얻을 때 `OnAttendanceChanged`를 한 번 낸다.

관련 결정: ADR-007

### 완료 조건 (EditMode)

없음. 앱 포커스는 EditMode에서 재현할 수 없다.

### 완료 조건 (Play로 확인)

- Given 오늘 이미 받아 창의 수령 버튼이 회색일 때, When 다른 창으로 전환한 뒤 PC 날짜를 다음 날로 바꾸고 게임 창으로 돌아오면, Then 수령 버튼이 활성이 되고, 다음 칸이 강조되고, `MessageText`가 보인다.
- Given 위 상태에서, When 수령 버튼을 누르면, Then 다음 칸의 보상을 받는다.
- Given 날짜가 바뀌지 않았을 때, When 다른 창으로 전환했다가 돌아오면, Then 화면이 그대로이고 오류가 나지 않는다.
- Given 출석 창이 닫혀 있을 때, When 날짜가 바뀐 뒤 게임 창으로 돌아오면, Then 창은 저절로 열리지 않는다.
- Given 게임 창에 포커스를 둔 채 창을 열어 두었을 때, When PC 날짜를 다음 날로 바꾸면, Then 수령 버튼은 회색 그대로다(알려진 단점, 창을 다시 열면 갱신된다).

---

## 이슈 6. 게임 씬 진입 시 자동 열기

### 설명

게임 씬에 들어왔을 때 오늘 받을 보상이 있으면 출석 창을 자동으로 한 번 연다. 판단은 수령 버튼과 같은 `ClaimAttendanceUseCase.CanExecute()`로 한다. 앱 복귀나 창을 닫은 뒤에는 다시 자동으로 열지 않는다.

만드는 것:

- UI: `UI_AttendanceButton`의 `Start`에서 한 번 판단해 창을 켠다.

관련 결정: ADR-007

### 완료 조건 (EditMode)

없음. 씬 진입과 UI 활성화는 EditMode 테스트 대상이 아니다.

### 완료 조건 (Play로 확인)

- Given 오늘 받을 보상이 있을 때, When 로그인해서 게임 씬에 들어오면, Then 출석 창이 자동으로 열려 있고 수령 버튼이 활성이다.
- Given 오늘 이미 받았을 때, When 로그인해서 게임 씬에 들어오면, Then 출석 창이 열리지 않는다.
- Given 자동으로 열린 창을 받지 않고 닫았을 때, When 게임을 계속하거나 다른 창으로 전환했다가 돌아오면, Then 창이 다시 자동으로 열리지 않는다.
- Given 자동으로 열린 창을 닫았을 때, When HUD 출석 버튼을 누르면, Then 창이 열리고 수령할 수 있다.
- Given 날짜가 손상된 계정일 때, When 게임 씬에 들어오면, Then 출석 창이 열리지 않는다.
- Given 계정 A로 오늘 보상을 받았을 때, When Play를 다시 시작해 아직 받지 않은 계정 B로 로그인하면, Then 출석 창이 자동으로 열린다.
