# 이슈 6. 게임 씬 진입 시 자동 열기

- 기준 문서: [issues.md](issues.md#이슈-6-게임-씬-진입-시-자동-열기), [prd.md](prd.md)
- 승인: 시그니처 2026-12-08 (자율 루프), 시나리오 2026-12-08 (자율 루프)

## 1. 시그니처

구현 본문 없이 선언만 적는다. 이슈 1~5의 시그니처는 바꾸지 않는다. 이번 이슈는 공개 멤버를 더하지 않고, `UI_AttendanceButton`에 Unity 메시지 메서드 하나와 유스케이스 필드 하나를 더한다.

이번 이슈에서 넣지 않는 것:

- 앱 복귀나 창을 닫은 뒤의 자동 다시 열기 (issues.md 이슈 6, ADR-007)
- `AttendanceButton`의 `RedDot`(수령 가능 알림) (ADR-007, 정의서에 없음)
- 손상된 날짜의 안내와 복구 (prd.md Out of Scope)

### `UI_AttendanceButton` — `Assets/01_Script/UI/Attendance/UI_AttendanceButton.cs`

종류: MonoBehaviour. 이슈 1의 멤버(`_button`, `_popup`, `Awake`, `OnClick`)는 그대로 두고 아래를 더한다.

- `private ClaimAttendanceUseCase _claimUseCase`
  - `Awake`에서 `new ClaimAttendanceUseCase()`로 만든다. `UI_AttendancePopup`의 `_claimUseCase`와 같은 이름, 같은 방식이다.
- `private void Start()`
  - 한 번만 `_claimUseCase.CanExecute()`를 묻는다 (ADR-007, 수령 버튼과 같은 판단).
  - `true`이면 `_popup.gameObject.SetActive(true)`로 창을 켠다. 켜질 때 창이 스스로 현재 상태를 그린다(`UI_AttendancePopup.OnEnable`).
  - `false`이면 아무것도 하지 않는다. 오늘 이미 받았거나 날짜가 손상된 계정이면 `AttendanceManager.CanClaim()`이 `false`이므로 창은 열리지 않는다(이슈 3).
  - `Start`는 모든 매니저의 `Awake`가 끝난 뒤에 돌므로 출석 상태를 읽을 수 있다 (ADR-007).
  - 앱 복귀(`OnApplicationFocus`)나 창을 닫을 때는 다시 판단하지 않는다. 다시 로그인해서 씬에 들어오면 `Start`가 다시 돈다.

실패하는 경우:

- 새 예외는 없다.

### 그 밖의 타입

`ClaimAttendanceUseCase`, `AttendanceManager`, `UI_AttendancePopup`, `Attendance`는 바꾸지 않는다.

### 만드는 것과 대조


| 만드는 것                                              | 정한 타입                                                              | 파일                                     |
| -------------------------------------------------- | ------------------------------------------------------------------ | -------------------------------------- |
| UI: `UI_AttendanceButton`의 `Start`에서 한 번 판단해 창을 켠다 | `UI_AttendanceButton.Start()`, `UI_AttendanceButton._claimUseCase` | `UI/Attendance/UI_AttendanceButton.cs` |


## 2. 테스트 시나리오

이번 이슈에는 EditMode 시나리오가 없다. 더하는 것은 Unity가 부르는 `private` 메시지 메서드 `Start`와 그 안의 창 켜기뿐이고, 씬 진입과 UI 활성화는 EditMode 테스트 대상이 아니다(issues.md 이슈 6). 판단에 쓰는 `ClaimAttendanceUseCase.CanExecute()`와 그 아래의 `Attendance.CanClaim(today)`는 앞 이슈에서 이미 시나리오와 테스트가 있다. 이 이슈가 바꾸는 도메인·유스케이스·공개 멤버도 없다.

### 정상

없음.

### 경계

없음.

### 예외

없음.

## 3. 완료 조건 대조

완료 조건 (EditMode)은 "없음"이다. 이유: 씬 진입과 UI 활성화는 EditMode 테스트 대상이 아니다(issues.md 이슈 6). 게임 씬 진입 때의 자동 열기는 `## 4. Play로 확인`에서 사람이 본다.

완료 조건 밖에서 더한 시나리오: 없음.

## 4. Play로 확인

- [x] Given 오늘 받을 보상이 있을 때, When 로그인해서 게임 씬에 들어오면, Then 출석 창이 자동으로 열려 있고 수령 버튼이 활성이다.
- [x] Given 오늘 이미 받았을 때, When 로그인해서 게임 씬에 들어오면, Then 출석 창이 열리지 않는다.
- [x] Given 자동으로 열린 창을 받지 않고 닫았을 때, When 게임을 계속하거나 다른 창으로 전환했다가 돌아오면, Then 창이 다시 자동으로 열리지 않는다.
- [x] Given 자동으로 열린 창을 닫았을 때, When HUD 출석 버튼을 누르면, Then 창이 열리고 수령할 수 있다.
- [x] Given 날짜가 손상된 계정일 때, When 게임 씬에 들어오면, Then 출석 창이 열리지 않는다.
- [x] Given 계정 A로 오늘 보상을 받았을 때, When Play를 다시 시작해 아직 받지 않은 계정 B로 로그인하면, Then 출석 창이 자동으로 열린다.