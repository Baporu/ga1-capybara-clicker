# 이슈 4. 7일 한 바퀴 돌기

- 기준 문서: [issues.md](issues.md#이슈-4-7일-한-바퀴-돌기), [prd.md](prd.md)
- 승인: 시그니처 2026-12-08 (자율 루프), 시나리오 2026-12-08 (자율 루프)

## 1. 시그니처

구현 본문 없이 선언만 적는다. 이슈 1~3의 시그니처는 바꾸지 않는다. 이번 이슈는 공개 멤버를 더하지 않고, `Attendance`의 기존 메서드 세 개에 받은 칸 수 7일 때의 분기(ADR-002)를 더한다.

이번 이슈에서 넣지 않는 것:

- 앱 복귀 시 `OnAttendanceChanged`(이슈 5), 게임 씬 진입 시 자동 열기(이슈 6)
- 연속 출석 보상, 7일차에서 멈춤 등 ADR-002의 대안

### `Attendance` — `Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs`

종류: class, `IReadOnlyAttendance` 구현. 멤버는 이슈 1~3과 같고, 아래 세 메서드의 동작만 더한다. `IReadOnlyAttendance`는 바꾸지 않는다.

- `bool TryClaim(DateTime today, out Currency reward)`
  - `ClaimedCount`가 7이고 `CanClaim(today)`가 `true`이면 새 바퀴로 보고 1일차 보상을 `reward`에 담고, `ClaimedCount`를 1로, `LastClaimDate`를 `today.Date`로 바꾼다 (ADR-002)
  - `ClaimedCount`가 0~6이면 이슈 2와 같다
- `bool IsDayClaimed(int day, DateTime today)`
  - `ClaimedCount`가 7이고 `CanClaim(today)`가 `true`이면(새 바퀴 표시) 모든 칸이 `false`
  - 그 밖은 이슈 2와 같다(`day <= ClaimedCount`)
- `int? GetHighlightedDay(DateTime today)`
  - `ClaimedCount`가 7이고 `CanClaim(today)`가 `true`이면 `1`
  - `ClaimedCount`가 7이고 `CanClaim(today)`가 `false`이면(7일차를 받은 날, 과거 날짜, 날짜 손상) `null`
  - `ClaimedCount`가 0~6이면 이슈 2와 같다(`ClaimedCount + 1`)

실패하는 경우:

- `TryClaim`: `CanClaim(today)`가 `false`이면 이슈 2·3과 같이 `false`, `reward`는 `default(Currency)`, `ClaimedCount`와 `LastClaimDate`는 그대로
- `IsDayClaimed`: `day`가 1~7 밖이면 이슈 2와 같이 `ArgumentOutOfRangeException`
- 새 예외는 없다

### UI — `UI_AttendancePopup`, `UI_AttendanceSlot`

바꾸지 않는다. `UI_AttendancePopup`은 이미 칸마다 `manager.IsDayClaimed(day)`와 `day == manager.GetHighlightedDay()`로 그리므로, 강조가 `null`이면 어느 칸도 강조하지 않는다. 이슈 2의 화면에 추가 코드가 필요 없다.

### 만드는 것과 대조


| 만드는 것                                       | 정한 타입                                                        | 파일                                          |
| ------------------------------------------- | ------------------------------------------------------------ | ------------------------------------------- |
| 4.Domain `Attendance`의 받은 칸 수 7에서의 수령(새 바퀴) | `Attendance.TryClaim` 분기                                     | `Outgame/Attendance/4.Domain/Attendance.cs` |
| 4.Domain `Attendance`의 받은 칸 수 7에서의 칸 표시 계산  | `Attendance.IsDayClaimed`, `Attendance.GetHighlightedDay` 분기 | `Outgame/Attendance/4.Domain/Attendance.cs` |
| UI 칸 표시 계산 결과를 그대로 그린다                      | 변경 없음 (`UI_AttendancePopup`)                                 | `UI/Attendance/UI_AttendancePopup.cs`       |


## 2. 테스트 시나리오

"기본 보상 표"는 젬 10, 골드 500, 골드 1,000, 젬 40, 골드 2,000, 젬 60, 젬 100 7줄이다(ADR-003). 출발 상태는 이슈 3의 생성자 오버로드 `Attendance(rewards, claimedCount, lastClaimDate, isLastClaimDateCorrupted)`에 기본 보상 표를 넣어 만든다. 날짜는 모두 2026년이다.

### 정상

- [x] [정상] Attendance.IsDayClaimed — 받은 칸 수 6, 마지막 수령일 2026-12-08일 때 2026-12-09로 1~6일차를 물으면 모두 true다 (이미 동작)
- [x] [정상] Attendance.IsDayClaimed — 받은 칸 수 6, 마지막 수령일 2026-12-08일 때 2026-12-09로 7일차를 물으면 false다 (이미 동작)
- [x] [정상] Attendance.GetHighlightedDay — 받은 칸 수 6, 마지막 수령일 2026-12-08일 때 2026-12-09로 물으면 7이다 (이미 동작)
- [x] [정상] Attendance.TryClaim — 받은 칸 수 6, 마지막 수령일 2026-12-08일 때 2026-12-09로 하면 보상은 젬 100(7일차)이다 (이미 동작)
- [x] [정상] Attendance.TryClaim — 받은 칸 수 6, 마지막 수령일 2026-12-08일 때 2026-12-09로 하면 ClaimedCount는 7이다 (이미 동작)
- [x] [정상] Attendance.IsDayClaimed — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 2026-12-09로 1~7일차를 물으면 모두 true다 (이미 동작)
- [x] [정상] Attendance.GetHighlightedDay — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 2026-12-09로 물으면 null이다
- [x] [정상] Attendance.IsDayClaimed — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 2026-12-10으로 1~7일차를 물으면 모두 false다
- [x] [정상] Attendance.GetHighlightedDay — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 2026-12-10으로 물으면 1이다
- [x] [정상] Attendance.TryClaim — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 2026-12-10으로 하면 true를 돌려주고 보상은 젬 10(1일차)이다
- [x] [정상] Attendance.TryClaim — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 2026-12-10으로 하면 ClaimedCount는 1이다
- [x] [정상] Attendance.TryClaim — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 2026-12-10으로 하면 LastClaimDate는 2026-12-10이다

### 경계

- [x] [경계] Attendance.TryClaim — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 같은 날 2026-12-09로 하면 false를 돌려준다 (이미 동작)
- [x] [경계] Attendance.TryClaim — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 같은 날 2026-12-09로 실패하면 ClaimedCount는 7 그대로다 (이미 동작)
- [x] [경계] Attendance.CanClaim — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 2026-12-10으로 물으면 true다 (이미 동작)
- [x] [경계] Attendance.TryClaim — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 며칠을 건너 2026-12-20으로 하면 보상은 젬 10(1일차)이다
- [x] [경계] Attendance.TryClaim — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 며칠을 건너 2026-12-20으로 하면 ClaimedCount는 1이다
- [x] [경계] Attendance.TryClaim — 처음 상태에서 2026-12-01부터 2026-12-07까지 하루씩 일곱 번 받은 뒤 2026-12-08로 하면 보상은 젬 10(1일차)이고 ClaimedCount는 1이다
- [x] [경계] Attendance.GetHighlightedDay — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 과거 날짜 2026-12-05로 물으면 null이다
- [x] [경계] Attendance.IsDayClaimed — 받은 칸 수 7, 마지막 수령일 2026-12-09일 때 과거 날짜 2026-12-05로 1~7일차를 물으면 모두 true다 (이미 동작)
- [x] [경계] Attendance.GetHighlightedDay — 받은 칸 수 7, 마지막 수령일 2026-12-09에서 2026-12-10으로 새 바퀴 1일차를 받은 뒤 2026-12-10으로 물으면 2다

### 예외

- [x] [예외] Attendance.GetHighlightedDay — 받은 칸 수 7, 날짜 손상으로 만들었을 때 2026-12-10으로 물으면 null이다 (ADR-004)
- [x] [예외] Attendance.IsDayClaimed — 받은 칸 수 7, 날짜 손상으로 만들었을 때 2026-12-10으로 1~7일차를 물으면 모두 true다 (이미 동작)
- [x] [예외] Attendance.TryClaim — 받은 칸 수 7, 날짜 손상으로 만들었을 때 2026-12-10으로 하면 false를 돌려준다 (이미 동작)
- [x] [예외] Attendance.TryClaim — 받은 칸 수 7, 날짜 손상으로 만들었을 때 2026-12-10으로 실패하면 ClaimedCount는 7 그대로다 (이미 동작)

## 3. 완료 조건 대조


| 완료 조건 (EditMode)                                                                                       | 시나리오                                                                                             |
| ------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------ |
| Given 받은 칸 수 6, 마지막 수령일 12월 8일일 때, When 12월 9일로 칸 표시를 계산하면, Then 1\~6일차는 받은 칸이고 이번에 받을 칸(강조)은 7일차다.    | \[정상\] IsDayClaimed — 6, 12-09면 1\~6일차 true / 7일차 false / \[정상\] GetHighlightedDay — 6, 12-09면 7 |
| Given 받은 칸 수 6, 마지막 수령일 12월 8일일 때, When 12월 9일로 `TryClaim`을 하면, Then 보상은 젬 100(7일차)이고 받은 칸 수는 7이다.     | \[정상\] TryClaim — 6, 12-09면 젬 100 / ClaimedCount 7                                               |
| Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 12월 9일로 칸 표시를 계산하면, Then 7칸 모두 받은 칸이고 강조할 칸은 없다.               | \[정상\] IsDayClaimed — 7, 12-09면 1\~7일차 true / \[정상\] GetHighlightedDay — 7, 12-09면 null          |
| Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 12월 10일로 칸 표시를 계산하면, Then 받은 칸이 없고 이번에 받을 칸은 1일차다.             | \[정상\] IsDayClaimed — 7, 12-10이면 1\~7일차 false / \[정상\] GetHighlightedDay — 7, 12-10이면 1          |
| Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 12월 10일로 `TryClaim`을 하면, Then 보상은 젬 10(1일차)이고 받은 칸 수는 1이다.     | \[정상\] TryClaim — 7, 12-10이면 true, 젬 10 / ClaimedCount 1                                         |
| Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 12월 9일로 `TryClaim`을 하면, Then 실패하고 받은 칸 수는 7 그대로다.              | \[경계\] TryClaim — 7, 같은 날 12-09면 false / ClaimedCount 7 그대로                                      |
| Given 받은 칸 수 7, 마지막 수령일 12월 9일일 때, When 며칠을 건너 12월 20일로 `TryClaim`을 하면, Then 보상은 1일차 보상이고 받은 칸 수는 1이다. | \[경계\] TryClaim — 7, 12-20이면 젬 10 / ClaimedCount 1                                               |


모든 EditMode 완료 조건에 시나리오가 있다.

완료 조건 밖에서 더한 시나리오 (시그니처에서 나옴):

- [정상] TryClaim — 새 바퀴 수령 뒤 LastClaimDate는 12-10 (ADR-002 "수령하면 LastClaimDate를 오늘로")
- [경계] CanClaim — 받은 칸 수 7이어도 다음 날이면 true (ADR-001, ADR-002)
- [경계] TryClaim — 처음 상태에서 일곱 번 받은 뒤 여덟 번째는 1일차 (ADR-002 한 바퀴)
- [경계] GetHighlightedDay / IsDayClaimed — 받은 칸 수 7에서 과거 날짜면 강조 null, 7칸 체크 (ADR-002 "새 바퀴 표시는 CanClaim이 true일 때만")
- [경계] GetHighlightedDay — 새 바퀴 1일차를 받은 날은 2일차 강조 (ADR-002)
- [예외] 날짜 손상, 받은 칸 수 7 — 강조 null, 7칸 체크, TryClaim 실패 (ADR-004, 이슈 3에서 이 이슈로 미룬 분기)

## 4. Play로 확인

- [x] Given 저장된 받은 칸 수를 6, 마지막 수령일을 어제로 바꿨을 때, When 창을 열면, Then 1~6일차가 체크되고 7일차가 강조되고 수령 버튼이 활성이다.
- [x] Given 위 상태에서, When 수령 버튼을 누르면, Then 젬이 100 늘고, 7칸 모두 체크되고, 어느 칸도 강조되지 않고, 수령 버튼이 회색이다.
- [x] Given 7일차를 받은 상태에서 저장된 마지막 수령일을 어제로 바꿨을 때, When Play를 시작해 창을 열면, Then 체크가 모두 꺼지고, 1일차가 강조되고, 수령 버튼이 활성이다.
- [x] Given 위 상태에서, When 수령 버튼을 누르면, Then 젬이 10 늘고 1일차만 체크된다.