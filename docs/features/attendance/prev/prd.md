# 출석 체크 PRD

- 원본 기획: [spec-original.md](spec-original.md)
- 확정 설계: [spec.md](spec.md)

## 1. 개요

하루에 한 번 출석하면 보상(골드 또는 젬)을 받는다. 7일이 한 바퀴이며, 7일차를 받으면 다음 출석은 1일차로 돌아간다. 하루를 걸러도 일차는 유지된다.

TODO: 배경과 목표(왜 만드는지, 기대하는 효과)
TODO: 성공 기준(측정할 수 있다면)

## 2. 사용자 스토리

- 플레이어로서, HUD의 출석 버튼을 눌러 출석 창을 열고 1일차부터 7일차까지의 칸과 칸마다 받을 보상을 볼 수 있다.
- 플레이어로서, 오늘 받을 칸에서 보상 수령을 눌러 보상을 받을 수 있다.
- 플레이어로서, 받은 칸에 체크가 표시되어 내가 어디까지 받았는지 알 수 있다.
- 플레이어로서, 오늘 이미 받았다면 수령 버튼이 비활성(회색)으로 보여 더 받을 수 없음을 알 수 있다.
- 플레이어로서, 하루 출석하지 않아도 진행이 유지되어 불이익 없이 이어서 받을 수 있다.
- 플레이어로서, 7일차를 받은 다음 출석에서 1일차 보상부터 다시 받을 수 있다.
- 기획자로서, 보상 표(`AttendanceRewardTableSO`)의 값을 인스펙터에서 고쳐 칸별 보상을 조정할 수 있다.

TODO: 인수 조건(각 스토리별)

## 3. 기술 결정

ADR 형식(Context / Decision / Alternatives / Consequences)으로 적는다. 전체 구조를 고른 결정은 ADR-006이며, 나머지 ADR은 그 구조 위에서 정해진다. `spec.md`와 다른 부분은 이 장의 결정이 우선한다.

### ADR-001. 날짜 판단과 시간 출처

상태: 확정

**Context**

- 정의서는 "하루에 한 번"만 정했다. 하루의 경계와 오늘 날짜의 출처가 정해져야 수령 가능 판단, 저장 값, 테스트 방법이 정해진다.
- 지금은 서버가 없다. 재화와 업그레이드도 PlayerPrefs로 기기에만 저장한다.
- 규칙 코드가 시계를 직접 읽으면 EditMode 테스트에서 날짜를 바꿔 볼 수 없다.

**Decision**

- 하루는 자정 기준 로컬 달력 날짜다. 시각은 버리고 날짜만 비교한다.
- 오늘 날짜는 `ITimeProvider.Today`(`DateTime Today { get; }`)로 얻는다. 지금 구현체 `SystemTimeProvider`는 `DateTime.Now.Date`를 돌려준다.
- 엔티티의 규칙 메서드는 받은 `today`에 시각이 섞여 있어도 `today.Date`로 잘라서 비교한다. 날짜만 비교한다는 규칙을 시간 출처에 맡기지 않고 엔티티가 지킨다.
- `Attendance` 엔티티의 규칙 메서드는 시계를 읽지 않고 오늘 날짜(`DateTime today`)를 인자로 받는다. 오늘 날짜는 `AttendanceManager`가 `ITimeProvider`에 물어서 넘긴다.
- 수령 가능 조건은 "마지막 수령 날짜가 없거나 `today > LastClaimDate`"다. 같은 날과 과거 날짜(시계를 과거로 돌린 경우)는 수령할 수 없고, 진행과 체크는 그대로 둔다.

**Alternatives**

- 마지막 수령 후 24시간: 받을 수 있는 시각이 매일 밀려서 "오늘 받았는지"를 플레이어가 알기 어렵다.
- 새벽 N시 경계: 기획 값이 하나 늘지만 지금 요구가 없다.
- 엔티티가 `DateTime.Now`를 직접 읽기: 코드는 짧지만 테스트에서 날짜를 바꿀 수 없다.
- 처음부터 서버 시간: 가장 안전하지만 서버가 없어 지금 구현할 수 없다.
- 같은 날만 막고 과거 날짜는 허용: 시계를 어제로 돌렸다가 다시 오늘로 돌아오면 중복 수령이 된다.

**Consequences**

- 좋은 점: 판단이 `today > LastClaimDate` 한 줄이라 같은 날과 과거 날짜가 한 규칙으로 막힌다.
- 좋은 점: 테스트는 날짜를 인자로 넣어 첫 접속, 같은 날, 건너뛰기, 과거 날짜를 모두 확인할 수 있다.
- 좋은 점: 서버 시간으로 바꿀 때는 `ITimeProvider` 구현체만 바꾸면 된다.
- 단점: 기기 시계를 앞당기는 어뷰징은 막지 못한다.
- 단점: 시간대 이동이나 시계 오차로 정상 플레이어가 하루 늦게 받을 수 있다.
- 단점: 서버가 날짜 판정까지 맡게 되면 수령 유스케이스를 서버 응답을 기다리게 바꿔야 한다. 이것은 어느 구조를 골라도 같아서 ADR-006의 선택 기준에서 뺐다.

### ADR-002. 진행 방식 (하루 걸러도 유지, 7일차 이후 1일차 복귀)

상태: 확정

**Context**

- 정의서는 "7일이 한 바퀴"라고만 했다. 하루를 거른 경우와 7일차를 받은 뒤가 비어 있다.
- 확정 설계(`spec.md`)에서 거르면 유지, 7일차 다음은 1일차로 정했다.
- 엔티티가 무엇을 들고 있느냐에 따라 체크 표시를 계산하는 방법이 달라진다.

**Decision**

- `Attendance` 엔티티는 지금 바퀴에서 받은 칸 수 `ClaimedCount`(0~7)와 마지막 수령 날짜 `LastClaimDate`를 든다.
- 수령하면 `ClaimedCount`를 1 늘리고 `LastClaimDate`를 오늘로 바꾼다. 하루를 걸러도 `ClaimedCount`는 그대로다.
- `ClaimedCount`가 7인 상태에서 수령하면 새 바퀴로 보고 `ClaimedCount`를 1로 만든다. 받는 보상은 1일차 보상이다.
- 이번에 받을 칸은 `ClaimedCount`가 7이면 1일차, 아니면 `ClaimedCount + 1`일차다.
- 화면 표시도 오늘 날짜를 받는 엔티티 메서드로 계산한다.
  - 7일차를 받기 전에는 7일차를 강조한다.
  - 7일차를 받은 날에는 7칸 모두 체크하고, 강조는 어느 칸에도 켜지 않는다. 받을 칸이 체크된 칸뿐이라 강조할 칸이 없다.
  - 다음 날(수령 가능해진 때)부터는 새 바퀴로 보고 체크를 모두 지우고 1일차를 강조한다.
  - 새 바퀴 표시(체크를 모두 지우고 1일차 강조)는 `CanClaim(today)`가 `true`일 때만 한다. 그 밖에는 받은 칸 수 그대로 체크하고, 받은 칸 수가 1~6이면 다음 칸을, 7이면 어느 칸도 강조하지 않는다.

**Alternatives**

- 연속 출석(하루 거르면 1일차부터): 정의서에 없는 처벌 규칙이 생기고 판단이 늘어난다.
- 7일차에서 멈춤: "한 바퀴"라는 표현과 맞지 않는다.
- 다음에 받을 칸 번호 `NextDay`(0~6)를 들기(처음 설계안): 7일차를 받는 즉시 0으로 돌아가서 같은 날 체크가 모두 사라진다. 마지막 날에 7칸이 모두 찬 모습을 보여 줄 수 없어서 받은 칸 수로 바꿨다.

**Consequences**

- 좋은 점: 거르기에 대한 예외 코드가 없다. 체크와 강조를 값 하나와 오늘 날짜로 계산하므로 칸별 저장 값과 어긋날 일이 없다.
- 좋은 점: 7일차를 받은 날에 한 바퀴를 다 채운 모습을 보여 줄 수 있다.
- 단점: "7칸이 다 찼는지, 새 바퀴인지"가 오늘 날짜에 따라 달라서 표시 규칙도 날짜를 받아야 한다. 테스트할 경우가 하나 늘어난다.
- 단점: 연속 출석 보상 같은 동기 부여 장치는 없다.

### ADR-003. 보상 값 관리 (ScriptableObject 표)

상태: 확정

**Context**

- 칸마다 골드나 젬 하나를 준다. 밸런스 조정이 잦을 수 있다.
- 업그레이드는 `UpgradeSpecTableSO`에 `[Serializable]` 행(`UpgradeSpec`)을 담아 기획 값을 관리한다.
- `Currency`는 `readonly struct`이고 `[Serializable]`이 아니어서 ScriptableObject에 바로 담을 수 없다.

**Decision**

- `AttendanceRewardTableSO`를 `Assets/07_Data`에 에셋으로 둔다. 안에는 `[Serializable]` 행 `AttendanceReward`(재화 종류 `CurrencyType`, 수량) 7줄을 둔다. 리스트 순서가 일차 순서다.
- 행은 읽을 때 `Currency`로 바꿔서 돌려준다.
- 표의 검증은 `Attendance` 엔티티의 생성자가 한다. 줄 수가 7이 아니거나 수량이 0 이하, NaN, 무한대면 예외를 던진다. 이것은 `Upgrade.ValidateSpec`과 같은 방식이다.
- 표가 매니저에 연결되지 않았으면 매니저가 예외를 던진다. 이것은 `UpgradeManager`와 같은 방식이다.
- 기본 값은 젬 10, 골드 500, 골드 1,000, 젬 40, 골드 2,000, 젬 60, 젬 100이다.

**Alternatives**

- 코드 상수: 값을 고칠 때마다 컴파일이 필요하다.
- 한 칸에 여러 재화(`Currency[]`): 정의서의 "골드나 젬"과 맞지 않고 슬롯 표시가 복잡해진다.
- `Currency`에 `[Serializable]` 추가: 직렬화하려면 재화 도메인의 구조를 바꿔야 해서 이번 범위를 벗어난다.
- 서버에서 받기: 서버가 없다.

**Consequences**

- 좋은 점: 기획자가 인스펙터에서 값을 고친다. 업그레이드 표와 같은 방식이라 익숙하다.
- 좋은 점: 잘못된 표는 게임 시작 시 예외로 바로 드러난다.
- 단점: 행 클래스를 `Currency`로 바꾸는 단계가 한 겹 더 있다.
- 단점: 7칸이 코드 상수와 프리팹 슬롯 수에 고정되어 있다. 칸 수를 바꾸려면 표, 코드, 프리팹을 함께 고쳐야 한다.

### ADR-004. 저장 방식과 저장 값

상태: 확정

**Context**

- 출석 상태는 계정마다 따로 저장해야 한다.
- 재화와 업그레이드는 PlayerPrefs에 `{이메일}_...` 키로 저장한다. 서버 저장은 프로젝트 범위에 있지만 아직 코드가 없다.
- 규칙에 따라 저장소는 판단하지 않고, 바뀐 항목만 저장한다. 저장 방법은 5.Repository만 안다.

**Decision**

- 4.Domain에 `IAttendanceRepository`를 둔다. 메서드는 `int LoadClaimedCount()`, `bool TryLoadLastClaimDate(out DateTime? lastClaimDate)`, `void Save(int claimedCount, DateTime lastClaimDate)`다. 모양은 `IUpgradeRepository`를 따른다.
  - `TryLoadLastClaimDate`가 `true`이고 `null`을 주면 기록이 없는 것(첫 접속)이다. `true`이고 날짜를 주면 정상이다.
  - 저장된 문자열을 날짜로 읽지 못하면(손상) `false`를 돌려준다. 저장소는 읽기 결과만 알리고 수령 가능 여부는 판단하지 않는다.
- 5.Repository의 `PlayerPrefsAttendanceRepository`가 구현한다.
  - 키는 `{이메일}_Attendance_ClaimedCount`, `{이메일}_Attendance_LastClaimDate`다.
  - 날짜는 `yyyy-MM-dd` 문자열(InvariantCulture)로 저장한다.
- 두 값은 수령할 때 항상 함께 바뀌므로 수령할 때 한 번에 저장한다.
- 매니저의 `Awake`에서 로그인한 이메일로 구현체를 만든다. 로그인 정보가 없으면 다른 매니저처럼 LoginScene을 연다.
- 저장된 칸 수가 범위를 벗어나면(음수나 7 초과) 불러올 때 0~7로 맞춘다. 이것은 `PlayerPrefsUpgradeRepository.LoadLevel`의 보정과 같은 방식이다.
- 저장된 날짜가 손상되었으면 수령 불가로 본다.
  - 매니저는 `TryLoadLastClaimDate`가 `false`이면 경고 로그를 남기고, 손상 여부를 엔티티 생성자에 넘긴다.
  - 엔티티는 손상 상태이면 `CanClaim(today)`가 항상 `false`다. 받은 칸 수와 체크 표시는 그대로 보여 준다.
  - 손상 상태의 칸 표시는 "오늘 이미 받은 상태"와 같다. 받은 칸 수가 1~6이면 다음 칸을 강조하고, 7이면 7칸 모두 체크하고 강조는 없다(`GetHighlightedDay`가 `null`). ADR-002의 "새 바퀴 표시는 `CanClaim(today)`가 `true`일 때만"을 따르면 저절로 이렇게 된다.

**Alternatives**

- 칸별 수령 여부 `bool` 7개: 저장 값이 많고 진행 값과 어긋날 수 있다.
- JSON 한 덩어리: 값이 둘뿐이라 과하다. 기존 저장소는 값별로 저장한다.
- 상태를 통째로 Load/Save하는 저장소: 기존 `IUpgradeRepository`의 모양과 달라진다(ADR-006의 B안).
- 날짜를 Ticks(`long`)로 저장: PlayerPrefs에 `long`이 없고, 사람이 읽을 수 없다.
- 손상된 날짜를 "기록 없음(수령 가능)"으로 보기: 날짜 값을 깨뜨리는 것만으로 다시 받을 수 있어서 중복 수령 경로가 된다.
- 손상된 날짜를 저장소가 `DateTime.MaxValue`로 바꿔 돌려주기: 결과는 같지만 "수령 불가"라는 규칙이 저장소에 숨어서 저장소는 판단하지 않는다는 규칙에 어긋난다.
- 서버 저장: 서버가 없다.

**Consequences**

- 좋은 점: 서버 저장으로 바꿀 때 구현체만 바꾸면 된다. 키 형식이 기존과 같아서 계정별 분리가 그대로 된다.
- 좋은 점: PlayerPrefs를 열어 사람이 상태를 확인하고 테스트용으로 고칠 수 있다.
- 단점: 같은 이유로 플레이어도 값을 쉽게 고칠 수 있다.
- 단점: 키 두 개에 나눠 저장하므로, 저장 도중 종료되면 두 값이 어긋날 가능성이 아주 작게 남는다.
- 좋은 점: 저장 값이 손상되어도 중복 수령은 생기지 않는다.
- 단점: 날짜가 손상된 계정은 게임 안에서 복구할 방법이 없어 출석 보상을 계속 받을 수 없다. 저장 값을 직접 고치거나 지워야 한다.
- 단점: 손상 여부를 엔티티까지 넘기므로 생성자 인자가 하나 늘고, 테스트할 경우도 하나 늘어난다.

### ADR-005. 수령 순서 (상태 저장 후 재화 지급)

상태: 확정

**Context**

- 수령은 출석 상태 변경과 재화 지급, 두 매니저를 거친다. 두 일 사이에 앱이 꺼지면 한쪽만 반영된다.
- 규칙에 따라 도메인 사이를 엮는 일은 유스케이스가 하고, 매니저는 다른 도메인의 매니저를 부르지 않는다(로그인 정보 예외만 허용).

**Decision**

- `ClaimAttendanceUseCase`가 순서를 맡는다.
  - `CanExecute()`: `AttendanceManager.CanClaim()`을 묻는다.
  - `Execute()`는 아래 순서로 처리한다.
    1. `AttendanceManager.TryClaim(out Currency reward)`가 엔티티를 바꾸고, 저장하고, `OnAttendanceChanged`를 낸다.
    2. 1이 성공하면 `CurrencyManager.Add(reward)`로 지급한다.
  - 실패하면 아무것도 바꾸지 않고 `false`를 돌려준다.
- 이것은 `PurchaseUpgradeUseCase`(`TrySpend` → `TryLevelUp`)와 같은 모양이다.

**Alternatives**

- 재화 지급 먼저: 출석 상태를 저장하기 전에 꺼지면 다시 받을 수 있다. 이것은 중복 수령 경로가 된다.
- `AttendanceManager`가 `CurrencyManager`를 직접 호출: 매니저 사이의 참조 규칙에 어긋난다.
- 트랜잭션과 롤백: PlayerPrefs에는 트랜잭션이 없고, 이 기능에는 과하다.

**Consequences**

- 좋은 점: 어떤 순간에 꺼져도 중복 수령은 생기지 않는다.
- 좋은 점: 업그레이드 구매와 같은 순서라 검수가 쉽다.
- 단점: 두 단계 사이에 꺼지면 보상을 잃는다. 복구 수단은 없다.
- 단점: 출석 이벤트가 재화 이벤트보다 먼저 난다. 두 이벤트를 모두 구독하는 화면은 순서에 기대지 않아야 한다.

### ADR-006. 파일, 폴더, 이름 구성 (전체 구조)

상태: 확정

**Context**

- 출석 기능의 전체 구조로 세 안을 비교했다.
  - A안: 엔티티 중심으로 업그레이드와 같은 모양.
  - B안: 불변 값 객체와 명세.
  - C안: 계정의 `IAuthService`처럼 출석 서비스 인터페이스.
- 우리는 업그레이드를 엔티티, 읽기 전용 인터페이스, 매니저, 유스케이스로 만들어 봤다. 받은 코드를 읽고 검수하려면 같은 모양이어야 한다.
- 서버가 날짜를 판정하게 바꿀 때는 어느 안이든 수령 유스케이스를 서버 응답을 기다리게 바꿔야 한다. 그래서 서버 전환은 이번 선택의 기준이 아니다.

**Decision**

A안을 고른다. 업그레이드와 같은 모양으로 아래 파일을 만든다.

| 위치 | 파일 | 업그레이드에서 대응하는 것 |
| --- | --- | --- |
| `Outgame/Attendance/2.UseCase` | `ClaimAttendanceUseCase` | `PurchaseUpgradeUseCase` |
| `Outgame/Attendance/3.Manager` | `AttendanceManager` | `UpgradeManager` |
| `Outgame/Attendance/4.Domain` | `Attendance` | `Upgrade` |
| `Outgame/Attendance/4.Domain` | `IReadOnlyAttendance` | `IReadOnlyUpgrade` |
| `Outgame/Attendance/4.Domain` | `AttendanceReward` | `UpgradeSpec` |
| `Outgame/Attendance/4.Domain` | `AttendanceRewardTableSO` | `UpgradeSpecTableSO` |
| `Outgame/Attendance/4.Domain` | `IAttendanceRepository` | `IUpgradeRepository` |
| `Outgame/Attendance/4.Domain` | `ITimeProvider` | (새로 생김) |
| `Outgame/Attendance/5.Repository` | `PlayerPrefsAttendanceRepository` | `PlayerPrefsUpgradeRepository` |
| `Outgame/Attendance/5.Repository` | `SystemTimeProvider` | (새로 생김) |
| `UI/Attendance` | `UI_AttendancePopup` | (새로 생김, 슬롯을 묶는 창) |
| `UI/Attendance` | `UI_AttendanceSlot` | `UI_UpgradeItem` |
| `UI/Attendance` | `UI_AttendanceButton` | (새로 생김, HUD 버튼으로 창을 엶, ADR-007) |
| `Test/Editor/Attendance` | `AttendanceTest` | `UpgradeTest` |
| `Assets/07_Data` | `AttendanceRewardTable.asset` | `UpgradeSpecTable` 에셋 |

이름과 역할:

- `Attendance`: `ClaimedCount`, `LastClaimDate`, 보상 표를 들고 규칙 메서드를 가진다.
  - 규칙 메서드는 `CanClaim(today)`, `TryClaim(today, out Currency reward)`, 칸 표시 계산이며, 모두 오늘 날짜를 인자로 받는다.
  - 생성자는 둘이다. 앞 이슈의 테스트가 그대로 컴파일되도록 기존 생성자를 남기고 오버로드를 더한다.
    - `Attendance(IReadOnlyList<AttendanceReward> rewards)`: 받은 칸 수 0, 마지막 수령일 없음, 손상 아님으로 시작한다. 본문은 `: this(rewards, 0, null, false)`로 넘긴다.
    - `Attendance(IReadOnlyList<AttendanceReward> rewards, int claimedCount, DateTime? lastClaimDate, bool isLastClaimDateCorrupted)`: 저장된 상태로 만든다(이슈 3).
    - `claimedCount`가 0~7 밖이면 `ArgumentOutOfRangeException`을 던진다(범위 보정은 저장소가 먼저 한다).
    - `isLastClaimDateCorrupted`가 `true`이면 `lastClaimDate`는 보지 않는다. 매니저는 이때 `null`을 넘긴다.
  - `TryClaim`이 실패하면 `reward`는 `default(Currency)`다.
  - `LastClaimDate`는 `DateTime? LastClaimDate { get; }`로 공개한다. `null`은 수령 기록이 없다는 뜻이다(저장소의 `TryLoadLastClaimDate(out DateTime? lastClaimDate)`와 같은 타입).
  - 칸 표시 계산은 메서드 둘이다.
    - `bool IsDayClaimed(int day, DateTime today)`: day일차(1~7)가 받은 칸으로 보이는지. day가 1~7 밖이면 `GetReward`처럼 `ArgumentOutOfRangeException`을 던진다.
    - `int? GetHighlightedDay(DateTime today)`: 강조할 칸(1~7). 강조할 칸이 없으면(7일차를 받은 날, ADR-002) `null`이다.
    - 이름은 "이번에 받을 칸"이 아니라 "강조"로 짓는다. 오늘 이미 받았어도 강조는 다음 칸으로 옮기고, 7일차를 받은 날에는 강조가 없어서 ADR-002의 "이번에 받을 칸"과 값이 다른 경우가 있다.
- `IReadOnlyAttendance`: 화면과 유스케이스가 엔티티를 읽기만 하게 하는 인터페이스다.
  - 상태를 바꾸지 않는 `ClaimedCount`, `LastClaimDate`, `GetReward(day)`, `CanClaim(today)`, `IsDayClaimed(day, today)`, `GetHighlightedDay(today)`를 둔다. `TryClaim`은 두지 않는다.
- `AttendanceManager`: 엔티티, `ITimeProvider`, 저장소를 조립하는 싱글톤이다.
  - `ITimeProvider`는 `Awake`에서 `new SystemTimeProvider()`로 만들어 `_timeProvider` 필드에 둔다. 저장소를 만드는 방식과 같다.
  - `CanClaim()`과 `TryClaim(out Currency reward)`는 오늘 날짜를 `ITimeProvider`에 물어서 엔티티에 넘긴다.
  - 칸 표시도 같은 방식으로 `IsDayClaimed(int day)`와 `GetHighlightedDay()`를 두고 오늘 날짜를 채워 엔티티에 넘긴다. UI는 `ITimeProvider`를 모르므로 이 매니저 메서드를 부른다.
  - 상태가 바뀌면 `event Action<IReadOnlyAttendance> OnAttendanceChanged`를 낸다.
- `ITimeProvider`: 지금은 출석만 쓰므로 출석 도메인의 `4.Domain`에 둔다.

**Alternatives**

- B안(불변 값 객체 + 명세): 부작용이 없어 테스트는 가장 쉽다. 하지만 상태를 값 객체로 들고 다니는 첫 사례가 되어 검수 기준이 없다. 기존 명세(`ISpecification`)는 입력 검증에만 써 왔다.
- C안(출석 서비스 인터페이스): 계정 도메인과 모양이 같고, 서버 전환이 구현체 교체로 끝나 보인다. 하지만 판정이 5.Repository로 내려가서 "저장소는 규칙을 판단하지 않는다"와 충돌하고, 코드 양이 가장 많다. 서버 전환의 이점은 위 Context처럼 실제 차이가 아니다.

**Consequences**

- 좋은 점: 업그레이드와 파일, 이름, 메서드 모양이 1:1로 대응해서 받은 코드를 같은 기준으로 검수할 수 있다.
- 좋은 점: 엔티티 규칙은 날짜를 인자로 받아 EditMode 테스트에서 가짜 시계 없이 검증할 수 있다.
- 단점: 엔티티가 가변이다. 매니저 밖에는 `IReadOnlyAttendance`만 보여 줘야 상태가 몰래 바뀌지 않는다.
- 단점: 서버가 판정하게 바꿀 때는 매니저의 `TryClaim`, 수령 유스케이스, 화면(응답 대기 상태)을 함께 고쳐야 한다.
- 단점: 다른 도메인이 시간을 쓰게 되면 `ITimeProvider`를 `Core`로 옮겨야 한다.

### ADR-007. 화면 갱신 방식과 슬롯 구성

상태: 확정

**Context**

- 제공된 `UI_AttendancePopup` 프리팹과 자식 이름을 그대로 써야 하고, 코드로 UI를 만들지 않는다.
- `Slot7`은 `Days`가 아니라 `Window` 바로 아래에 있고 자식 구성도 다르다. 하지만 `Highlight`, `Check`, `Day`, `Amount`, `Coin` 이름은 같다.
- 화면은 이벤트로만 다시 그리고, `Update`에서 값을 읽지 않는다.
- 창을 열어 둔 채나 앱이 백그라운드에 있는 동안 날짜가 바뀔 수 있다.
- HUD 프리팹에는 직접 작성한 스크립트가 없고, `AttendanceButton`의 onClick도 비어 있다. GameScene의 HUD 인스턴스에는 `UI_Currency`가 씬 오버라이드로 붙어 있다.
- `UI_AttendancePopup`은 아직 GameScene에 배치되어 있지 않다. 프리팹은 씬 오브젝트를 참조할 수 없다.
- 오늘 받을 보상이 있는데 플레이어가 출석 버튼을 누르지 않으면 받지 않고 지나갈 수 있다. 그래서 게임 씬에 들어올 때 수령할 수 있으면 창을 자동으로 연다.

**Decision**

- `UI_AttendancePopup`은 다음을 맡는다.
  - 창이 켜질 때 현재 상태를 그리고, `OnAttendanceChanged`를 구독하며, 파괴될 때 구독을 해제한다.
  - `ClaimButton`은 `ClaimAttendanceUseCase.Execute()`를 부르고, `interactable`은 `CanExecute()`로 정한다. 비활성이면 Button의 Disabled Color로 회색이 된다.
  - `MessageText`는 수령할 수 있을 때만 보인다.
  - `CloseButton`은 창을 끈다.
- `UI_AttendanceSlot` 7개는 경로로 찾지 않고 인스펙터 배열로 연결한다. 각 슬롯은 다음을 그린다.
  - `Day`: `N일차`.
  - `Amount`: `+수량`(`ToFormattedString()`).
  - `Coin`: 보상 종류에 맞는 `UI_ic_gold` 또는 `UI_ic_gem` 스프라이트.
  - `Check`와 `Highlight`: 켜고 끈다.
- 날짜는 창을 열 때, 수령 버튼을 누를 때, 앱에 복귀할 때 다시 확인한다.
  - 앱 복귀(포커스를 다시 얻을 때) 시 `AttendanceManager`가 `OnAttendanceChanged`를 한 번 낸다.
  - 이 동작은 EditMode 테스트가 아니라 Play로 확인한다.
- 창을 여는 일은 새 스크립트 `UI_AttendanceButton`(`UI/Attendance`)이 맡는다.
  - GameScene의 HUD 인스턴스에서 `AttendanceButton`에 붙이고(씬 오버라이드, `UI_Currency`와 같은 방식), 인스펙터로 `UI_AttendancePopup`을 연결한다.
  - 버튼을 누르면 창을 켠다(`SetActive(true)`).
- 게임 씬에 들어올 때의 자동 열기도 `UI_AttendanceButton`이 맡는다.
  - `Start`에서 한 번만 `ClaimAttendanceUseCase.CanExecute()`를 묻고, 수령할 수 있으면 창을 켠다.
  - `Start`는 모든 매니저의 `Awake`가 끝난 뒤에 돌아서 출석 상태를 읽을 수 있다.
  - 앱 복귀나 창을 닫은 뒤에는 다시 자동으로 열지 않는다. 다시 로그인해서 씬에 들어오면 `Start`가 다시 돌아 다시 판단한다.
- `UI_AttendancePopup` 프리팹 인스턴스는 GameScene의 `--- UI ---` 아래에 두고, 꺼진 상태로 시작한다.
  - 창이 켜질 때마다(`OnEnable`) 현재 상태를 다시 그린다. 이것이 "창을 열 때 날짜 재확인"이다.
- `AttendanceButton`의 `RedDot`(수령 가능 알림)은 정의서에 없어서 쓰지 않는다. 꺼진 상태 그대로 둔다.

**Alternatives**

- `Update`에서 날짜를 감시: 프로젝트의 화면 규칙에 어긋나고 매 프레임 시계를 읽는다.
- 경로로 슬롯 찾기: `Slot7`의 위치가 달라 깨지기 쉽다.
- 슬롯을 코드로 생성: UI 규칙에 어긋난다.
- 앱 복귀 때 날짜가 바뀐 경우에만 이벤트: 매니저가 "마지막으로 확인한 날짜"를 따로 들어야 해서 상태가 늘어난다. 한 번 더 그리는 비용은 작다.
- HUD 전체를 맡는 `UI_Hud` 스크립트: 지금 HUD에서 출석 외에 맡길 일이 없고, 재화 표시는 이미 `UI_Currency`가 따로 맡는다.
- 창이 HUD 버튼 참조를 받아 스스로 구독: 창이 꺼진 상태로 시작하면 `Start`가 돌지 않아서 버튼을 구독할 수 없다.
- 버튼 onClick에 인스펙터로 `GameObject.SetActive`를 직접 연결: 코드는 없지만 연결이 씬 데이터에만 있어서 검수할 때 보이지 않는다.
- HUD 프리팹 안에 창을 넣기: 프리팹 구조가 바뀌고 `UI_AttendancePopup`이 별도 프리팹으로 제공된 의도와 맞지 않는다.
- 자동 열기를 `AttendanceManager`가 하기: 매니저는 UI를 몰라야 한다는 규칙에 어긋난다.
- 자동 열기를 창(`UI_AttendancePopup`)이 스스로 하기: 창은 꺼진 상태로 시작해서 `Start`가 돌지 않으므로 스스로 켜질 수 없다.
- 앱 복귀 때도 자동 열기: 날짜가 바뀌지 않았어도 백그라운드에서 돌아올 때마다 창이 열려 플레이를 방해한다. 날짜가 바뀐 경우만 열려면 매니저가 "마지막으로 확인한 날짜"를 따로 들어야 한다.

**Consequences**

- 좋은 점: 자정을 넘긴 채 백그라운드에 있다가 돌아와도 화면이 맞게 바뀐다. 구독 방식이 `UI_UpgradeItem`과 같다.
- 좋은 점: `Slot7`의 구조가 달라도 슬롯 코드는 하나로 충분하다.
- 단점: 앱을 떠나지 않고 창을 열어 둔 채 자정을 넘기면, 수령 버튼이 회색이라 누를 수 없다. 창을 다시 열거나 앱에 복귀해야 갱신된다.
- 단점: 앱 복귀 갱신은 자동 테스트가 없고 Play로만 확인한다.
- 좋은 점: 여는 버튼, 창, 슬롯이 각자 스크립트 하나씩이라 역할이 겹치지 않는다.
- 단점: `UI_AttendanceButton`과 창 연결이 씬 오버라이드라서, HUD 프리팹을 다른 씬에 놓으면 다시 연결해야 한다.
- 좋은 점: 수령 버튼과 같은 `CanExecute()`로 판단하므로, 자동으로 열린 창은 항상 수령할 수 있는 상태다.
- 단점: 앱을 켜 둔 채 자정을 넘기면 새 날의 보상이 있어도 창이 자동으로 열리지 않는다. 플레이어가 버튼을 눌러야 한다.
- 단점: `UI_AttendanceButton`이 버튼 연결과 자동 열기 두 가지를 맡는다.
- 단점: 자동 열기는 EditMode 테스트가 없고 Play로 확인한다.

## 4. Out of Scope

이번 출석 기능에서 만들지 않는 것이다. 구현 중에 있으면 좋겠다고 생각되더라도 더하지 않는다.

### 규칙과 보상

- 연속 출석 보너스, 하루를 거르면 1일차로 초기화하는 규칙 (ADR-002)
- 놓친 날을 보충해서 받는 기능 (`CLAUDE.md`에서 상점·광고가 범위 밖)
- 한 칸에 골드와 젬을 함께 주는 보상 (ADR-003)
- 칸 수를 7이 아닌 값으로 바꾸는 것 (ADR-003)
- 누적 출석 일수, 지난 바퀴 기록 (`CLAUDE.md`에서 통계 화면이 범위 밖)

### 시간과 서버

- 서버 시간과 서버 저장. 프로젝트 범위(`CLAUDE.md`)에는 게임 서버 저장이 있지만 출석에서는 이번에 하지 않는다.
  - 서버 시간으로 바꾸는 것은 `ITimeProvider` 구현체 교체로 끝난다(ADR-001).
  - 서버가 날짜를 판정하고 저장하게 바꾸는 것은 수령 유스케이스, 매니저의 `TryClaim`, 화면(응답 대기 상태)을 함께 고쳐야 한다(ADR-006).
- 서버에 대비한 비동기(콜백, Task) 인터페이스를 미리 만드는 것
- `ITimeProvider`를 미리 `Core`로 옮기는 것 (다른 도메인이 쓰게 될 때 옮긴다, ADR-006)
- 시계를 앞당기는 어뷰징 방어 (ADR-001)
- UTC 사용이나 시간대 변경 감지 (ADR-001)

### 예외 상황의 안내와 복구

- 시계를 과거로 돌렸을 때의 안내 팝업 (ADR-001)
- 손상된 날짜의 자동 초기화, 안내, 복구 (ADR-004)
- 수령 도중 꺼져 잃은 보상의 복구 (ADR-005)

### 화면과 연출

- 창을 열어 둔 채 자정이 지날 때 자동 갱신 (ADR-007의 알려진 단점으로 둔다)
- 다음 출석까지 남은 시간 표시
- 이미 받은 날의 "내일 다시 오세요" 같은 문구. `MessageText`는 숨기기만 한다.
- `AttendanceButton`의 `RedDot` 수령 가능 알림. 꺼진 상태 그대로 둔다(ADR-007).
- 전체 수령 버튼 (`Attend_BtnClaimAll.png`는 쓰지 않는다)
- 팝업 열고 닫는 연출
- 수령 연출과 7일차 특별 연출. 프리팹의 `Confetti`, `Sparkle`, `FxRays`, `FxGlow`, `FxSparkle`은 프리팹 그대로 두고 코드로 켜거나 움직이지 않는다.
- 수령 시 효과음
- 보상 획득 토스트나 플로터
- `N일차` 문구 현지화

### 개발 편의

- Play에서 날짜를 넘기는 디버그 메뉴나 치트
- 보상 표의 `OnValidate` 에디터 검증 (검증은 엔티티 생성자에서 한다, ADR-003)

## 5. 용어 정의

| 용어 | 뜻 | 코드 이름 |
| --- | --- | --- |
| 출석 | 하루에 한 번 보상을 받는 행동과 그 기능 | `AttendanceManager` |
| 일차(칸) | 한 바퀴를 이루는 7칸 중 하나. 1일차부터 7일차까지 | `Slot1`~`Slot7` |
| 한 바퀴 | 1일차부터 7일차까지 받는 한 주기 | |
| 받은 칸 수 | 지금 바퀴에서 받은 칸의 수(0~7). 체크와 다음 칸은 이 값과 오늘 날짜로 계산한다 | `ClaimedCount` |
| 마지막 수령일 | 마지막으로 보상을 받은 날짜 | `LastClaimDate` |
| 보상 표 | 칸마다 보상(재화 종류와 수량)을 정한 기획 값 표 | `AttendanceRewardTableSO`, `AttendanceReward` |
| 재화 | 골드와 젬 | `Currency`, `CurrencyType.Gold`, `CurrencyType.Gem` |
| 시간 출처 | 오늘 날짜를 알려 주는 대상. 지금은 기기 시계 | `ITimeProvider` |
| 출석 창 | 출석 칸과 수령 버튼이 있는 팝업 | `UI_AttendancePopup` |

TODO: 용어 추가 및 기획 용어와 코드 이름 확정
