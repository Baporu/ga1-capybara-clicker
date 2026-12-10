# 이슈 5. 앱 복귀 시 날짜 반영

- 기준 문서: [issues.md](issues.md#이슈-5-앱-복귀-시-날짜-반영), [prd.md](prd.md)
- 승인: 시그니처 2026-12-08 (자율 루프), 시나리오 2026-12-08 (자율 루프)

## 1. 시그니처

구현 본문 없이 선언만 적는다. 이슈 1~4의 시그니처는 바꾸지 않는다. 이번 이슈는 공개 멤버를 더하지 않고, `AttendanceManager`에 Unity 메시지 메서드 하나를 더한다.

이번 이슈에서 넣지 않는 것:

- 창을 열어 둔 채 자정을 넘길 때의 자동 갱신 (ADR-007의 알려진 단점, prd.md Out of Scope)
- 날짜가 바뀐 경우에만 이벤트 내기, "마지막으로 확인한 날짜" 상태 (ADR-007의 대안)
- 앱 복귀 시 창 자동 열기 (ADR-007의 대안), 게임 씬 진입 시 자동 열기(이슈 6)

### `AttendanceManager` — `Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs`

종류: MonoBehaviour(싱글톤, `SingletonBehaviour<AttendanceManager>`). 이슈 1~4의 멤버는 그대로 두고 아래를 더한다.

- `private void OnApplicationFocus(bool hasFocus)`
  - `hasFocus`가 `true`이면(앱이 포커스를 다시 얻으면) `OnAttendanceChanged`를 지금 출석 상태(`_attendance`)로 한 번 낸다 (ADR-007)
  - `hasFocus`가 `false`이면(포커스를 잃으면) 아무것도 하지 않는다
  - 날짜가 바뀌었는지는 따로 보지 않는다. 화면은 이벤트를 받아 `ITimeProvider`의 오늘 날짜로 다시 그린다 (ADR-007 "한 번 더 그리는 비용은 작다")
- `event Action<IReadOnlyAttendance> OnAttendanceChanged`: 선언은 그대로다. 내는 때가 "수령에 성공할 때"와 "앱이 포커스를 다시 얻을 때" 둘이 되므로 주석만 맞춘다.

실패하는 경우:

- 새 예외는 없다.

### UI — `UI_AttendancePopup`

바꾸지 않는다. 이미 `Awake`에서 `OnAttendanceChanged`를 구독하고 받으면 `Refresh()`로 칸 표시, 수령 버튼 `interactable`, `MessageText`를 다시 그린다. 창을 켜지 않으므로 닫혀 있던 창은 닫힌 채로 남는다.

### 만드는 것과 대조

| 만드는 것 | 정한 타입 | 파일 |
| --- | --- | --- |
| 3.Manager 포커스를 다시 얻을 때 `OnAttendanceChanged`를 한 번 낸다 | `AttendanceManager.OnApplicationFocus(bool hasFocus)` | `Outgame/Attendance/3.Manager/AttendanceManager.cs` |

## 2. 테스트 시나리오

이번 이슈에는 EditMode 시나리오가 없다. 더하는 것은 Unity가 부르는 `private` 메시지 메서드 `OnApplicationFocus` 하나뿐이고, 앱 포커스는 EditMode에서 재현할 수 없다(issues.md 이슈 5, ADR-007 "이 동작은 EditMode 테스트가 아니라 Play로 확인한다"). 이 이슈가 바꾸는 도메인·유스케이스·공개 멤버도 없다.

### 정상

없음.

### 경계

없음.

### 예외

없음.

## 3. 완료 조건 대조

완료 조건 (EditMode)은 "없음"이다. 이유: 앱 포커스는 EditMode에서 재현할 수 없다(issues.md 이슈 5). 포커스 복귀 때의 이벤트와 화면 갱신은 `## 4. Play로 확인`에서 사람이 본다.

완료 조건 밖에서 더한 시나리오: 없음.

## 4. Play로 확인

- [x] Given 오늘 이미 받아 창의 수령 버튼이 회색일 때, When 다른 창으로 전환한 뒤 PC 날짜를 다음 날로 바꾸고 게임 창으로 돌아오면, Then 수령 버튼이 활성이 되고, 다음 칸이 강조되고, `MessageText`가 보인다.
- [x] Given 위 상태에서, When 수령 버튼을 누르면, Then 다음 칸의 보상을 받는다.
- [x] Given 날짜가 바뀌지 않았을 때, When 다른 창으로 전환했다가 돌아오면, Then 화면이 그대로이고 오류가 나지 않는다.
- [x] Given 출석 창이 닫혀 있을 때, When 날짜가 바뀐 뒤 게임 창으로 돌아오면, Then 창은 저절로 열리지 않는다.
- [x] Given 게임 창에 포커스를 둔 채 창을 열어 두었을 때, When PC 날짜를 다음 날로 바꾸면, Then 수령 버튼은 회색 그대로다(알려진 단점, 창을 다시 열면 갱신된다).
