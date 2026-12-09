# 이슈 1. 출석 창 열고 7일 보상 보기

- 기준 문서: [issues.md](issues.md#이슈-1-출석-창-열고-7일-보상-보기), [prd.md](prd.md)
- 승인: 시그니처 2026-12-08, 시나리오 2026-12-08 (ac-verifier 검증 후 3개 추가 2026-12-08, 테스트 전)

## 1. 시그니처

구현 본문 없이 선언만 적는다. 이번 이슈에서 넣지 않는 것: `LastClaimDate`, `CanClaim`, `TryClaim`, `OnAttendanceChanged`, 칸 표시 계산, 수령 버튼 연결(이슈 2·3).

### `AttendanceReward` — `Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceReward.cs`

종류: `[Serializable]` class (`UpgradeSpec`에 대응)

- `[SerializeField] private CurrencyType _type`
- `[SerializeField] private double _amount`
- `CurrencyType Type { get; }`
- `double Amount { get; }`

실패하는 경우: 없음. 값 검증은 `Attendance` 생성자가 한다(ADR-003).

### `AttendanceRewardTableSO` — `Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceRewardTableSO.cs`

종류: ScriptableObject (`UpgradeSpecTableSO`에 대응), `[CreateAssetMenu(fileName = "AttendanceRewardTable", menuName = "CapybaraClicker/Attendance Reward Table")]`

- `[SerializeField] private List<AttendanceReward> _rewards`
- `IReadOnlyList<AttendanceReward> Rewards { get; }` — 리스트 순서가 일차 순서

실패하는 경우: 없음

### `IReadOnlyAttendance` — `Assets/01_Script/Outgame/Attendance/4.Domain/IReadOnlyAttendance.cs`

종류: interface (`IReadOnlyUpgrade`에 대응)

- `int ClaimedCount { get; }`
- `Currency GetReward(int day)`

### `Attendance` — `Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs`

종류: class, `IReadOnlyAttendance` 구현 (`Upgrade`에 대응)

- `public const int DayCount = 7`
- `Attendance(IReadOnlyList<AttendanceReward> rewards)` — 받은 칸 수 0으로 시작
- `int ClaimedCount { get; }`
- `Currency GetReward(int day)` — `day`는 1~7

실패하는 경우 (메시지 형식은 `Upgrade.ValidateSpec`을 따른다):

- `rewards`가 null이면 `ArgumentNullException`
- 줄 수가 7이 아니면 `ArgumentException`, 메시지에 현재 줄 수
- 어떤 줄이 null이면 `ArgumentException`, 메시지에 `N일차`
- 수량이 0 이하, NaN, 무한대면 `ArgumentOutOfRangeException`, 메시지에 `N일차`와 현재 값
- 재화 종류가 정의되지 않은 값이거나 `CurrencyType.Count`면 `ArgumentOutOfRangeException`, 메시지에 `N일차`
- `GetReward`의 `day`가 1~7 밖이면 `ArgumentOutOfRangeException`

### `AttendanceManager` — `Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs`

종류: `SingletonBehaviour<AttendanceManager>` (`UpgradeManager`에 대응)

- `[SerializeField] private AttendanceRewardTableSO _rewardTable`
- `protected override void Awake()` — `base.Awake()` 후 `_rewardTable.Rewards`로 엔티티를 만든다
- `IReadOnlyAttendance Get()` — `UpgradeManager.Get(type)`과 같은 모양. 프로퍼티 `Attendance`는 매니저 안의 `new Attendance(...)`와 이름이 겹쳐 쓰지 않는다

실패하는 경우:

- `Awake`에서 `_rewardTable`이 null이면 `InvalidOperationException`("AttendanceManager에 AttendanceRewardTableSO가 연결되지 않았습니다.")
- 표가 잘못됐으면 `Attendance` 생성자의 예외가 그대로 올라간다

### UI — `Assets/01_Script/UI/Attendance/`

| 타입 | 인스펙터 필드 | 메서드 |
| --- | --- | --- |
| `UI_AttendanceButton` | `Button _button`, `UI_AttendancePopup _popup` | `private void Awake()`(onClick 연결), `private void OnClick()`(창 `SetActive(true)`) |
| `UI_AttendancePopup` | `UI_AttendanceSlot[] _slots`(7), `Button _closeButton`, `Button _claimButton`, `GameObject _messageText` | `private void OnEnable()`(다시 그리기), `private void Refresh()`, `private void Close()` |
| `UI_AttendanceSlot` | `TMP_Text _dayText`(프리팹의 `Day`가 `Amount`에 Linked라서 `"N일차\n+수량"` 두 줄을 쓴다, 2026-12-08 변경), `Image _coinImage`, `GameObject _check`, `GameObject _highlight`, `Sprite _goldSprite`, `Sprite _gemSprite` | `public void Set(int day, Currency reward, bool isChecked, bool isHighlighted)` |

### 정한 결정

| 결정 | 내용 |
| --- | --- |
| 생성자 인자 | SO가 아니라 `IReadOnlyList<AttendanceReward> rewards`를 받는다. 완료 조건의 "보상 표가 null"은 `rewards`가 null인 경우다. |
| 이슈 1의 강조 | `UI_AttendancePopup`이 임시로 "체크 모두 끔, 강조는 1일차만"을 그린다. 이슈 2에서 엔티티의 칸 표시 계산으로 바꾼다. |
| 완료 조건 밖 검증 | null 줄과 잘못된 재화 종류도 일차를 적어 예외를 던진다(ADR-003). |
| 매니저 조회 이름 | `Get()` |

## 2. 테스트 시나리오

"기본 보상 표"는 젬 10, 골드 500, 골드 1,000, 젬 40, 골드 2,000, 젬 60, 젬 100 7줄이다(ADR-003).

### 정상

- [x] [정상] Attendance 생성자 — 기본 보상 표 7줄이면 예외 없이 만들어진다
- [x] [정상] Attendance.ClaimedCount — 기본 보상 표로 새로 만들면 0이다
- [x] [정상] Attendance.GetReward — 기본 보상 표에서 2일차를 조회하면 골드 500이다
- [x] [정상] Attendance.GetReward — 기본 보상 표에서 1~7일차를 차례로 조회하면 표의 같은 순서 줄과 종류·수량이 같다

### 경계

- [x] [경계] Attendance.GetReward — 기본 보상 표에서 1일차를 조회하면 젬 10이다
- [x] [경계] Attendance.GetReward — 기본 보상 표에서 7일차를 조회하면 젬 100이다
- [x] [경계] Attendance.GetReward — day가 0이면 ArgumentOutOfRangeException을 던진다
- [x] [경계] Attendance.GetReward — day가 8이면 ArgumentOutOfRangeException을 던진다
- [x] [경계] Attendance 생성자 — 줄 수가 6이면 ArgumentException을 던진다
- [x] [경계] Attendance 생성자 — 줄 수가 8이면 ArgumentException을 던진다
- [x] [경계] Attendance 생성자 — 3일차 수량이 0이면 메시지에 3일차가 적힌 ArgumentOutOfRangeException을 던진다
- [x] [경계] Attendance 생성자 — 3일차 수량이 1이면 예외 없이 만들어진다
- [x] [경계] Attendance.GetReward — 배열로 만든 보상 표에서 day가 0이면 ArgumentOutOfRangeException을 던진다
- [x] [경계] Attendance.GetReward — 배열로 만든 보상 표에서 day가 8이면 ArgumentOutOfRangeException을 던진다

### 예외

- [x] [예외] Attendance 생성자 — rewards가 null이면 ArgumentNullException을 던진다
- [x] [예외] Attendance 생성자 — 3일차 수량이 -1이면 메시지에 3일차가 적힌 ArgumentOutOfRangeException을 던진다
- [x] [예외] Attendance 생성자 — 3일차 수량이 NaN이면 메시지에 3일차가 적힌 ArgumentOutOfRangeException을 던진다
- [x] [예외] Attendance 생성자 — 3일차 수량이 양의 무한대면 메시지에 3일차가 적힌 ArgumentOutOfRangeException을 던진다
- [x] [예외] Attendance 생성자 — 3일차 수량이 음의 무한대면 메시지에 3일차가 적힌 ArgumentOutOfRangeException을 던진다
- [x] [예외] Attendance 생성자 — 3일차 줄이 null이면 메시지에 3일차가 적힌 ArgumentException을 던진다
- [x] [예외] Attendance 생성자 — 3일차 재화 종류가 CurrencyType.Count면 메시지에 3일차가 적힌 ArgumentOutOfRangeException을 던진다
- [x] [예외] Attendance 생성자 — 3일차 재화 종류가 정의되지 않은 값(99)이면 메시지에 3일차가 적힌 ArgumentOutOfRangeException을 던진다

## 3. 완료 조건 대조

| 완료 조건 (EditMode) | 시나리오 |
| --- | --- |
| Given 7줄짜리 보상 표가 있을 때, When `Attendance`를 만들면, Then 예외 없이 만들어지고 받은 칸 수는 0이다. | [정상] 생성자 — 기본 보상 표 7줄이면 예외 없이 만들어진다 / [정상] ClaimedCount — 새로 만들면 0이다 |
| Given 기본 값 보상 표로 만든 `Attendance`가 있을 때, When 1일차와 7일차 보상을 조회하면, Then 각각 젬 10과 젬 100이다. | [경계] GetReward — 1일차면 젬 10 / [경계] GetReward — 7일차면 젬 100 |
| Given 기본 값 보상 표로 만든 `Attendance`가 있을 때, When 2일차 보상을 조회하면, Then 골드 500이다. | [정상] GetReward — 2일차면 골드 500 |
| Given 줄 수가 6이나 8인 보상 표가 있을 때, When `Attendance`를 만들면, Then 예외가 난다. | [경계] 생성자 — 줄 수 6 / [경계] 생성자 — 줄 수 8 |
| Given 수량이 0, 음수, NaN, 무한대인 줄이 있는 보상 표가 있을 때, When `Attendance`를 만들면, Then 예외가 나고 메시지에 몇 일차가 잘못됐는지 적혀 있다. | [경계] 수량 0 / [예외] 수량 -1 / [예외] 수량 NaN / [예외] 수량 양의 무한대 / [예외] 수량 음의 무한대 |
| Given 보상 표가 null일 때, When `Attendance`를 만들면, Then 예외가 난다. | [예외] 생성자 — rewards가 null |

모든 EditMode 완료 조건에 시나리오가 있다.

완료 조건 밖에서 더한 시나리오 (시그니처에서 나옴):

- [정상] GetReward — 1~7일차가 표의 같은 순서 줄과 같다
- [경계] GetReward — day 0, day 8
- [경계] GetReward — 배열로 만든 보상 표에서 day 0, day 8 (2026-12-08 ac-verifier 검증으로 추가. List로만 만들면 범위 검사가 없어도 List 인덱서 예외로 통과해서, 배열로 빈 곳을 드러낸다)
- [경계] 생성자 — 3일차 수량 1이면 예외 없음
- [예외] 생성자 — 3일차 줄 null, 재화 종류 `Count`, 정의되지 않은 재화 종류

`AttendanceManager`는 MonoBehaviour 싱글톤이라 시나리오로 만들지 않았다. 표 미연결 예외는 아래 Play 확인에 있다.

## 4. Play로 확인

- [x] Given 게임 씬에 들어왔을 때, When 아무것도 누르지 않으면, Then 출석 창은 닫혀 있다.
- [x] Given 게임 씬에서, When HUD의 출석 버튼을 누르면, Then 출석 창이 열린다.
- [x] Given 출석 창이 열렸을 때, When 칸들을 보면, Then 7칸 모두 `Day`에 `N일차`가 적혀 있다.
- [x] Given 출석 창이 열렸을 때, When 칸들을 보면, Then `Amount`에 `+수량`(`ToFormattedString()`)이 적혀 있고, `Coin`이 보상 종류에 맞는 골드 또는 젬 아이콘이다. `Slot7`도 다른 칸과 같다.
- [x] Given 출석 창이 열렸을 때, When 칸들을 보면, Then 모든 칸의 `Check`가 꺼져 있고 1일차만 `Highlight`가 켜져 있다. 프리팹의 샘플 상태(`Slot1` 체크, `Slot2` 강조)는 남아 있지 않다.
- [x] Given 출석 창이 열렸을 때, When 수령 버튼을 보면, Then 회색(비활성)이고 `MessageText`는 숨겨져 있다.
- [x] Given 출석 창이 열렸을 때, When 닫기 버튼을 누르면, Then 창이 닫히고, 출석 버튼으로 다시 열 수 있다.
- [x] Given 보상 표 에셋의 2일차 수량을 바꿨을 때, When 창을 열면, Then 바꾼 수량이 보인다.
- [x] Given `AttendanceManager`에 보상 표가 연결되지 않았을 때, When Play를 시작하면, Then 보상 표가 연결되지 않았다는 예외가 Console에 난다.
