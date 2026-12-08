---
name: test-scenarios
description: 이슈 하나를 구현하기 전에 시그니처(클래스·메서드·프로퍼티 이름, 매개변수·반환 타입, 파일 자리, 실패하는 경우)를 먼저 정하고, 이슈의 완료 조건으로 정상·경계·예외 테스트 시나리오를 뽑아 docs/features/{기능}/issue-{N}.md에 적는다. 코드와 테스트 코드는 쓰지 않는다. "/test-scenarios 1", "이슈 1 시나리오 뽑기", "구현 전에 시그니처 정하기"처럼 이슈 구현을 시작할 때 사용한다.
argument-hint: <이슈 번호>
---

# test-scenarios

이슈 하나를 **구현하기 전에** 시그니처를 정하고 테스트 시나리오를 뽑는 절차다. 다음 단계에서 이 시나리오를 실패하는 테스트로 바꾼다.

입력: 이슈 번호 `$ARGUMENTS` (`docs/features/{기능}/issues.md`의 이슈 번호)

## 원칙

- **구현 코드와 테스트 코드는 쓰지 않는다.** 이 Skill이 만드는 것은 `docs/features/{기능}/issue-{N}.md` 하나다. `.cs`, 씬, 프리팹, 에셋은 건드리지 않는다.
- **멈춤 지점 두 곳**에서는 반드시 멈추고 사람의 답을 기다린다. 승인 전에는 다음 단계로 넘어가지 않는다.
  1. 시그니처 승인 (2단계)
  2. 시나리오 승인 (7단계)
- 사람이 고치라고 하면 고친 결과를 다시 보여 주고 다시 승인을 받는다.
- 이름, 계층, 파일 자리는 `prd.md`의 ADR(파일·이름·계층 표)과 `issues.md`의 "만드는 것"을 따른다. 문서에 없는 이름을 새로 지어야 하면 추천과 이유를 붙여 묻는다.
- 문서끼리, 또는 문서와 지금 코드가 어긋나면 스스로 메우지 않고 멈춰서 어느 쪽을 따를지 묻는다.
- 이슈의 "이 이슈에서 하지 않는 것"과 `prd.md`의 Out of Scope에 있는 것은 시그니처에도 시나리오에도 넣지 않는다.
- 커밋은 사람이 요청할 때만 한다.

## 0단계. 대상 찾기

- `$ARGUMENTS`가 비었거나 숫자가 아니면 멈추고 이슈 번호를 묻는다.
- `docs/features/` 아래에서 `issues.md`가 있는 기능 폴더를 찾는다.
  - 하나뿐이면 그 폴더를 `{기능}`으로 쓴다.
  - 여럿이면 어느 기능인지 묻는다.
- `issues.md`에 `## 이슈 {N}.`이 없으면 멈추고 이슈 목록을 보여 준다.
- `docs/features/{기능}/issue-{N}.md`가 이미 있으면 읽고, 이어서 할지 처음부터 다시 할지 묻는다.

## 1단계. 읽고 시그니처 정하기

### 읽을 것

- `docs/features/{기능}/issues.md`: 공통 완료 조건, 이슈 {N} 전체(설명, 만드는 것, 하지 않는 것, 관련 ADR, 완료 조건 두 종류)
  - 앞 이슈들의 "만드는 것"도 본다. 이번 이슈는 앞 이슈의 결과 위에서 만든다.
- `docs/features/{기능}/prd.md`: 관련 ADR, Out of Scope, 용어 정의
- `docs/features/{기능}/spec.md`: 확정 규칙과 기획 값 (있으면)
- `CLAUDE.md`, `.claude/rules/outgame.md`(인게임이면 `.claude/rules/ingame.md`)
- 지금 코드
  - 이번 기능의 코드가 이미 있으면 그 파일 전부. 앞 이슈에서 만든 시그니처를 바꾸지 않고 더하는 쪽으로 정한다.
  - 본보기 패턴: `Assets/01_Script/Outgame/Upgrade/4.Domain/`의 `Upgrade`, `IReadOnlyUpgrade`, `UpgradeSpec`, `UpgradeSpecTableSO`, `IUpgradeRepository`와 `UpgradeManager`, `PurchaseUpgradeUseCase`
  - 이번 이슈가 쓰는 기존 매니저와 타입(예: `CurrencyManager`, `CurrencyType`)
  - 기존 테스트 `Assets/01_Script/Test/Editor/`의 모양(예: `Upgrade/UpgradeTest.cs`)

### 정할 것

이슈의 "만드는 것"에 나온 타입마다 다음을 정한다. 테스트가 부를 것(주로 `4.Domain`, 유스케이스, 매니저의 공개 멤버)을 빠짐없이 정하고, UI는 매니저 이벤트 구독과 공개 메서드 이름 정도만 정한다.

- **파일 자리**: 계층 폴더까지 포함한 경로 (예: `Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs`)
- **종류**: class / readonly struct / interface / enum / ScriptableObject / MonoBehaviour(싱글톤)
- **생성자**: 매개변수와 검증 내용
- **메서드**: 이름, 매개변수 이름과 타입, 반환 타입
- **프로퍼티**: 이름, 타입, get만인지
- **이벤트**: 이름과 `Action<...>` 타입 (매니저)
- **실패하는 경우**: 어떤 입력·상태일 때 무엇을 돌려주는지(`false`, 실패 결과 값) 또는 어떤 예외(`ArgumentNullException`, `ArgumentException`, `ArgumentOutOfRangeException`, `InvalidOperationException` 등)를 던지는지, 예외 메시지에 무엇이 들어가는지

### 패턴 맞추기

기존 Upgrade 패턴을 그대로 따른다. 다르게 해야 하면 이유를 적고 묻는다.

- 엔티티와 읽기 전용 인터페이스를 짝으로 둔다(`Upgrade` ↔ `IReadOnlyUpgrade`). 바깥에는 인터페이스로 보여 준다.
- 기획 값은 한 줄 데이터(`UpgradeSpec`)와 ScriptableObject 표(`UpgradeSpecTableSO`)로 나누고, 값 검증은 엔티티 생성자가 한다.
- 상태를 바꾸는 실패 가능한 변경은 `Try` 메서드로 bool을 돌려준다. 잘못된 기획 값이나 잘못된 인자는 예외를 던진다.
- 유스케이스는 `CanExecute`와 `Execute`를 갖고, 실패하면 아무것도 바꾸지 않는다.
- 저장소 인터페이스는 도메인 말로 쓰고 저장 방법을 드러내지 않는다. 매개변수 이름은 매니저가 쓰는 이름에 맞춘다(CLAUDE.md 코드 규칙).
- 이름은 CLAUDE.md 용어 표와 .NET 컨벤션을 따른다.

## 2단계. 시그니처 보여 주기 → 멈춤 1

- 타입별로 아래 형식으로 보여 준다. 구현 본문은 쓰지 않는다(`{ ... }`도 쓰지 않고 선언만 쓴다).
- 이슈의 "만드는 것"과 1:1로 맞는지 표로 대조해 보여 준다(`| 만드는 것 | 정한 타입 | 파일 |`).
- 정하면서 판단이 갈린 곳은 "결정이 필요한 것"으로 따로 모아 추천과 이유를 붙인다.
- 마지막에 "이 시그니처로 진행할까요?"라고 묻고 멈춘다.

```markdown
### `Attendance` — `Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs`

종류: class, `IReadOnlyAttendance` 구현

- `Attendance(AttendanceRewardTableSO rewardTable)`
- `int ClaimedCount { get; }`
- `AttendanceReward GetReward(int day)`

실패하는 경우:
- `rewardTable`이 null이면 `ArgumentNullException`
- 표의 줄 수가 7이 아니면 `ArgumentException`
- 수량이 0 이하, NaN, 무한대인 줄이 있으면 `ArgumentException`, 메시지에 몇 일차인지 적는다
- `day`가 1~7 밖이면 `ArgumentOutOfRangeException`
```

## 3단계. 시그니처 적기

승인되면 `docs/features/{기능}/issue-{N}.md`를 만들고 위쪽에 적는다. 문서 구성은 아래와 같다.

```markdown
# 이슈 {N}. <issues.md의 이슈 제목>

- 기준 문서: [issues.md](issues.md#<이슈 앵커>), [prd.md](prd.md)
- 승인: 시그니처 YYYY-MM-DD, 시나리오 (승인 전)

## 1. 시그니처

<2단계에서 승인받은 내용 그대로. 타입별 소제목, 파일 자리, 멤버, 실패하는 경우>

## 2. 테스트 시나리오

<4~5단계에서 채운다>

## 3. 완료 조건 대조

<6단계에서 채운다>

## 4. Play로 확인

<6단계에서 채운다>
```

- 날짜는 절대 날짜로 적는다.

## 4단계. 시나리오 뽑기

승인된 시그니처로 테스트 시나리오를 뽑는다. 테스트 코드는 쓰지 않는다.

- 시그니처의 공개 멤버와 "실패하는 경우" 항목마다 시나리오가 하나 이상 있어야 한다.
- 세 갈래로 나눈다.
  - **정상**: 기대한 입력과 상태에서 기대한 결과
  - **경계**: 범위의 끝 값과 바로 바깥(예: 1일차·7일차, 0과 1, 마지막 칸 다음, 잔액이 비용과 딱 같을 때)
  - **예외**: null, 범위 밖, 잘못된 기획 값, 허용되지 않는 상태에서의 호출. 예외를 던지는지 `false`/실패 결과를 돌려주는지, 그때 상태가 그대로인지까지 적는다.
- 형식은 한 줄에 하나다.

```markdown
- [ ] [정상] Attendance.GetReward — 기본 보상 표에서 1일차를 조회하면 젬 10이다
- [ ] [경계] Attendance.GetReward — day가 7이면 젬 100이다
- [ ] [예외] Attendance 생성자 — 보상 표가 null이면 ArgumentNullException을 던진다
```

- "대상"은 `타입.멤버` 또는 `타입 생성자`로 쓴다.
- "조건"과 "기대 동작"은 한 시나리오에 하나씩만 둔다. 둘 이상이면 나눈다.
- 기대 값은 `spec.md`·`issues.md`의 기획 값을 그대로 쓴다. 지어내지 않는다.
- EditMode로 확인할 수 없는 것(화면, 씬 배치, 프리팹, 입력)은 시나리오로 만들지 않는다.
- 이번 이슈 범위 밖의 동작은 시나리오로 만들지 않는다.

## 5단계. 시나리오 적기

`issue-{N}.md`의 `## 2. 테스트 시나리오` 아래에 정상 / 경계 / 예외 소제목으로 나눠 적는다. 각 소제목 아래는 대상 타입 순서로 묶는다.

## 6단계. 완료 조건과 대조

`issues.md`의 이슈 {N} 완료 조건과 시나리오를 맞춰 본다.

- **완료 조건 (EditMode)**: 조건마다 그것을 확인하는 시나리오를 찾는다.
  - 시나리오가 없는 완료 조건이 있으면 시나리오를 더하고, 5단계 목록에도 넣는다.
  - 완료 조건 하나가 여러 경우를 묶고 있으면(예: "0, 음수, NaN, 무한대") 경우마다 시나리오를 둔다.
  - 결과를 `## 3. 완료 조건 대조`에 표로 적는다.

    ```markdown
    | 완료 조건 (EditMode) | 시나리오 |
    | --- | --- |
    | Given 보상 표가 null일 때 … Then 예외가 난다 | [예외] Attendance 생성자 — 보상 표가 null이면 … |
    ```

  - 완료 조건에 없는데 시그니처에서 나온 시나리오는 표 아래에 "완료 조건 밖에서 더한 시나리오"로 따로 적는다.
- **완료 조건 (Play로 확인)**: 시나리오로 만들지 않는다. `## 4. Play로 확인` 아래에 `- [ ]` 체크리스트로 원문 그대로 옮겨 적는다.
- EditMode 완료 조건이 "없음"이면 그 사실과 이유를 `## 3`에 적는다.

## 7단계. 시나리오 보여 주기 → 멈춤 2

- 정상 / 경계 / 예외별 개수와 시나리오 전체를 보여 준다.
- 완료 조건 대조 결과를 보여 준다: 모든 EditMode 완료 조건에 시나리오가 있는지, 이번에 더한 시나리오, Play로 옮긴 조건 수.
- "이 시나리오로 진행할까요?"라고 묻고 멈춘다. **승인 전에는 테스트 코드 작성 같은 다음 단계로 넘어가지 않는다.**
- 승인되면 `issue-{N}.md` 맨 위의 승인 줄에 시나리오 승인 날짜를 적고, 다음 단계가 "시나리오를 실패하는 테스트로 바꾸기"라고 알린다.

## 보고할 것

- 만들거나 고친 파일 경로
- 멈춤 지점이면 무엇을 승인받아야 하는지
- 문서끼리 또는 문서와 코드가 어긋나 멈췄다면 어긋난 곳과 선택지
