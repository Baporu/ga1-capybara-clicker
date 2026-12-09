# 룰렛 구조 결정

- 기준: spec-fixed.md
- 기존 구조와 달라지는 것: ADR-003(시간 공급자를 Core로 이동), ADR-006(`UI_Currency`에 표시 보류 추가). 나머지는 기존 5계층 구조를 그대로 따른다.
- 새 코드는 `Assets/01_Script/Outgame/Roulette/`(2·3·4·5계층)과 `Assets/01_Script/UI/Roulette/`(1.Presentation)에 둔다.

## 한눈에 보는 구조

| 계층 | 클래스(파일 자리) | 맡는 일 | 관련 스펙 규칙 |
| --- | --- | --- | --- |
| 1.Presentation | `UI_RoulettePopup` (`UI/Roulette`) | 칸 표시, 회전 연출, 버튼 활성, 안내 글자(획득·소진·남은 횟수) | R7 R8 R9 R10 R11 R12 R13 E11 |
| 1.Presentation | `UI_RouletteButton` (`UI/Roulette`) | HUD 버튼 클릭 시 창 열기, `RedDot` 표시 | R16 |
| 1.Presentation | `UI_Currency` (`UI/Currency`, 기존) | 표시 보류/해제 추가 | R17 E6 |
| 2.UseCase | `SpinRouletteUseCase` | 돌리기 순서: 결과 확정·저장 → 재화 지급 | R6 E5 E1 |
| 3.Manager | `RouletteManager` | 상태 보유, 돌리기·조회, 저장, `OnRouletteChanged` 이벤트, 포커스 복귀 시 다시 알림 | R5 R6 R14 R15 E4 E10 |
| 4.Domain | `Roulette` (엔티티), `IReadOnlyRoulette` | 하루 3번 규칙, 날짜 판단, 가중치 뽑기, 손상 처리 | R1 R2 R4 R5 R14 E1 E2 E3 E7 E8 E9 |
| 4.Domain | `RouletteSlot`, `RouletteTableSO`, `RouletteSpinSettings` | 칸 보상·가중치와 회전 시간 기획 값(Inspector) | R2 R3 R4 R7 R9 §5 |
| 4.Domain | `RouletteSpinPlan`(값 객체), `RouletteSpinResult`(값 객체) | 회전 각도 계산, 돌리기 결과(칸 번호+보상) | R7 R8 R9 E12 |
| 4.Domain | `IRouletteRepository` | 사용 횟수·날짜 저장 약속 | R15 |
| 4.Domain → Core | `ITimeProvider` | 현재 시각(날짜)을 바깥에서 받는 약속 | R5 R14 E4 |
| 5.Repository | `PlayerPrefsRouletteRepository` | 이메일별 저장·불러오기 | R15 E9 E10 |
| 5.Repository → Core | `SystemTimeProvider` | 현재 시각 구현체 | R5 |
| 테스트 | `Test/Editor/Roulette/RouletteTest`, `RouletteSpinPlanTest` | 위 규칙을 가짜 시간·고정된 값으로 검증 | ADR-010 |

## ADR-001. 기존 5계층 구조와 폴더 배치를 따른다

- 상태: 추천대로 정함
- 맥락: R1–R17 전체. 규칙·상태·저장·화면이 모두 있는 아웃게임 기능이다.
- 결정: 출석·업그레이드와 같은 계층(UseCase/Manager/Domain/Repository/UI)으로 나눈다. 규칙은 `Roulette` 엔티티, 상태 보유와 저장은 `RouletteManager`, 행동 순서는 `SpinRouletteUseCase`, 화면은 `UI_RoulettePopup`과 `UI_RouletteButton`이 맡는다. 칸마다 클래스를 두지 않고(`UI_RouletteSlot` 없음) 팝업이 `Amount0–5`·`GemIcon0–5`를 배열로 연결해 직접 그린다.
- 왜 이 구조인가: 돌리기는 매니저 둘(룰렛, 재화)을 엮는 행동이라 유스케이스가 필요하고, 규칙을 Domain에 두면 화면 없이 테스트된다. 칸 표시는 값 두 개를 쓰는 것뿐이고 칸별 상태가 없어 칸 클래스는 필요 없다.
- 트레이드오프:
  - 얻는 것: 기존 코드와 같은 읽는 법, 규칙의 EditMode 테스트, 서버 전환 시 저장소·시간 구현체만 교체.
  - 잃는 것: 파일 수가 늘고, 팝업이 6칸 표시를 직접 들고 있어 팝업 클래스가 다소 길어진다.
- 검토한 다른 안: 매니저 하나에 규칙과 지급을 모두 넣는 안 / 매니저가 `CurrencyManager`를 직접 호출하게 되어 규칙 계층이 흐려지고 테스트가 어려워 고르지 않음.
- 영향: 새 폴더와 클래스 전부.

## ADR-002. 하루 3번 규칙과 날짜 판단은 `Roulette` 엔티티가 한다

- 상태: 정함 (2026-12-09)
- 맥락: R4, R5, R14, E1, E2, E3, E7, E8, E9. 오늘 날짜와 저장된 사용 횟수·날짜로 돌릴 수 있는지 정해야 한다.
- 결정: `Roulette`는 칸 목록(6개), 사용 횟수, 센 날짜(`UsedDate`)를 가진다. 날짜는 매 호출마다 `today`로 받는다.
  - 오늘 사용 횟수(유효 횟수) = `today > UsedDate` 또는 날짜 없음이면 0, 아니면 저장된 `UsedCount`. 오늘이 저장된 날짜보다 앞서도 되돌리지 않고 저장된 횟수를 그대로 쓴다(E3).
  - `GetRemainingCount(today)`, `CanSpin(today)`, `TrySpin(today, roll, out RouletteSpinResult)`를 가진다. 돌리면 `UsedCount = 유효 횟수 + 1`이고, 오늘이 더 뒤일 때만 `UsedDate = today`로 바꾼다(E3에서는 날짜를 앞당기지 않는다).
  - 가중치 뽑기는 `roll`(0 이상 1 미만)을 받아 가중치 합에 곱해 누적 구간에서 칸을 고른다. 가중치 0인 칸은 구간 길이가 0이라 뽑히지 않는다(R4, E7).
  - 생성자는 칸 수 6, 수량 1 이상, 가중치 0 이상, 가중치 합 0 초과를 검증해 어긋나면 예외를 던진다(E7, E8).
  - 사용 횟수가 0–3 밖이거나 날짜를 읽지 못해 손상으로 전달되면, 생성자가 받은 `today`로 `UsedDate`를 두고 `UsedCount = 3`으로 만든다. 다음 날 자연히 0으로 돌아온다(E9).
- 왜 이 구조인가: 규칙이 Domain 한 곳에 모여 가짜 시간과 고정한 `roll`로 경계(자정 전후, 시계 과거, 가중치 경계)를 화면 없이 검증할 수 있다. 무작위는 `roll`을 바깥에서 받아 결정적으로 테스트된다.
- 트레이드오프:
  - 얻는 것: 규칙 테스트 용이, 시간·무작위 의존 제거.
  - 잃는 것: 엔티티 메서드마다 `today`를 넘기는 호출이 늘어난다. 손상 시 `today`를 날짜로 기록해 "그날은 소진"이라는 상태로 바꾸는 방식은 로드 시점 날짜에 의존한다.
- 검토한 다른 안: 손상이면 영구 차단(출석 방식) / 날짜가 읽히지 않으면 풀릴 방법이 없어 스펙 E9("다음 날 정상으로 돌아온다")와 맞지 않아 고르지 않음. 매니저가 날짜 규칙을 판단하는 안 / 규칙이 Domain 밖으로 나가 테스트가 어려워 고르지 않음.
- 영향: `Roulette.cs`, `IReadOnlyRoulette.cs`, `RouletteSlot.cs`, `RouletteTableSO.cs`, `RouletteSpinResult.cs`. 테스트 `RouletteTest`.

## ADR-003. `ITimeProvider`/`SystemTimeProvider`를 Core로 옮겨 공용으로 쓴다 (기존 구조와 달라짐)

- 상태: 정함 (2026-12-09, 사용자 선택)
- 맥락: R5, R14, E4. 룰렛도 오늘 날짜를 바깥에서 받아야 한다. 지금 두 파일은 `Outgame/Attendance`에 있다.
- 결정: `ITimeProvider`를 `Core/Time/`으로, `SystemTimeProvider`를 `Core/Time/`으로 옮긴다. 코드 내용은 바꾸지 않는다. 이동은 Unity Editor에서 하고 `.meta`를 함께 옮긴다. `ITimeProvider`의 `Today` 주석에서 "로컬 달력 날짜"라는 표현은 이동 때 고치지 않고, 구현 계층 설명은 `SystemTimeProvider`에만 남긴다. 서버 시각으로 바꿀 때는 구현체만 교체한다.
- 왜 이 구조인가: 두 기능이 같은 시각 출처를 공유해야 서버 전환 때 한 곳만 바꾸면 되고, 룰렛이 출석 폴더에 의존하는 일을 피한다. 이동만 하므로 출석 동작과 테스트는 바뀌지 않는다.
- 트레이드오프:
  - 얻는 것: 도메인 간 참조 제거, 단일 교체 지점.
  - 잃는 것: 출석 쪽 파일 위치가 바뀌어 Unity Editor에서 이동하고 컴파일·출석 테스트를 다시 확인해야 한다. 이동 중 `.meta`가 어긋나면 참조가 깨질 수 있다.
- 검토한 다른 안: Attendance 폴더 것을 그대로 참조 / 룰렛이 출석 폴더에 의존해 출석을 고치다 룰렛이 깨질 수 있어 고르지 않음. 룰렛 전용 구현체 / 같은 역할이 둘이 되어 서버 전환 때 두 곳을 고쳐야 해 고르지 않음.
- 영향: `ITimeProvider.cs`, `SystemTimeProvider.cs` 이동(+`.meta`), `AttendanceManager`는 코드 변경 없음. 출석 EditMode 테스트 재확인.

## ADR-004. 돌리기 순서: 결과 확정·저장 후 재화 지급, 무작위 값은 매니저가 넣는다

- 상태: 정함 (2026-12-09)
- 맥락: R6, R17, E1, E5, E6. 돌리는 순간 횟수 차감·결과 확정·지급이 모두 끝나야 하고, 중간에 꺼져도 중복 지급이 없어야 한다.
- 결정:
  - `SpinRouletteUseCase.CanExecute()`는 매니저의 `CanSpin()`을 묻는다. `Execute(out RouletteSpinResult result)`는 ① `RouletteManager.TrySpin(out result)`(엔티티 갱신 → 저장 → 이벤트) ② 성공하면 `CurrencyManager.Add(result.Reward)` 순으로 한다. 실패하면 아무것도 바꾸지 않는다.
  - `RouletteManager.TrySpin`이 `UnityEngine.Random.value`를 `roll`로 엔티티에 넘긴다. 무작위 호출 위치는 매니저 한 곳뿐이다.
  - 상태를 저장한 뒤 재화를 더한다. 두 저장 사이에 꺼지면 플레이어가 손해 보는 쪽(횟수만 소모)이 중복 지급보다 안전하다.
- 왜 이 구조인가: 출석과 같은 "매니저 변경 → 유스케이스가 재화 지급" 형태라 계층 규칙(매니저끼리 직접 부르지 않음)을 그대로 지킨다.
- 트레이드오프:
  - 얻는 것: 중복 지급 방지, 재시도로 결과를 바꿀 수 없음(E5), 기존 패턴과 같음.
  - 잃는 것: 저장 사이에 꺼지면 횟수만 소모되고 보상이 사라질 수 있다(스펙이 받아들인 쪽). 매니저의 `Random` 호출은 테스트하지 않는다(엔티티는 `roll`로 테스트).
- 검토한 다른 안: 멈춘 뒤 차감·지급 / R6·E5 위반이라 고르지 않음. 재화 지급까지 매니저가 한 번에 / 매니저 간 직접 참조가 되어 고르지 않음.
- 영향: `SpinRouletteUseCase.cs`, `RouletteManager.cs`.

## ADR-005. 회전 각도는 `RouletteSpinPlan` 값 객체가 계산하고 팝업이 DOTween으로 재생한다

- 상태: 정함 (2026-12-09)
- 맥락: R7, R8, R9, E12. 등속 1.5초 + 감속 2.5초, 당첨 칸 중앙에 정확히 정지, 최소 5바퀴, 연속 당첨도 5바퀴 이상.
- 결정:
  - 각도는 "시계 방향으로 돈 양(도)"으로 센다. 칸 번호는 프리팹 배치대로 반시계 방향으로 늘어난다. 칸 `i`의 중앙은 휠 각도 0에서 핀 기준 시계 방향 `-30° - 60°×i`이고, 휠이 `θ`만큼 시계 방향으로 돌면 칸 `i`가 핀에 오는 `θ`는 `(30 + 60×i) mod 360`(정지 각도)이다.
  - `RouletteSpinPlan.Create(startAngle, slotIndex, spinSettings)`는 `startAngle`(0 이상 360 미만)에서 시작해 정지 각도에 맞는 총 회전량 `Total`을 구한다. `Total`은 `RouletteSpinSettings.MinTotalAngle`(1800°) 이상인 값 중 `(startAngle + Total) mod 360 == 정지 각도`를 만족하는 가장 작은 값이다.
  - 속도가 끊기지 않게 구간을 나눈다. 등속 시간 `c`(1.5초), 감속 시간 `d`(2.5초)에서 감속은 속도가 0까지 일정하게 줄어드는(OutQuad) 구간이므로 감속 각도 = `v × d/2`, 등속 각도 = `v × c`이고 `v = Total ÷ (c + d/2)`이다. 즉 `ConstantAngle = Total × c/(c + d/2)`, `DecelAngle = Total − ConstantAngle`.
  - `UI_RoulettePopup`은 `Wheel`의 z 회전을 DOTween으로 재생한다: 등속 구간(Linear, `c`초) → 감속 구간(OutQuad, `d`초). 정지 후 각도를 0–360으로 줄여 다음 `startAngle`로 쓴다. 창을 닫았다 다시 열면 0°로 돌아간다(스펙 3절).
  - 시간·최소 회전은 `RouletteSpinSettings`(SO 안의 직렬화 클래스)에서 읽고, `c`, `d`는 0 초과, `MinTotalAngle`은 360 이상이 아니면 `Create`가 예외를 던진다.
- 왜 이 구조인가: 각도 계산은 순수 수식이라 EditMode에서 "정확히 중앙에 정지", "최소 5바퀴", "속도 연속"을 값으로 검증할 수 있다. 연출 라이브러리는 재생만 맡는다. 프로젝트에 이미 DOTween(`Assets/Plugins/Demigiant`)이 있다.
- 트레이드오프:
  - 얻는 것: 각도 오차 없는 정지, 속도가 끊기지 않는 감속, 계산을 화면 없이 테스트.
  - 잃는 것: 총 회전량이 시작 각도와 칸에 따라 1800° 이상 2160° 미만으로 조금씩 달라지고 `v`(회전 속도)도 따라 달라진다. 기획이 "속도"를 직접 고정하려면 구조를 다시 정해야 한다.
- 검토한 다른 안: 감속 구간에서 속도를 고정하고 각도만 맞추는 안 / 등속→감속 경계에서 속도가 튀어 어색해 고르지 않음. 칸 안 무작위 각도 / R8과 충돌.
- 영향: `RouletteSpinPlan.cs`, `RouletteSpinSettings.cs`, `UI_RoulettePopup.cs`. 테스트 `RouletteSpinPlanTest`.

## ADR-006. `UI_Currency`에 표시 보류/해제를 추가한다 (기존 구조와 달라짐)

- 상태: 정함 (2026-12-09, 사용자 선택)
- 맥락: R17, E6. 보상은 돌리는 순간 지급되어 `CurrencyManager`가 바로 `OnCurrencyChanged`를 내므로 HUD 숫자가 결과를 미리 알려 준다.
- 결정: `UI_Currency`에 `HoldDisplay()`와 `ReleaseDisplay()`를 둔다. 보류 중에는 `OnCurrencyChanged`를 받아도 글자를 바꾸지 않는다. 해제하면 `CurrencyManager`에서 모든 종류의 현재 잔액을 다시 읽어 그린다. `UI_RoulettePopup`이 인스펙터로 연결한 `UI_Currency`를 대상으로 `Execute` 호출 직전에 `HoldDisplay()`를 부르고, 회전이 끝날 때 `ReleaseDisplay()`를 부른다. 돌리기가 실패하면 바로 해제한다. 창이 비활성화되거나 파괴될 때도 `ReleaseDisplay()`를 부른다(해제 누락 방지). `CurrencyManager`와 잔액, 저장은 바꾸지 않는다.
- 왜 이 구조인가: 데이터는 항상 실제 값이고 화면만 늦춰, 회전 중 앱이 꺼져도 잔액이 맞아 E5, E6을 지킨다. 매니저에 연출용 상태를 넣지 않는다.
- 트레이드오프:
  - 얻는 것: 데이터와 연출 분리, 매니저·저장소 무변경, 해제만 지키면 되는 단순한 규칙.
  - 잃는 것: 기존 `UI_Currency`를 고친다. 같은 이벤트를 듣는 다른 화면(업그레이드 구매 가능 표시 등)은 회전 중에도 바뀐다. 해제를 빼먹으면 HUD가 멈춘 채로 남으므로 비활성·파괴 시 해제를 반드시 부른다.
- 검토한 다른 안: `CurrencyManager`에 알림 보류 기능 / 모든 구독 화면이 함께 늦춰지지만 규칙을 담당하는 매니저에 연출 상태가 생겨 고르지 않음. 지급을 멈춘 뒤로 미루기 / R6·E5와 충돌.
- 영향: `UI_Currency.cs` 수정, `UI_RoulettePopup`에서 참조. 단위 테스트 대상 아님(화면 표시).

## ADR-007. 저장은 PlayerPrefs, 이메일별 키 두 개

- 상태: 추천대로 정함
- 맥락: R15, E9, E10. 사용 횟수와 센 날짜 두 값을 계정별로 저장한다.
- 결정: `IRouletteRepository`는 `LoadUsedCount()`, `TryLoadUsedDate(out DateTime? usedDate)`(기록 없음은 true+null, 읽지 못하면 false+null), `Save(int usedCount, DateTime usedDate)`를 가진다. `PlayerPrefsRouletteRepository`는 `{이메일}_Roulette_UsedCount`(정수)와 `{이메일}_Roulette_UsedDate`(`yyyy-MM-dd` 문자열) 키를 쓰고 로그인 이메일을 생성자로 받는다. 저장소는 범위를 보정하지 않고 읽은 값을 그대로 돌려준다(손상 판단은 ADR-002의 엔티티). 키를 만드는 곳은 각 키마다 한 곳이다.
- 왜 이 구조인가: 저장 방법은 이 클래스만 알고, 서버가 생기면 구현체만 바꾼다. 범위 판단은 규칙이므로 Domain에 둔다.
- 트레이드오프:
  - 얻는 것: 저장소 교체 용이, 규칙이 한 곳.
  - 잃는 것: PlayerPrefs는 사용자가 값을 고칠 수 있다(어뷰징 방어는 하지 않음, 스펙 7절).
- 검토한 다른 안: 저장소가 0–3으로 보정하는 안 / 손상(E9)을 "소진"으로 처리하려면 보정이 아니라 판단이 필요해 고르지 않음.
- 영향: `IRouletteRepository.cs`, `PlayerPrefsRouletteRepository.cs`. 저장소는 PlayerPrefs를 쓰므로 EditMode 테스트 대상 아님.

## ADR-008. 날짜 재확인은 창을 열 때·돌릴 때, 복귀 시 알림, RedDot은 이벤트로 갱신

- 상태: 정함 (2026-12-09)
- 맥락: R12, R13, R14, R16, E4, E6. `Update`로 시계를 감시하지 않고, 날짜가 바뀐 뒤에도 화면·`RedDot`이 맞아야 한다.
- 결정:
  - `RouletteManager`의 조회 메서드(`CanSpin`, `GetRemainingCount`)와 `TrySpin`은 호출 때마다 `ITimeProvider.Today`를 읽어 엔티티에 넘긴다.
  - 앱이 포커스를 되찾으면 매니저가 `OnRouletteChanged`를 한 번 낸다(출석과 같은 방식). 그러면 `UI_RouletteButton`과 열린 팝업이 오늘 날짜로 다시 그린다.
  - `UI_RoulettePopup`은 켜질 때(`OnEnable`) 현재 상태로 다시 그린다. 칸 표시, `Wheel` 각도 0°, `MessageText`(횟수 0이면 소진 안내), `RemainingText`, `SpinButton` 활성을 한 번에 다시 설정한다. 돌리기 후에는 이벤트로 `RemainingText`만 즉시 갱신하고 `SpinButton`·`CloseButton`·`MessageText`는 회전이 끝날 때 바꾼다.
  - `UI_RouletteButton`은 `Start`에서 한 번 그리고 `OnRouletteChanged`를 구독해 `RedDot`을 `남은 횟수 ≥ 1`로 켜고 끈다. 파괴될 때 구독을 해제한다.
  - 회전 중 자정이 지나도 이미 시작한 돌리기에는 영향이 없다. 이미 끝난 저장·지급이기 때문이다.
- 왜 이 구조인가: 출석과 같은 이벤트 기반 갱신이라 `.claude/rules/outgame.md`(Update에서 값 읽기 금지, Start에서 한 번 그리기)를 지킨다.
- 트레이드오프:
  - 얻는 것: 폴링 없음, 복귀 시 자정 반영.
  - 잃는 것: 앱이 계속 켜져 포커스 변화가 없으면 자정이 지나도 `RedDot`은 다음 상호작용 때까지 그대로다(창을 열면 바로잡힘).
- 검토한 다른 안: 자정까지 타이머를 걸어 갱신 / 스펙 E4("Update로 감시하지 않는다")보다 복잡해 고르지 않음.
- 영향: `RouletteManager.cs`, `UI_RoulettePopup.cs`, `UI_RouletteButton.cs`.

## ADR-009. 회전 중 입력 막기와 안내 글자는 팝업이 맡는다

- 상태: 정함 (2026-12-09)
- 맥락: R10, R11, R12, R13, E11. 회전 중 두 버튼을 못 누르고, 안내 글자가 상태별로 정해져 있다.
- 결정: 회전 중에는 `SpinButton.interactable`과 `CloseButton.interactable`을 끄고(입력 자체가 없어 E11 충족) 회전이 끝나면 `CloseButton`은 켜고 `SpinButton`은 남은 횟수가 있을 때만 켠다. 획득 안내는 `{재화 이름} {수량}을(를) 획득했어요!`이며 수량은 `Currency.ToFormattedString()`, 재화 이름은 팝업이 `CurrencyType`에서 `골드`/`젬`으로 바꾼다. 소진 안내는 스펙 R13의 문구를 쓴다. 칸 아이콘은 보상 종류에 맞춰 `UI_ic_gem`/`UI_ic_gold`를 인스펙터에 연결해 교체한다. 팝업이 파괴될 때 DOTween을 `Kill`한다.
- 왜 이 구조인가: 이 규칙들은 화면 상태일 뿐 도메인 규칙이 아니므로 규칙을 판단하지 않는 Presentation에 둔다. 재화 이름 표기는 화면 문구라서 Domain에 넣지 않는다.
- 트레이드오프:
  - 얻는 것: Domain 단순, 문구 변경이 UI만 고침.
  - 잃는 것: 안내 문구가 코드와 프리팹 양쪽에 걸쳐 있어 단위 테스트가 어렵고 Play로만 확인한다.
- 검토한 다른 안: 문구를 보상표 SO에 넣는 안 / 스펙에 없는 기획 값이라 고르지 않음.
- 영향: `UI_RoulettePopup.cs`. 프리팹 연결은 에디터 작업.

## ADR-010. 테스트 대상과 방법

- 상태: 정함 (2026-12-09)
- 맥락: 스펙 R4, R5, R7–R9, R14, E1–E3, E7–E9, E12 같은 규칙은 EditMode로 검증한다.
- 결정: `Assets/01_Script/Test/Editor/Roulette/`에 두 파일을 둔다. 가짜 `ITimeProvider`와 고정한 `roll`로 검증하며 PlayerPrefs와 DOTween은 건드리지 않는다.
  - `RouletteTest`: 첫 접속에 3번 돌릴 수 있다, 3번 뒤에는 실패한다(E1), 다음 날 사용 횟수 0(E2), 시계 과거는 횟수 유지(E3), `roll` 경계에서 칸 선택, 가중치 0인 칸은 안 뽑힌다, 칸 수·수량·가중치 합 검증 오류(E7, E8), 손상 시 소진(E9).
  - `RouletteSpinPlanTest`: 정지 각도가 칸 중앙(`(30 + 60×i) mod 360`)과 일치, 총 회전량이 1800° 이상, 같은 칸 연속 당첨에도 1800° 이상(E12), 등속·감속 각도의 합이 총량과 같고 속도가 이어짐, 잘못된 설정은 예외.
- 왜 이 구조인가: 화면·저장 없이 확인되는 규칙은 EditMode에 모으고, 연출·문구·재시작은 Play로 확인한다.
- 트레이드오프:
  - 얻는 것: 빠른 회귀 확인.
  - 잃는 것: 매니저와 저장소, 팝업, DOTween 재생은 테스트되지 않고 Play 확인에 의존한다.
- 검토한 다른 안: PlayerPrefs 저장소까지 EditMode 테스트 / 기존 저장소 테스트 관례와 달라 고르지 않음.
- 영향: `Test/Editor/Roulette/*`.
