# 이슈 2. 오늘 보상 받기

- 기준 문서: [issues.md](issues.md#이슈-2-오늘-보상-받기), [prd.md](prd.md)
- 승인: 시그니처 2026-12-08 (자율 루프), 시나리오 2026-12-08 (자율 루프)

## 1. 시그니처

구현 본문 없이 선언만 적는다. 이슈 1의 시그니처는 바꾸지 않고 더한다.

이번 이슈에서 넣지 않는 것:

- 저장된 상태로 만드는 생성자 오버로드 `Attendance(rewards, claimedCount, lastClaimDate, isLastClaimDateCorrupted)`, `IAttendanceRepository`, `PlayerPrefsAttendanceRepository`, 손상 상태(이슈 3)
- `ClaimedCount`가 7일 때의 수령(새 바퀴)과 칸 표시 분기(이슈 4)
- 앱 복귀 시 `OnAttendanceChanged`(이슈 5), 게임 씬 진입 시 자동 열기(이슈 6)

### `ITimeProvider` — `Assets/01_Script/Outgame/Attendance/4.Domain/ITimeProvider.cs`

종류: interface (ADR-001)

- `DateTime Today { get; }` — 오늘의 로컬 달력 날짜

### `SystemTimeProvider` — `Assets/01_Script/Outgame/Attendance/5.Repository/SystemTimeProvider.cs`

종류: class, `ITimeProvider` 구현 (ADR-001)

- `DateTime Today { get; }` — `DateTime.Now.Date`

실패하는 경우: 없음

### `IReadOnlyAttendance` — `Assets/01_Script/Outgame/Attendance/4.Domain/IReadOnlyAttendance.cs`

종류: interface. 이슈 1의 `ClaimedCount`, `GetReward(int day)`에 아래를 더한다(ADR-006). `TryClaim`은 두지 않는다.

- `DateTime? LastClaimDate { get; }`
- `bool CanClaim(DateTime today)`
- `bool IsDayClaimed(int day, DateTime today)`
- `int? GetHighlightedDay(DateTime today)`

### `Attendance` — `Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs`

종류: class, `IReadOnlyAttendance` 구현. 이슈 1의 생성자 `Attendance(IReadOnlyList<AttendanceReward> rewards)`는 그대로 두고, 마지막 수령일 없음(`null`)으로 시작한다.

- `DateTime? LastClaimDate { get; }` — `null`이면 수령 기록이 없다
- `bool CanClaim(DateTime today)` — `today.Date`로 자르고, `LastClaimDate`가 `null`이거나 `today.Date > LastClaimDate`이면 `true` (ADR-001)
- `bool TryClaim(DateTime today, out Currency reward)` — 수령할 수 있으면 `reward`에 `ClaimedCount + 1`일차 보상을 담고, `ClaimedCount`를 1 늘리고, `LastClaimDate`를 `today.Date`로 바꾸고 `true` (ADR-002)
- `bool IsDayClaimed(int day, DateTime today)` — 이 이슈에서는 `day <= ClaimedCount` (issues.md 구현 규칙)
- `int? GetHighlightedDay(DateTime today)` — 이 이슈에서는 `ClaimedCount + 1` (issues.md 구현 규칙)

실패하는 경우:

- `TryClaim`: 수령할 수 없으면(같은 날, 과거 날짜) `false`를 돌려주고 `reward`는 `default(Currency)`, `ClaimedCount`와 `LastClaimDate`는 그대로다 (ADR-001, ADR-006)
- `IsDayClaimed`: `day`가 1~7 밖이면 `GetReward`처럼 `ArgumentOutOfRangeException` (ADR-006)
- `ClaimedCount`가 7일 때의 `TryClaim`, `GetHighlightedDay`는 이슈 4에서 정한다

### `AttendanceManager` — `Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs`

종류: `SingletonBehaviour<AttendanceManager>`. 이슈 1의 `_rewardTable`, `Awake`, `Get()`에 더한다.

- `private ITimeProvider _timeProvider` — `Awake`에서 `new SystemTimeProvider()`로 만든다 (ADR-006)
- `event Action<IReadOnlyAttendance> OnAttendanceChanged` — 수령에 성공하면 바뀐 엔티티를 담아 낸다
- `bool CanClaim()` — `_timeProvider.Today`를 엔티티의 `CanClaim`에 넘긴다
- `bool TryClaim(out Currency reward)` — `_timeProvider.Today`를 엔티티의 `TryClaim`에 넘기고, 성공하면 `OnAttendanceChanged`를 낸다. `CurrencyManager`는 부르지 않는다 (ADR-005)
- `bool IsDayClaimed(int day)`, `int? GetHighlightedDay()` — 오늘 날짜를 채워 엔티티에 넘긴다. UI는 `ITimeProvider`를 모르므로 이것을 부른다 (ADR-006)

실패하는 경우:

- `TryClaim`: 엔티티가 실패하면 `false`, `reward`는 `default(Currency)`, 이벤트를 내지 않는다
- `IsDayClaimed`: 엔티티의 `ArgumentOutOfRangeException`이 그대로 올라간다
- 저장은 이슈 3에서 더한다

### `ClaimAttendanceUseCase` — `Assets/01_Script/Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs`

종류: class, 상태 없음 (`PurchaseUpgradeUseCase`에 대응, ADR-005)

- `bool CanExecute()` — `AttendanceManager.Instance.CanClaim()`
- `bool Execute()` — 1. `AttendanceManager.Instance.TryClaim(out Currency reward)` 2. 성공하면 `CurrencyManager.Instance.Add(reward)`

실패하는 경우: 수령할 수 없으면 아무것도 바꾸지 않고 `false`

### UI — `Assets/01_Script/UI/Attendance/UI_AttendancePopup.cs`

이슈 1의 인스펙터 필드와 `OnEnable`·`Refresh`·`Close`는 그대로 두고 아래를 바꾼다(ADR-007). 공개 멤버는 더하지 않는다.

- `OnAttendanceChanged`를 구독해 다시 그리고, 파괴될 때 구독을 해제한다
- `_claimButton`의 onClick은 `ClaimAttendanceUseCase.Execute()`를 부른다
- 칸마다 체크는 `AttendanceManager.IsDayClaimed(day)`, 강조는 `day == AttendanceManager.GetHighlightedDay()`로 그린다. 이슈 1의 임시 강조(1일차 고정)를 뺀다
- `_claimButton.interactable`과 `_messageText` 표시는 `ClaimAttendanceUseCase.CanExecute()`로 정한다. 문구는 프리팹의 "오늘 출석 보상을 받으세요."를 그대로 쓴다

### 만드는 것과 대조

| 만드는 것 | 정한 타입 | 파일 |
| --- | --- | --- |
| 4.Domain `ITimeProvider` | `ITimeProvider.Today` | `Outgame/Attendance/4.Domain/ITimeProvider.cs` |
| 4.Domain `Attendance`의 `CanClaim(today)`, `TryClaim(today, out Currency reward)`, 칸 표시 계산 | `Attendance.CanClaim`, `TryClaim`, `IsDayClaimed`, `GetHighlightedDay`, `LastClaimDate` (+ `IReadOnlyAttendance`) | `Outgame/Attendance/4.Domain/Attendance.cs`, `IReadOnlyAttendance.cs` |
| 5.Repository `SystemTimeProvider` | `SystemTimeProvider.Today` | `Outgame/Attendance/5.Repository/SystemTimeProvider.cs` |
| 3.Manager `CanClaim()`, `TryClaim(out Currency reward)`, `OnAttendanceChanged` | 같은 이름 + ADR-006의 `IsDayClaimed(int day)`, `GetHighlightedDay()` | `Outgame/Attendance/3.Manager/AttendanceManager.cs` |
| 2.UseCase `ClaimAttendanceUseCase` | `CanExecute()`, `Execute()` | `Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs` |
| UI `UI_AttendancePopup`의 수령 버튼, 이벤트 구독, 표시 | 위 UI 항목 | `UI/Attendance/UI_AttendancePopup.cs` |

## 2. 테스트 시나리오

"기본 보상 표"는 젬 10, 골드 500, 골드 1,000, 젬 40, 골드 2,000, 젬 60, 젬 100 7줄이다(ADR-003). "새로 만든 출석"은 기본 보상 표로 만든 받은 칸 수 0, 마지막 수령일 없음의 `Attendance`다. 출발 상태는 앞 날짜부터 `TryClaim`을 차례로 불러 만든다(issues.md 구현 규칙). 날짜는 모두 2026년이다.

### 정상

- [x] [정상] Attendance.LastClaimDate — 새로 만든 출석이면 null이다
- [x] [정상] Attendance.CanClaim — 새로 만든 출석에 2026-12-08로 물으면 true다
- [x] [정상] Attendance.TryClaim — 새로 만든 출석에 2026-12-08로 하면 true를 돌려준다
- [x] [정상] Attendance.TryClaim — 새로 만든 출석에 2026-12-08로 하면 보상은 젬 10이다
- [x] [정상] Attendance.TryClaim — 새로 만든 출석에 2026-12-08로 하면 ClaimedCount는 1이다
- [x] [정상] Attendance.TryClaim — 새로 만든 출석에 2026-12-08로 하면 LastClaimDate는 2026-12-08이다
- [x] [정상] Attendance.TryClaim — 2026-12-08에 받은 뒤 2026-12-09로 하면 보상은 골드 500이다
- [x] [정상] Attendance.TryClaim — 2026-12-08에 받은 뒤 2026-12-09로 하면 ClaimedCount는 2다
- [x] [정상] Attendance.TryClaim — 2026-12-07과 2026-12-08에 받은 뒤 사흘을 건너 2026-12-12로 하면 보상은 골드 1,000이다
- [x] [정상] Attendance.TryClaim — 2026-12-07과 2026-12-08에 받은 뒤 사흘을 건너 2026-12-12로 하면 ClaimedCount는 3이다
- [x] [정상] Attendance.IsDayClaimed — 2026-12-06~08에 받아 받은 칸 수가 3일 때 2026-12-08로 1~3일차를 물으면 모두 true다
- [x] [정상] Attendance.IsDayClaimed — 2026-12-06~08에 받아 받은 칸 수가 3일 때 2026-12-08로 4~7일차를 물으면 모두 false다
- [x] [정상] Attendance.GetHighlightedDay — 2026-12-06~08에 받아 받은 칸 수가 3일 때 수령할 수 있는 2026-12-09로 물으면 4다
- [x] [정상] Attendance.GetHighlightedDay — 2026-12-06~08에 받아 받은 칸 수가 3일 때 오늘 이미 받은 2026-12-08로 물으면 4다
- [x] [정상] SystemTimeProvider.Today — 시각 부분(TimeOfDay)이 0이다

### 경계

- [x] [경계] Attendance.CanClaim — 2026-12-08에 받은 뒤 바로 다음 날 2026-12-09로 물으면 true다
- [x] [경계] Attendance.CanClaim — 2026-12-08에 받은 뒤 같은 날 2026-12-08로 물으면 false다
- [x] [경계] Attendance.TryClaim — 2026-12-08에 받은 뒤 같은 날 2026-12-08로 하면 false를 돌려준다
- [x] [경계] Attendance.TryClaim — 2026-12-08에 받은 뒤 같은 날 2026-12-08로 실패하면 ClaimedCount는 1 그대로다
- [x] [경계] Attendance.TryClaim — 2026-12-08에 받은 뒤 같은 날 2026-12-08로 실패하면 LastClaimDate는 2026-12-08 그대로다
- [x] [경계] Attendance.TryClaim — 2026-12-08에 받은 뒤 같은 날 2026-12-08로 실패하면 보상은 default(Currency)다
- [x] [경계] Attendance.CanClaim — 2026-12-08 09:00에 받은 뒤 같은 날 23:59로 물으면 false다 (시각을 버리고 날짜만 비교)
- [x] [경계] Attendance.TryClaim — 새로 만든 출석에 2026-12-08 15:30으로 하면 LastClaimDate는 2026-12-08 00:00이다
- [x] [경계] Attendance.IsDayClaimed — 새로 만든 출석에 2026-12-08로 1일차를 물으면 false다
- [x] [경계] Attendance.GetHighlightedDay — 새로 만든 출석에 2026-12-08로 물으면 1이다
- [x] [경계] Attendance.IsDayClaimed — day가 0이면 ArgumentOutOfRangeException을 던진다
- [x] [경계] Attendance.IsDayClaimed — day가 8이면 ArgumentOutOfRangeException을 던진다
- [x] [경계] Attendance.TryClaim — 2026-12-08 23:59에 받은 뒤 2026-12-09 00:00으로 하면 true를 돌려준다 (시각을 버린 날짜 비교의 경계) (이미 동작)
- [x] [경계] Attendance.TryClaim — 2026-12-08에 받은 뒤 같은 날 2026-12-08로 두 번 실패하면 ClaimedCount는 1 그대로다 (이미 동작)
- [x] [경계] Attendance.TryClaim — 2026-12-08에 받은 뒤 같은 날 2026-12-08로 두 번 실패하고 2026-12-09로 하면 보상은 골드 500이다 (이미 동작)

### 예외

- [x] [예외] Attendance.CanClaim — 2026-12-08에 받은 뒤 시계를 과거로 돌려 2026-12-05로 물으면 false다
- [x] [예외] Attendance.TryClaim — 2026-12-08에 받은 뒤 2026-12-05로 하면 false를 돌려준다
- [x] [예외] Attendance.TryClaim — 2026-12-08에 받은 뒤 2026-12-05로 실패하면 ClaimedCount는 1 그대로다
- [x] [예외] Attendance.TryClaim — 2026-12-08에 받은 뒤 2026-12-05로 실패하면 LastClaimDate는 2026-12-08 그대로다
- [x] [예외] Attendance.TryClaim — 2026-12-08에 받은 뒤 2026-12-05로 실패하면 보상은 default(Currency)다

## 3. 완료 조건 대조

| 완료 조건 (EditMode) | 시나리오 |
| --- | --- |
| Given 받은 칸 수 0, 마지막 수령일 없음일 때, When 12월 8일로 `CanClaim`을 물으면, Then `true`다. | [정상] CanClaim — 새로 만든 출석에 12-08이면 true |
| Given 받은 칸 수 0, 마지막 수령일 없음일 때, When 12월 8일로 `TryClaim`을 하면, Then 성공하고, 보상은 젬 10이고, 받은 칸 수는 1, 마지막 수령일은 12월 8일이다. | [정상] TryClaim — true / 젬 10 / ClaimedCount 1 / LastClaimDate 12-08 |
| Given 12월 8일에 수령했을 때, When 12월 8일로 `CanClaim`을 물으면, Then `false`다. | [경계] CanClaim — 같은 날 12-08이면 false |
| Given 12월 8일에 수령했을 때, When 12월 8일로 `TryClaim`을 하면, Then 실패하고 받은 칸 수와 마지막 수령일이 그대로다. | [경계] TryClaim — 같은 날 false / ClaimedCount 1 그대로 / LastClaimDate 그대로 |
| Given 마지막 수령일이 12월 8일일 때, When 12월 5일(시계를 과거로 돌림)로 `CanClaim`을 물으면, Then `false`다. | [예외] CanClaim — 12-05면 false |
| Given 마지막 수령일이 12월 8일일 때, When 12월 5일로 `TryClaim`을 하면, Then 실패하고 받은 칸 수와 마지막 수령일이 그대로다. | [예외] TryClaim — 12-05면 false / ClaimedCount 그대로 / LastClaimDate 그대로 |
| Given 받은 칸 수 1, 마지막 수령일 12월 8일일 때, When 12월 9일로 `TryClaim`을 하면, Then 보상은 골드 500(2일차)이고 받은 칸 수는 2다. | [정상] TryClaim — 12-09면 골드 500 / ClaimedCount 2 |
| Given 받은 칸 수 2, 마지막 수령일 12월 8일일 때, When 사흘을 건너 12월 12일로 `TryClaim`을 하면, Then 보상은 골드 1,000(3일차)이고 받은 칸 수는 3이다. | [정상] TryClaim — 12-12면 골드 1,000 / ClaimedCount 3 |
| Given 받은 칸 수 3일 때, When 칸 표시를 계산하면, Then 1~3일차는 받은 칸, 4~7일차는 받지 않은 칸이다. | [정상] IsDayClaimed — 1~3일차 true / 4~7일차 false |
| Given 받은 칸 수 3이고 오늘 수령할 수 있을 때, When 이번에 받을 칸을 계산하면, Then 4일차다. | [정상] GetHighlightedDay — 12-09면 4 |
| Given 받은 칸 수 3이고 오늘 이미 받았을 때, When 이번에 받을 칸을 계산하면, Then 4일차다(강조는 다음에 받을 칸으로 옮긴다). | [정상] GetHighlightedDay — 12-08이면 4 |

모든 EditMode 완료 조건에 시나리오가 있다.

완료 조건 밖에서 더한 시나리오 (시그니처에서 나옴):

- [정상] LastClaimDate — 새로 만든 출석이면 null (ADR-006의 `null`은 기록 없음)
- [정상] SystemTimeProvider.Today — 시각 부분이 0 (ADR-001)
- [경계] CanClaim — 12-08에 받은 뒤 바로 다음 날 12-09면 true
- [경계] TryClaim — 같은 날 실패하면 보상은 default(Currency) / [예외] 과거 날짜로 실패하면 보상은 default(Currency) (ADR-006)
- [경계] CanClaim — 같은 날 시각만 다르면 false / TryClaim — 시각이 섞인 날짜로 받으면 LastClaimDate는 날짜만 (ADR-001)
- [경계] IsDayClaimed — 새로 만든 출석의 1일차 false, GetHighlightedDay — 새로 만든 출석이면 1
- [경계] IsDayClaimed — day 0, day 8이면 ArgumentOutOfRangeException (ADR-006)
- [경계] TryClaim — 23:59에 받은 뒤 다음 날 00:00이면 true / 같은 날 두 번 실패해도 ClaimedCount 1, 다음 날 골드 500 (완료 조건 검증에서 더함, 2026-12-08)

`AttendanceManager`와 `ClaimAttendanceUseCase`는 MonoBehaviour 싱글톤에 기대므로 시나리오로 만들지 않았다. 수령 순서와 재화 지급은 아래 Play 확인에 있다.

## 4. Play로 확인

- [x] Given 처음 출석 창을 열었을 때, When 화면을 보면, Then 1일차가 강조되고, 수령 버튼이 활성이고, `MessageText`("오늘 출석 보상을 받으세요.")가 보인다.
- [x] Given 출석 창에서, When 수령 버튼을 누르면, Then HUD의 젬이 10 늘어난다.
- [x] Given 수령한 직후, When 창을 보면, Then 1일차에 체크가 켜지고, 2일차가 강조되고, 수령 버튼이 회색이고, `MessageText`가 숨겨진다.
- [x] Given 오늘 이미 받았을 때, When 창을 닫았다가 다시 열면, Then 같은 상태(1일차 체크, 2일차 강조, 회색 버튼)로 보인다.
- [x] Given 오늘 이미 받았을 때, When 회색 수령 버튼을 누르면, Then 아무 일도 일어나지 않고 재화도 그대로다.
- [x] Given 1일차를 받았을 때, When Play를 다시 시작하면, Then 처음 상태로 돌아간다(저장은 이슈 3).

## 자율 루프 STOP

- 날짜: 2026-12-08
- 단계: 완료 조건 검증 (ac-verifier)
- 이유: EditMode 완료 조건 11개 중 1개가 ⚠️(partial)로 판정되어 완료 조건 미충족으로 멈췄다. (✅10 ⚠️1 ❌0)
- 근거:
  - 조건: "Given 받은 칸 수 3이고 오늘 이미 받았을 때, When 이번에 받을 칸을 계산하면, Then 4일차다(강조는 다음에 받을 칸으로 옮긴다)."
  - 판정: partial. 테스트와 기대 값(4)은 맞지만 GetHighlightedDay(today)가 today를 보지 않고 항상 ClaimedCount + 1을 돌려준다. 오늘 수령할 수 있을 때와 이미 받았을 때를 구분하지 못해, 이 시나리오가 "오늘 이미 받은 날"의 동작을 따로 검증하지 못한다(이슈 4에서 ClaimedCount 7 분기를 더할 때 의미가 생김).
  - 증거: `AttendanceTest.GetHighlightedDay_2026_12_06부터_08까지_받아_받은_칸_수가_3일_때_오늘_이미_받은_2026_12_08로_물으면_4다` (AttendanceTest.cs:597), Attendance.cs:104-108
- 지금 상태: 커밋하지 않음. 시나리오, Red, Green 1번째의 변경이 작업 트리에 남아 있다. Green 1번째에서 새 테스트 32개가 모두 통과했다.
- 사람이 볼 것:
  - 위 조건을 partial로 둘지(이슈 2 범위에서는 규칙대로 동작) 받아들일지 판단하고, 필요하면 Red로 돌아가 시나리오를 더한다.
  - ac-verifier가 제안한 더할 시나리오:
    - [ ] [경계] Attendance.IsDayClaimed — 받은 칸 수가 3일 때 4일차(경계 바로 다음)는 false이고 3일차는 true다 (이미 1~3과 4~7을 따로 확인하므로 선택 사항)
    - [x] [경계] Attendance.TryClaim — 같은 시각이 다른 날 밤 23:59에 받은 뒤 다음 날 00:00으로 하면 true를 돌려준다 (시각을 버린 날짜 비교의 경계)
    - [x] [경계] Attendance.TryClaim — 연속 실패 뒤(같은 날 두 번 시도)에도 ClaimedCount는 1이고 다음 날 수령하면 2일차 보상(골드 500)이다
    - [ ] [정상] Attendance.CanClaim — 2026-12-08 23:59에 받은 뒤 2026-12-09 00:00으로 물으면 true다 (날짜가 바뀌는 순간)
- 사람의 결정 (2026-12-08):
  - 더할 시나리오는 2번과 3번만 받아 「2. 테스트 시나리오」의 경계에 더했다(3번은 두 줄로 나눔). 1번과 4번은 더하지 않는다.
  - "받은 칸 수 3이고 오늘 이미 받았을 때 → 4일차" 조건의 판정은 ⚠️ partial로 둔다. 오늘 이미 받은 날을 따로 검증하는 일은 이슈 4에서 한다.
  - 다음: 더한 시나리오 3개로 Red(`/tdd-red 2`)부터 다시 한다.
