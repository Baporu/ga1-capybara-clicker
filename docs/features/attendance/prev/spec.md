# 출석 체크 확정 설계서

원본 기획: [spec-original.md](spec-original.md)

## 기능 개요

하루에 한 번 출석하면 보상을 받는다. 7일이 한 바퀴이며, 7일차를 받으면 다음 출석은 1일차로 돌아간다.

## 확정 규칙

| 항목 | 결정 |
| --- | --- |
| 하루의 기준 | 자정 기준 달력 날짜. 시간은 `ITimeProvider`로 분리하고, 지금은 기기 로컬 날짜(`DateTime.Now.Date`)를 쓴다. 서버 연동 시 구현체만 교체한다. |
| 진행 | 지금 바퀴에서 받은 칸 수(`ClaimedCount`, 0~7)로 진행을 센다. 수령하면 1 늘고, 하루를 걸러도 그대로다. 7인 상태에서 수령하면 새 바퀴로 보고 1로 만들며 1일차 보상을 준다. 이번에 받을 칸은 받은 칸 수가 7이면 1일차, 아니면 받은 칸 수 + 1일차다. |
| 7일차 이후 표시 | 7일차를 받기 전에는 7일차를 강조한다. 7일차를 받은 날에는 7칸 모두 체크하고 강조는 어느 칸에도 켜지 않는다. 다음 날(수령 가능해진 때)부터 새 바퀴로 보고 체크를 모두 지우고 1일차를 강조한다. 이 계산도 오늘 날짜를 받는 엔티티 메서드가 한다. |
| 보상 표 | `AttendanceRewardTableSO`를 `Assets/07_Data`에 둔다. 칸마다 `Currency`(종류+수량) 하나. 칸 수가 7이 아니면 엔티티 생성 시 검증 오류. |
| 저장 | `ClaimedCount`(지금 바퀴에서 받은 칸 수, 0~7)와 `LastClaimDate`(`yyyy-MM-dd` 문자열) 두 값만 저장한다. 키는 `{이메일}_Attendance_ClaimedCount`, `{이메일}_Attendance_LastClaimDate`. 받은 칸의 체크는 `ClaimedCount`와 오늘 날짜로 계산한다. |
| 수령 순서 | 상태 저장 후 재화 지급. 도중에 꺼지면 플레이어가 손해 보는 쪽이 중복 수령보다 안전하다. |
| 수령 가능 조건 | 오늘 날짜가 `LastClaimDate`보다 뒤일 때만 가능하다(`today > last`). 저장된 날짜가 없으면(첫 접속) 가능하다. 시계를 과거로 돌리면 수령 불가이며 진행과 체크는 그대로 둔다. |
| 날짜 재확인 | 창을 열 때와 수령 버튼을 누를 때마다 날짜를 다시 확인한다. 수령 시점에 이미 받은 날짜면 실패로 처리하고 화면을 다시 그린다. `Update`로 시계를 감시하지 않는다. |

## 기본 보상 값

| 일차 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 보상 | 젬 10 | 골드 500 | 골드 1,000 | 젬 40 | 골드 2,000 | 젬 60 | 젬 100 |

값은 기획자가 인스펙터에서 고친다.

## 화면 (`UI_AttendancePopup` 프리팹)

HUD의 `AttendanceButton`을 누르면 팝업이 열린다. 프리팹과 자식 이름을 그대로 쓰고 코드로 UI를 새로 만들지 않는다.

게임 씬에 들어왔을 때 오늘 수령할 수 있으면 팝업을 자동으로 한 번 연다.

- 씬에 들어올 때 한 번만 판단한다. 앱 복귀나 팝업을 닫은 뒤에는 다시 자동으로 열지 않는다.
- 로그인해서 게임 씬에 다시 들어오면 그때 다시 판단한다.
- 오늘 이미 받았으면 열지 않는다.

| 상태 | 표시 |
| --- | --- |
| 받은 칸 | 슬롯의 `Check` 켬 |
| 오늘 받을 칸 | 슬롯의 `Highlight` 켬 |
| 못 받는 칸 | 슬롯의 `Highlight` 끔 |
| 오늘 받을 수 있음 | `ClaimButton` 활성, `MessageText`("오늘 출석 보상을 받으세요.") 표시 |
| 오늘 이미 받음 | `ClaimButton` 비활성(Button의 Disabled Color로 회색), `MessageText` 숨김. 강조는 다음에 받을 칸으로 옮긴다. |

슬롯 한 칸의 표시는 `UI_AttendanceSlot`이 맡는다.

| 대상 | 내용 |
| --- | --- |
| `Day` | `N일차` |
| `Amount` | `+수량` (`ToFormattedString()`). 종류는 아이콘이 알려 주므로 "골드/젬" 글자는 쓰지 않는다. |
| `Coin` | 보상 종류에 맞춰 `UI_ic_gold` 또는 `UI_ic_gem`(`03_Sprite/UI/Icon`)으로 교체. 두 스프라이트는 슬롯 인스펙터에 연결한다. |

프리팹 구조상 주의할 점:

- `Slot7`은 `Days`가 아니라 `Window` 바로 아래에 있고 `Panel`, `FxRays`, `FxGlow`, `FxSparkle`이 더 있다. `Highlight`, `Check`, `Day`, `Amount`, `Coin` 이름은 다른 슬롯과 같다. 그래서 경로로 찾지 않고 인스펙터에서 슬롯 7개를 배열로 연결한다.
- 프리팹의 현재 `Highlight`/`Check` 활성 상태와 슬롯 글자는 샘플이다. 코드가 시작할 때 모든 슬롯을 다시 설정한다.
- 화면은 `Start`에서 현재 상태를 한 번 그리고, `OnAttendanceChanged` 이벤트를 구독해 바뀔 때만 다시 그리며, 파괴될 때 구독을 해제한다.

## 코드 구조

`Assets/01_Script/Outgame/Attendance/` 아래에 기존 5계층 구조를 따른다.

| 계층 | 파일 | 역할 |
| --- | --- | --- |
| 2.UseCase | `ClaimAttendanceUseCase` | `CanExecute`와 `Execute`. 순서는 날짜 확인, 상태 저장, 재화 지급. 실패하면 아무것도 바꾸지 않는다. |
| 3.Manager | `AttendanceManager` | `SingletonBehaviour<T>` 상속. 현재 상태를 들고 조회·변경을 맡고 `OnAttendanceChanged` 이벤트를 발생시킨다. UI를 모른다. |
| 4.Domain | `Attendance`, `AttendanceRewardTableSO`, `IAttendanceRepository`, `ITimeProvider` | 진행·날짜 규칙과 검증. 저장 방법을 드러내지 않는다. |
| 5.Repository | `PlayerPrefsAttendanceRepository`, `SystemTimeProvider` | 계정(이메일)별 저장. 서버 연동 시 저장소 구현체와 시간 구현체만 바꾼다. |
| UI | `UI/Attendance/UI_AttendancePopup`, `UI_AttendanceSlot` | 그리고 입력만 받는다. 규칙은 판단하지 않고 유스케이스와 매니저에 넘긴다. |
| 테스트 | `Test/Editor/Attendance/AttendanceTest` | 가짜 `ITimeProvider`로 아래 상황을 검증한다. |

테스트 항목:

- 첫 접속에 1일차를 받을 수 있다.
- 같은 날 두 번째 수령은 실패한다.
- 하루를 건너뛰어도 일차가 유지된다.
- 7일차를 받은 다음 출석은 1일차로 돌아간다.
- 7일차를 받은 날에는 7칸 모두 체크되고 강조는 없으며, 다음 날에는 체크가 모두 지워지고 1일차가 강조된다.
- 시계를 과거로 돌리면 수령할 수 없고 진행은 그대로다.
- 보상 표의 칸 수가 7이 아니면 검증 오류가 난다.

## 에디터에서 하는 작업

- `UI_AttendancePopup` 프리팹에 컴포넌트를 붙이고 슬롯 7개, `ClaimButton`, `MessageText`, 스프라이트를 연결한다.
- `AttendanceRewardTableSO` 에셋을 `07_Data`에 만들고 위 보상 값을 넣는다.
- GameScene의 `--- Manager ---` 아래에 `AttendanceManager` 오브젝트를 둔다.
- HUD의 `AttendanceButton`에 팝업 열기를 연결한다.

## 범위 밖

- 서버 시간과 서버 저장(서버가 생길 때 구현체만 교체한다).
- 연속 출석 보너스, 하루를 거르면 초기화하는 규칙.
- 한 칸에 골드와 젬을 함께 주는 보상.
- 시계를 앞당기는 어뷰징 방어.
- 팝업 열고 닫는 연출, 시계를 과거로 돌렸을 때의 안내 팝업.
