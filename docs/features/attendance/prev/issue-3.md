# 이슈 3. 출석 상태 저장

- 기준 문서: [issues.md](issues.md#이슈-3-출석-상태-저장), [prd.md](prd.md)
- 승인: 시그니처 2026-12-08 (자율 루프), 시나리오 2026-12-08 (자율 루프)

## 1. 시그니처

구현 본문 없이 선언만 적는다. 이슈 1·2의 시그니처는 바꾸지 않고 더한다.

이번 이슈에서 넣지 않는 것:

- `ClaimedCount`가 7일 때의 수령(새 바퀴)과 칸 표시 분기(이슈 4). 손상 상태에서 받은 칸 수 7의 강조 `null`(ADR-004)도 이 분기에 들어가므로 이슈 4에서 다룬다.
- 앱 복귀 시 `OnAttendanceChanged`(이슈 5), 게임 씬 진입 시 자동 열기(이슈 6)
- 손상된 날짜의 자동 초기화, 안내, 복구(Out of Scope)

### `IAttendanceRepository` — `Assets/01_Script/Outgame/Attendance/4.Domain/IAttendanceRepository.cs`

종류: interface (`IUpgradeRepository`에 대응, ADR-004)

- `int LoadClaimedCount()` — 저장된 받은 칸 수. 구현체가 0~7로 맞춰 돌려준다
- `bool TryLoadLastClaimDate(out DateTime? lastClaimDate)` — `true`이고 `null`이면 기록 없음(첫 접속), `true`이고 날짜면 정상, 저장된 값을 날짜로 읽지 못하면(손상) `false`
- `void Save(int claimedCount, DateTime lastClaimDate)` — 두 값을 함께 저장한다

### `PlayerPrefsAttendanceRepository` — `Assets/01_Script/Outgame/Attendance/5.Repository/PlayerPrefsAttendanceRepository.cs`

종류: class, `IAttendanceRepository` 구현 (`PlayerPrefsUpgradeRepository`에 대응, ADR-004)

- `PlayerPrefsAttendanceRepository(string email)` — 계정마다 따로 저장하도록 이메일을 든다
- `int LoadClaimedCount()` — 키 `{이메일}_Attendance_ClaimedCount`의 정수(없으면 0)를 0~7로 맞춰 돌려준다
- `bool TryLoadLastClaimDate(out DateTime? lastClaimDate)` — 키 `{이메일}_Attendance_LastClaimDate`가 없으면 `true`, `null`. 있으면 `yyyy-MM-dd` InvariantCulture로 읽어 `true`, 날짜
- `void Save(int claimedCount, DateTime lastClaimDate)` — 받은 칸 수는 정수로, 날짜는 `yyyy-MM-dd` InvariantCulture 문자열로 저장한다

실패하는 경우:

- `TryLoadLastClaimDate`: 저장된 문자열을 `yyyy-MM-dd`로 읽지 못하면 `false`, `lastClaimDate`는 `null`. 수령 가능 여부는 판단하지 않는다
- 예외는 던지지 않는다

### `Attendance` — `Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs`

종류: class, `IReadOnlyAttendance` 구현. 기존 생성자는 남기고 오버로드를 더한다(ADR-006). `IReadOnlyAttendance`는 바꾸지 않는다.

- `Attendance(IReadOnlyList<AttendanceReward> rewards)` — 본문을 `: this(rewards, 0, null, false)`로 넘긴다
- `Attendance(IReadOnlyList<AttendanceReward> rewards, int claimedCount, DateTime? lastClaimDate, bool isLastClaimDateCorrupted)` — 저장된 상태로 만든다
  - `isLastClaimDateCorrupted`가 `true`이면 `lastClaimDate`는 보지 않는다(매니저는 이때 `null`을 넘긴다)
- `bool CanClaim(DateTime today)` — 손상 상태이면 항상 `false` (ADR-004). 그 밖은 이슈 2와 같다
- `bool TryClaim(DateTime today, out Currency reward)` — `CanClaim`이 `false`이면 실패하므로 손상 상태에서는 항상 실패한다
- `bool IsDayClaimed(int day, DateTime today)`, `int? GetHighlightedDay(DateTime today)` — 이슈 2와 같다. 손상 상태의 표시는 "오늘 이미 받은 상태"와 같다(ADR-004)

실패하는 경우:

- `rewards`의 검증은 이슈 1과 같다(null이면 `ArgumentNullException` 등)
- `claimedCount`가 0~7 밖이면 `ArgumentOutOfRangeException`, 매개변수 이름은 `claimedCount`, 메시지에 현재 값 (범위 보정은 저장소가 먼저 한다)
- 손상 상태의 `TryClaim`: `false`, `reward`는 `default(Currency)`, `ClaimedCount`는 그대로

### `AttendanceManager` — `Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs`

종류: `SingletonBehaviour<AttendanceManager>`. 이슈 1·2의 멤버에 더한다. 공개 멤버는 더하지 않는다.

- `private const string LoginSceneName = "LoginScene"` (`UpgradeManager`와 같다)
- `private IAttendanceRepository _repository`
- `Awake` — `base.Awake()` 다음 아래 순서(`UpgradeManager`와 같은 순서)
  1. `AccountManager.Instance.Email`이 없으면 경고 로그를 남기고 LoginScene을 열고 끝낸다
  2. `_rewardTable`이 null이면 `InvalidOperationException`(이슈 1과 같다)
  3. `new PlayerPrefsAttendanceRepository(email)`로 `_repository`를 만든다
  4. `LoadClaimedCount()`와 `TryLoadLastClaimDate(out ...)`로 상태를 불러온다. `false`이면 경고 로그를 남기고 `null`과 손상 `true`를 넘긴다
  5. 저장된 상태로 `Attendance`를 만들고 `_timeProvider`를 만든다
- `TryClaim(out Currency reward)` — 엔티티 수령이 성공하면 `_repository.Save(ClaimedCount, LastClaimDate)`로 두 값을 함께 저장한 뒤 `OnAttendanceChanged`를 낸다 (ADR-005의 순서)

실패하는 경우:

- 로그인 정보가 없으면 예외 없이 경고 후 LoginScene을 연다
- 엔티티 수령이 실패하면 저장하지 않고 이벤트도 내지 않는다

### 만드는 것과 대조

| 만드는 것 | 정한 타입 | 파일 |
| --- | --- | --- |
| 4.Domain `IAttendanceRepository`(`LoadClaimedCount`, `TryLoadLastClaimDate`, `Save`) | `IAttendanceRepository` | `Outgame/Attendance/4.Domain/IAttendanceRepository.cs` |
| 4.Domain `Attendance` 생성자 오버로드(받은 칸 수, 마지막 수령일, 손상 여부) | `Attendance(rewards, claimedCount, lastClaimDate, isLastClaimDateCorrupted)` + 손상 시 `CanClaim` false | `Outgame/Attendance/4.Domain/Attendance.cs` |
| 5.Repository `PlayerPrefsAttendanceRepository`(키, `yyyy-MM-dd`, 0~7 보정) | `PlayerPrefsAttendanceRepository(string email)` | `Outgame/Attendance/5.Repository/PlayerPrefsAttendanceRepository.cs` |
| 3.Manager `Awake`에서 저장소 생성·불러오기, 로그인 없으면 LoginScene, 손상 경고, 수령 성공 시 저장 | `AttendanceManager.Awake`, `TryClaim` | `Outgame/Attendance/3.Manager/AttendanceManager.cs` |

## 2. 테스트 시나리오

"기본 보상 표"는 젬 10, 골드 500, 골드 1,000, 젬 40, 골드 2,000, 젬 60, 젬 100 7줄이다(ADR-003). "저장된 상태로 만든 출석"은 기본 보상 표와 새 생성자 오버로드로 만든 `Attendance`다. 날짜는 모두 2026년이다.

### 정상

- [x] [정상] Attendance 생성자 — 받은 칸 수 2, 마지막 수령일 2026-12-08, 손상 아님으로 만들면 ClaimedCount는 2다
- [x] [정상] Attendance 생성자 — 받은 칸 수 2, 마지막 수령일 2026-12-08, 손상 아님으로 만들면 LastClaimDate는 2026-12-08이다
- [x] [정상] Attendance.CanClaim — 받은 칸 수 2, 마지막 수령일 2026-12-08로 만들었을 때 2026-12-09로 물으면 true다
- [x] [정상] Attendance.IsDayClaimed — 받은 칸 수 2, 마지막 수령일 2026-12-08로 만들었을 때 2026-12-09로 1~2일차를 물으면 모두 true다
- [x] [정상] Attendance.IsDayClaimed — 받은 칸 수 2, 마지막 수령일 2026-12-08로 만들었을 때 2026-12-09로 3~7일차를 물으면 모두 false다
- [x] [정상] Attendance.TryClaim — 받은 칸 수 2, 마지막 수령일 2026-12-08로 만들었을 때 2026-12-09로 하면 보상은 골드 1,000(3일차)이다
- [x] [정상] Attendance.TryClaim — 받은 칸 수 2, 마지막 수령일 2026-12-08로 만들었을 때 2026-12-09로 하면 ClaimedCount는 3이다
- [x] [정상] Attendance.CanClaim — 받은 칸 수 2, 날짜 손상으로 만들었을 때 2026-12-09로 물으면 false다
- [x] [정상] Attendance.TryClaim — 받은 칸 수 2, 날짜 손상으로 만들었을 때 2026-12-09로 하면 false를 돌려준다
- [x] [정상] Attendance.TryClaim — 받은 칸 수 2, 날짜 손상으로 만들었을 때 2026-12-09로 실패하면 ClaimedCount는 2 그대로다
- [x] [정상] Attendance.TryClaim — 받은 칸 수 2, 날짜 손상으로 만들었을 때 2026-12-09로 실패하면 보상은 default(Currency)다
- [x] [정상] Attendance.IsDayClaimed — 받은 칸 수 3, 날짜 손상으로 만들었을 때 2026-12-09로 1~3일차를 물으면 모두 true다
- [x] [정상] Attendance.IsDayClaimed — 받은 칸 수 3, 날짜 손상으로 만들었을 때 2026-12-09로 4~7일차를 물으면 모두 false다
- [x] [정상] Attendance.GetHighlightedDay — 받은 칸 수 3, 날짜 손상으로 만들었을 때 2026-12-09로 물으면 4다 (오늘 이미 받은 상태와 같다)

### 경계

- [x] [경계] Attendance 생성자 — 받은 칸 수 0, 마지막 수령일 null, 손상 아님으로 만들면 ClaimedCount는 0이다
- [x] [경계] Attendance.CanClaim — 받은 칸 수 0, 마지막 수령일 null, 손상 아님으로 만들었을 때 2026-12-08로 물으면 true다
- [x] [경계] Attendance 생성자 — 받은 칸 수 7, 마지막 수령일 2026-12-08, 손상 아님으로 만들면 ClaimedCount는 7이다
- [x] [경계] Attendance.CanClaim — 받은 칸 수 2, 마지막 수령일 2026-12-08로 만들었을 때 같은 날 2026-12-08로 물으면 false다
- [x] [경계] Attendance.CanClaim — 받은 칸 수 0, 날짜 손상으로 만들었을 때 2026-12-08로 물으면 false다 (기록 없음과 다르다)
- [x] [경계] Attendance.CanClaim — 받은 칸 수 2, 날짜 손상으로 만들었을 때 2026-01-01, 2026-12-08, 2030-12-31 어느 날짜로 물어도 false다
- [x] [경계] Attendance.CanClaim — 받은 칸 수 2, 마지막 수령일 2026-12-07을 함께 넘기고 날짜 손상으로 만들었을 때 2026-12-09로 물으면 false다 (손상이면 lastClaimDate를 보지 않는다)
- [x] [경계] Attendance.CanClaim — 받은 칸 수 2, 마지막 수령일 2026-12-08 15:00, 손상 아님으로 만들었을 때 2026-12-08 00:00으로 물으면 false다 (이미 동작)
- [x] [경계] Attendance.CanClaim — 받은 칸 수 2, 마지막 수령일 2026-12-08 15:00, 손상 아님으로 만들었을 때 2026-12-09로 물으면 true다 (이미 동작)

### 예외

- [x] [예외] Attendance 생성자 — 받은 칸 수가 -1이면 ArgumentOutOfRangeException을 던진다
- [x] [예외] Attendance 생성자 — 받은 칸 수가 8이면 ArgumentOutOfRangeException을 던진다
- [x] [예외] Attendance 생성자 — 새 오버로드에 보상 표가 null이면 ArgumentNullException을 던진다

## 3. 완료 조건 대조

| 완료 조건 (EditMode) | 시나리오 |
| --- | --- |
| Given 받은 칸 수 2, 마지막 수령일 12월 8일로 `Attendance`를 만들었을 때, When 12월 9일로 `CanClaim`을 물으면, Then `true`이고 칸 표시는 1~2일차가 받은 칸이다. | [정상] CanClaim — 받은 칸 수 2, 12-08로 만들고 12-09면 true / [정상] IsDayClaimed — 1~2일차 true / [정상] IsDayClaimed — 3~7일차 false |
| Given 날짜가 손상된 상태로 `Attendance`를 만들었을 때, When 어떤 날짜로 `CanClaim`을 물어도, Then `false`다. | [정상] CanClaim — 손상이면 12-09로 false / [경계] CanClaim — 손상이면 2026-01-01, 2026-12-08, 2030-12-31 모두 false / [경계] CanClaim — 받은 칸 수 0이어도 손상이면 false / [경계] CanClaim — 손상이면 lastClaimDate를 보지 않는다 |
| Given 날짜가 손상된 상태로 `Attendance`를 만들었을 때, When `TryClaim`을 하면, Then 실패하고 받은 칸 수가 그대로다. | [정상] TryClaim — 손상이면 false / ClaimedCount 2 그대로 |
| Given 받은 칸 수 3, 날짜가 손상된 상태로 `Attendance`를 만들었을 때, When 칸 표시를 계산하면, Then 1~3일차가 받은 칸이다. | [정상] IsDayClaimed — 손상, 받은 칸 수 3이면 1~3일차 true / 4~7일차 false |
| Given 받은 칸 수가 -1이나 8일 때, When `Attendance`를 만들면, Then 예외가 난다(범위 보정은 저장소가 먼저 한다). | [예외] 생성자 — 받은 칸 수 -1이면 ArgumentOutOfRangeException / 8이면 ArgumentOutOfRangeException |

모든 EditMode 완료 조건에 시나리오가 있다.

완료 조건 밖에서 더한 시나리오 (시그니처에서 나옴):

- [정상] 생성자 — 저장된 상태로 만들면 ClaimedCount 2, LastClaimDate 12-08 (ADR-006)
- [정상] TryClaim — 저장된 상태(받은 칸 수 2)에서 12-09로 받으면 골드 1,000, ClaimedCount 3 (ADR-002)
- [정상] TryClaim — 손상 상태의 실패 보상은 default(Currency) (ADR-006)
- [정상] GetHighlightedDay — 손상, 받은 칸 수 3이면 4 (ADR-004)
- [경계] 생성자 — 받은 칸 수 0과 7은 범위 안이라 그 값으로 만들어진다 / 받은 칸 수 0, 기록 없음이면 CanClaim true (ADR-006)
- [경계] CanClaim — 저장된 상태에서 같은 날 12-08이면 false (ADR-001)
- [경계] CanClaim — 마지막 수령일에 시각이 섞여 있어도(12-08 15:00) 같은 날 00:00이면 false, 12-09면 true (완료 조건 검증에서 더함, 2026-12-08)
- [예외] 생성자 — 새 오버로드도 보상 표가 null이면 ArgumentNullException (이슈 1의 검증을 그대로 쓴다)

`PlayerPrefsAttendanceRepository`(키 형식, `yyyy-MM-dd` 저장, 0~7 보정, 손상 판정)와 `AttendanceManager`(로그인 확인, 손상 경고, 수령 후 저장)는 PlayerPrefs와 MonoBehaviour 싱글톤에 기대고, issues.md가 이 동작을 「Play로 확인」 완료 조건으로 두었으므로 시나리오로 만들지 않았다. 아래 Play 확인에 있다.

## 4. Play로 확인

- [x] Given 1일차를 받았을 때, When Play를 멈췄다가 다시 시작해 같은 계정으로 들어오면, Then 1일차 체크, 2일차 강조, 회색 버튼이 그대로다.
- [x] Given 계정 A로 1일차를 받았을 때, When 계정 B로 로그인하면, Then 계정 B는 처음 상태(체크 없음, 1일차 강조, 활성 버튼)다.
- [x] Given 수령한 뒤, When PlayerPrefs를 보면, Then `{이메일}_Attendance_ClaimedCount`와 `{이메일}_Attendance_LastClaimDate`(`yyyy-MM-dd`)가 저장되어 있다.
- [x] Given 저장된 마지막 수령일을 어제 날짜로 바꿨을 때, When Play를 시작해 창을 열면, Then 다음 칸을 받을 수 있다.
- [x] Given 저장된 마지막 수령일을 날짜가 아닌 글자로 바꿨을 때, When Play를 시작하면, Then Console에 경고가 나고, 창의 수령 버튼이 회색이고, 받은 칸 체크는 그대로 보인다.
- [x] Given 저장된 받은 칸 수를 -3이나 20으로 바꿨을 때, When Play를 시작하면, Then 각각 0과 7로 보정되어 오류 없이 창이 그려진다.
- [x] Given 로그인하지 않은 상태로 GameScene에서 Play를 시작했을 때, When 매니저가 깨어나면, Then 경고와 함께 LoginScene이 열린다.

## 자율 루프 STOP

- 날짜: 2026-12-08
- 단계: 완료 조건 검증 (ac-verifier)
- 이유: EditMode 완료 조건 5개 중 1개가 ⚠️(partial)로 판정되어 완료 조건 미충족으로 멈췄다. (✅4 ⚠️1 ❌0)
- 근거:
  - 조건: "Given 받은 칸 수가 -1이나 8일 때, When Attendance를 만들면, Then 예외가 난다(범위 보정은 저장소가 먼저 한다)."
  - 판정: partial. -1과 8에서 각각 ArgumentOutOfRangeException이 나는지는 확인하고, 구현(ValidateClaimedCount)도 범위를 직접 검사한다. 다만 시그니처가 정한 매개변수 이름 claimedCount와 메시지의 현재 값은 단언하지 않는다. 조건 문구는 "예외가 난다"뿐이라 경미한 부족이다.
  - 증거: `AttendanceTest.받은_칸_수가_마이너스_1이면_ArgumentOutOfRangeException을_던진다` (AttendanceTest.cs:1268), `AttendanceTest.받은_칸_수가_8이면_ArgumentOutOfRangeException을_던진다` (AttendanceTest.cs:1278), Attendance.cs:137-144
- 지금 상태: 커밋하지 않음. 시나리오, Red, Green 1번째의 변경이 작업 트리에 남아 있다. Green 1번째에서 새 테스트 24개가 모두 통과했다.
- 사람이 볼 것:
  - 위 조건을 partial로 둘지, Red로 돌아가 단언을 더할지 판단한다.
  - ac-verifier가 제안한 더할 시나리오:
    - [ ] [예외] Attendance 생성자 — 받은 칸 수가 -1이거나 8이면 ArgumentOutOfRangeException이고 ParamName은 claimedCount, 메시지에 현재 값(-1, 8)이 적혀 있다
    - [x] [경계] Attendance.CanClaim — 마지막 수령일에 시각이 섞여 있어도(2026-12-08 15:00, 손상 아님) 2026-12-08 00:00으로 물으면 false이고 2026-12-09로 물으면 true다
  - Play로 확인 조건 7개는 모두 화면 연결 전이다. 저장소(IAttendanceRepository, PlayerPrefsAttendanceRepository), 매니저의 불러오기·저장·손상 경고·로그인 확인이 아직 없다.
- 사람의 결정 (2026-12-08):
  - 더할 시나리오는 2번만 받아 「2. 테스트 시나리오」의 경계에 더했다(두 줄로 나눔). 1번은 더하지 않는다.
  - "받은 칸 수가 -1이나 8이면 예외" 조건의 판정은 ⚠️ partial로 둔다.
  - 다음: 더한 시나리오 2개로 Red(`/tdd-red 3`)부터 다시 한다.
  - Red(2026-12-08): 더한 2개는 처음부터 통과했다. CanClaim이 today를 00:00으로 자르므로 저장된 날짜의 시각과 상관없이 결과가 같다. "저장된 날짜의 시각을 버린다"는 검증하지 않고 회귀 테스트로 둔다(사람의 결정).
