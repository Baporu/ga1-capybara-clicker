---
name: tdd-auto-loop
description: 이슈 하나(또는 2-5 같은 범위)를 CLAUDE.md 「TDD 이슈 사이클」 순서(시나리오 → Red → Green → 화면 연결 → 완료 조건 검증 → Refactor → 커밋)로 사람에게 묻지 않고 끝까지 돌린다. 단계마다 서브에이전트를 따로 띄우고 결과는 JSON으로만 받는다. 화면 연결(Play 조건 구현)까지 자동으로 하고, Play에서 눈으로 확인하는 일만 이슈마다 play-checklist.md에 누적해 루프가 끊기지 않게 한다. 모호하거나 조건을 못 채우면 STOP하고 issue-{N}.md에 적는다. "/tdd-auto-loop 2", "/tdd-auto-loop 2-5"처럼 사람이 직접 부를 때만 쓴다.
argument-hint: <이슈 번호 | 시작-끝>
disable-model-invocation: true
---

# tdd-auto-loop

이슈를 받아 CLAUDE.md의 「TDD 이슈 사이클」을 **사람의 동의 없이 끝까지** 돌리는 절차다. 사이클의 4단계는 「화면 연결」(Play 조건을 만족하도록 UI·씬 연결을 구현)까지만 자동으로 하고, **Play를 실행해 눈으로 확인하는 일은 하지 않는다.** 그 확인 항목은 이슈마다 `docs/features/{기능}/play-checklist.md`에 쌓아 커밋하고, 끝 보고에서 한 번에 보여 준다. 사람이 볼 항목 때문에 루프가 멈추는 일은 없다.

입력: `$ARGUMENTS`

- `2`: 이슈 2 하나
- `2-5`: 이슈 2, 3, 4, 5를 한 이슈씩 차례로. 한 이슈가 STOP이면 거기서 멈추고 다음 이슈로 가지 않는다.
- 비었거나 위 꼴이 아니거나 시작이 끝보다 크면 아무 단계도 시작하지 않고 `입력 오류: <받은 값>`을 쓰고 끝낸다. 묻지 않는다.

## 원칙

- **사람에게 묻지 않는다.** 이 세션도, 서브에이전트도 묻지 않는다. AskUserQuestion을 쓰지 않는다. 모호하면 STOP한다.
- **이 세션(오케스트레이터)은 코드 본문을 보지 않는다.** `.cs`, 씬, 프리팹, 에셋을 Read·Grep·cat으로 열지 않는다. 이 세션이 보는 것은 `docs/features/**`의 문서, `git status`·`git hash-object` 같은 파일 이름과 해시, 서브에이전트가 돌려준 JSON뿐이다. 코드는 서브에이전트만 본다.
- **단계마다 서브에이전트 하나.** Agent 도구(Task 도구)로 띄우고, 결과가 다음 단계를 정하므로 `run_in_background: false`로 기다린다. 서브에이전트는 끝날 때 결과 JSON 한 블록만 돌려준다.
- **Green과 완료 조건 검증은 반드시 다른 서브에이전트다.** 검증은 `ac-verifier` 에이전트로 하고, Green을 한 서브에이전트에게 SendMessage로 검증을 시키지 않는다.
- **JSON 모양은 아래 「단계별 JSON」에 정한 대로만 받는다.** 키를 더하거나 빼거나 이름을 바꾸지 않는다.
- 하위 Skill(`test-scenarios`, `tdd-red`, `tdd-green`, `tdd-refactor`)의 절차와 원칙은 그대로 따른다. 이 Skill은 그 Skill들의 「사람 승인」 자리만 바꾼다.
- **사람이 할 일(Play 확인, 구현하지 못한 Play 조건)은 루프를 멈추는 이유가 아니다.** 이슈마다 `play-checklist.md`에 적어 그 이슈의 커밋에 함께 넣고 다음 이슈로 간다. 끝 보고에서 모든 이슈의 항목을 한 번에 모아 보여 준다. 화면 연결 단계의 모호함은 STOP이 아니라 그 조건만 `manual`로 남긴다(「4. 화면 연결」).
- 이 세션은 `play-checklist.md`(docs 문서)만 직접 쓸 수 있다. 코드·씬·프리팹은 여전히 서브에이전트만 건드린다.
- **커밋은 이 Skill이 허락한다(7단계). 커밋까지만 한다.** `git push`는 어떤 단계, 어떤 서브에이전트도 쓰지 않는다. 푸시 전의 커밋은 사람이 amend 등으로 고칠 수 있으므로 커밋은 로컬에만 둔다. 이 허락은 이 Skill의 7단계 커밋에만 해당하고, 사람이 따로 허락하지 않은 `git commit --amend`나 브랜치 변경에는 쓰지 않는다.
- `git checkout`, `git restore`, `git reset`, `git stash`, `git push`, `--no-verify`를 쓰지 않는다.

## 진행 표시

단계가 끝날 때마다 한 줄만 쓴다. 이슈가 바뀔 때는 `이슈 N` 한 줄을 먼저 쓴다.

```
이슈 2
[0단계] OK
[시나리오] OK
[Red] OK
[Green] RETRY(1/3)
[Green] OK
[화면 연결] OK
[검증] OK
[Refactor] OK
[커밋] OK a1b2c3d
```

- 상태는 `OK`, `SKIP(이유)`, `RETRY(n/3)`, `STOP(이유)` 넷 중 하나다. 이유는 열 글자 안팎으로 줄인다. 예: `[Green] STOP(3번 실패)`, `[Red] STOP(컴파일 오류)`, `[Red] SKIP(EditMode 조건 없음)`.
- 단계 사이에 다른 설명을 쓰지 않는다. 서브에이전트의 JSON도 화면에 옮기지 않는다.

## 흐름

이슈 하나마다:

```
0단계 사전 점검 → 시나리오 → Red → Green(최대 3번) → 화면 연결 → 검증 → Refactor → 체크리스트 쓰기 → 커밋
```

- 시나리오 결과의 `editmode_conditions`가 0이면(EditMode로 확인할 완료 조건이 없는 이슈) Red, Green, Refactor를 건너뛴다(`SKIP(EditMode 조건 없음)`). 화면 연결과 검증은 그대로 한다.
- `play_conditions`가 비어 있으면 화면 연결을 건너뛴다(`SKIP(Play 조건 없음)`).
- 두 가지가 모두 없는 이슈는 시나리오 문서만 만들어 `docs` 타입으로 커밋한다. 코드나 씬이 바뀐 이슈의 커밋 type은 `feat`다.
- 「체크리스트 쓰기」는 이 세션이 직접 하는 단계다(「Play 체크리스트」 절). 그 이슈의 커밋에 함께 들어간다.
- 어느 단계든 STOP이면 「STOP 처리」를 하고 그 이슈와 남은 범위를 모두 끝낸다. 화면 연결과 Play 확인이 사람 몫으로 남는 것은 STOP이 아니다.

## 0단계. 사전 점검 (이 세션이 직접)

서브에이전트 없이 문서와 git만 본다.

1. 기능 폴더: `docs/features/` 아래 `issues.md`가 있는 폴더를 찾는다. 하나면 그것이 `{기능}`이다. 없거나 여럿이면 STOP(`기능 폴더 모호`).
2. 이슈: `issues.md`에 `## 이슈 {N}.` 제목이 있고, 그 이슈 안에 `### 완료 조건 (EditMode)`와 `### 완료 조건 (Play로 확인)`이 둘 다 있다. EditMode 쪽이 "없음"이어도 제목은 있어야 한다. 없으면 STOP.
3. 깨끗한 작업 트리: `git status --porcelain -uall`의 출력이 비어 있다. 한 줄이라도 있으면 STOP(`커밋 안 한 변경`)하고 그 파일 목록을 STOP 이유에 적는다.4. 새 이슈: `docs/features/{기능}/issue-{N}.md`가 없다. 있으면 이미 사람이 손댄 이슈이므로 이어 할지 판단하지 않고 STOP(`issue 문서 있음`).
5. Unity 연결: `unity --json command script recompile_status`가 응답한다. `PIPELINE_UNREACHABLE`이면 3초 간격으로 20번까지 다시 해 보고, 그래도 안 되면 STOP(`Unity 연결 없음`).

0단계 STOP은 issue 문서를 새로 만들지 않는다(만들면 4번 점검 때문에 다음 실행이 막힌다). 끝 보고에만 적는다.

이 세션이 이슈 제목(`## 이슈 {N}. <제목>`)을 기억해 둔다. 커밋 메시지에 쓴다.

## 서브에이전트 요청 만들기

모든 요청은 아래 세 부분을 이 순서로 붙인다.

1. **단계 요청**: 아래 단계별 「요청」 글. `{N}`, `{기능}`, `{issue_doc}` 같은 자리를 채운다.
2. **JSON 모양**: 그 단계의 「단계별 JSON」 예시를 그대로 붙이고 "이 모양 그대로, 값만 바꿔서"라고 적는다.
3. **자율 모드 블록**: 아래 글을 고치지 않고 그대로 붙인다.

```markdown
## 자율 모드

- 하위 Skill의 사람 승인 멈춤은 스스로 통과한다. 승인했다는 기록이 필요한 자리(예: issue 문서의 승인 줄)에는 오늘 날짜와 "(자율 루프)"를 적는다.
- 묻지 마라. 하위 Skill이 "묻는다", "멈추고 알린다"라고 한 자리, 문서끼리 또는 문서와 코드가 어긋나는 자리, 문서에 없는 이름·값·방법을 정해야 하는 자리는 모두 모호한 것이다. 모호하면 그 자리에서 멈추고 status를 "STOP"으로, stop_reason에 무엇이 왜 모호한지 한두 문장으로 적는다. 추측해서 메우지 않는다.
- 커밋하지 않는다(이 요청이 커밋 단계일 때만 예외). git push, checkout, restore, reset, stash, --no-verify를 쓰지 않는다. 커밋 단계에서도 push는 하지 않는다.
- 출력은 정해진 JSON 한 블록(```json 코드 블록 하나)만 쓴다. 그 앞뒤에 다른 글을 쓰지 않는다. 키를 더하거나 빼거나 이름을 바꾸지 않는다. 값이 없으면 빈 배열 [] 또는 null을 쓴다.
```

`subagent_type`은 검증만 `ac-verifier`이고 나머지는 `general-purpose`다. `model`은 정하지 않는다.

## JSON 받기와 다시 하기

받은 결과에서 ```json 블록을 꺼내 다음을 확인한다. 하나라도 어긋나면 「모양이 틀림」이다.

- JSON 블록이 정확히 하나이고 파싱된다.
- 키 집합이 그 단계의 예시와 같고, `step`과 `issue`가 맞다.
- `status`가 그 단계에 허락된 값이다.
- 숫자 자리에 숫자, 배열 자리에 배열이 있다.

다시 하기:

- **Green**: 「Green」 절의 규칙대로 최대 3번.
- **그 밖의 단계**: 모양이 틀리면 같은 서브에이전트에게 SendMessage로 "작업은 다시 하지 말고, 정해진 JSON 한 블록만 다시 보내라"고 1번 요청한다(SendMessage가 불러와져 있지 않으면 ToolSearch `select:SendMessage`로 불러온다). 그래도 틀리면 STOP(`JSON 모양 오류`). 내용이 STOP인 것은 다시 하지 않는다.

## 1. 시나리오

### 요청

> Skill 도구로 `test-scenarios`를 인자 `{N}`으로 실행하라. 기능 폴더는 `docs/features/{기능}`이다.
> - 시그니처 승인(멈춤 1)과 시나리오 승인(멈춤 2)은 스스로 통과하고, issue 문서의 승인 줄에 두 날짜와 "(자율 루프)"를 적는다.
> - 2단계의 "결정이 필요한 것"이 하나라도 생기면(문서가 정하지 않은 이름·계층·동작) 추천을 고르지 말고 STOP한다.
> - 시나리오마다 지금 있는 코드로 이미 통과할 것인지 판단한다. 이미 통과할 시나리오는 줄 끝에 ` (이미 동작)`을 붙이고 `already_working`에 그 줄을 그대로 넣는다. 판단이 서지 않으면 붙이지 않는다.
> - 끝나면 issue 문서와 issues.md를 다시 읽고 JSON의 숫자를 센다.

### JSON

```json
{
  "step": "scenarios",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "issue_doc": "docs/features/attendance/issue-2.md",
  "scenario_count": { "정상": 4, "경계": 3, "예외": 3 },
  "already_working": [
    "- [ ] [정상] Attendance.GetReward — 기본 보상 표에서 1일차를 조회하면 젬 10이다 (이미 동작)"
  ],
  "editmode_conditions": 6,
  "editmode_conditions_without_scenario": 0,
  "play_conditions": [
    "Given 오늘 받을 보상이 있을 때, When 수령 버튼을 누르면, Then 젬이 보상만큼 늘어난다."
  ],
  "files": ["docs/features/attendance/issue-2.md"]
}
```

`status`: `OK` | `STOP`

### STOP 조건

- `status`가 `STOP`이다(모호함, 결정이 필요한 것, 문서 어긋남).
- `editmode_conditions`가 1 이상인데 시나리오 합계가 5개보다 적다.
- `editmode_conditions_without_scenario`가 0이 아니다.
- `issue_doc` 파일이 없다(이 세션이 확인).

`editmode_conditions`가 0이면 시나리오 수는 세지 않는다.

이 세션은 `play_conditions`를 이슈의 「Play로 확인」 목록으로 기억한다.

## 2. Red

### 요청

> Skill 도구로 `tdd-red`를 인자 `{N}`으로 실행하라. 시나리오 문서는 `{issue_doc}`이다.
> - 4단계의 결과 나누기는 **마지막 실행 기준**으로 센다. Skill이 허락하는 고침(테스트 모양의 오타, using, 테스트 데이터)을 한 뒤 다시 돌린 마지막 결과다.
> - 실패한 새 테스트의 이유를 셋으로 나눈다.
>   - `not_implemented`: stub의 `NotImplementedException` 때문에 실패(구현이 없어서)
>   - `behavior_missing`: 이미 있는 코드가 불렸지만 아직 그 일을 하지 않아 단언이 실패(예: Expected 3 but was 0)
>   - `other`: 컴파일 오류, 테스트 준비 코드에서 난 예외, 잘못 쓴 단언(기대 값 오타, 시나리오와 다른 단언)
> - 처음부터 통과한 새 테스트는 고치지 않는다. 시나리오 줄에 ` (이미 동작)`이 붙어 있으면 `marked_already_working`으로 세고 그 시나리오를 `- [x]`로 바꾼다. 붙어 있지 않으면 `unmarked`로 세고 이름을 `unmarked_passing`에 넣는다(사람에게 묻지 않는다).
> - 시그니처를 바꿔야 컴파일되면 STOP한다.

### JSON

```json
{
  "step": "red",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "new_tests": 10,
  "failed": { "not_implemented": 7, "behavior_missing": 2, "other": 0 },
  "other_failures": [
    { "test": "보상_표가_null이면_ArgumentNullException을_던진다", "kind": "compile_error | setup_exception | bad_assert", "message": "..." }
  ],
  "passed_from_start": { "marked_already_working": 1, "unmarked": 0 },
  "unmarked_passing": [],
  "existing_tests": { "passed": 32, "failed": 0 },
  "test_files": ["Assets/01_Script/Test/Editor/Attendance/AttendanceClaimTest.cs"],
  "files": [
    "Assets/01_Script/Test/Editor/Attendance/AttendanceClaimTest.cs",
    "Assets/01_Script/Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs",
    "docs/features/attendance/issue-2.md"
  ],
  "lint": "pass"
}
```

`status`: `OK` | `STOP`. `lint`: `pass` | `fail`. `other`가 0이면 `other_failures`는 `[]`다.

### STOP 조건

- `status`가 `STOP`이다.
- `failed.other`가 1 이상이다(컴파일 오류, 준비 코드 예외, 잘못된 Assert).
- `passed_from_start.unmarked`가 1 이상이다(「이미 동작」 표시 없이 처음부터 통과).
- `existing_tests.failed`가 1 이상이다.
- `new_tests`가 시나리오 합계와 다르다.
- `failed`의 합 + `passed_from_start`의 합이 `new_tests`와 다르다.
- `lint`가 `fail`이다.

통과하면 이 세션은 `test_files`마다 `git hash-object <파일>`을 기억한다(테스트를 고치지 않았는지 뒤 단계에서 본다).

## 3. Green (최대 3번)

### 요청

> Skill 도구로 `tdd-green`을 인자 `{N}`으로 실행하라. 이번이 {attempt}번째 Green이다.
> - (2번째부터) 앞 Green이 남긴 변경은 그대로 두고 이어서 한다. 앞 결과: `{앞 Green JSON의 stop_reason과 failing_after}`
> - Skill이 테스트 하나에 5번 시도하고 멈추면, 사람에게 알리지 말고 status를 `FAIL`로 돌려준다.
> - 테스트를 고쳐야 통과한다고 보이면 고치지 말고 그 테스트와 이유를 `test_change_needed`에 넣고 STOP한다.
> - 시그니처를 바꿔야 통과한다고 보이면 바꾸지 말고 `signature_change_needed`에 넣고 STOP한다.
> - 이번 이슈 밖의 테스트가 처음부터 실패하면 STOP한다.

### JSON

```json
{
  "step": "green",
  "issue": 2,
  "attempt": 1,
  "status": "OK",
  "stop_reason": null,
  "failing_before": 9,
  "failing_after": 0,
  "still_failing": [],
  "existing_tests": { "passed": 32, "failed": 0 },
  "test_change_needed": [],
  "signature_change_needed": [],
  "remaining_stubs": [],
  "files": [
    "Assets/01_Script/Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs",
    "docs/features/attendance/issue-2.md"
  ],
  "lint": "pass"
}
```

`status`: `OK` | `FAIL` | `STOP`. `still_failing`은 `{ "test": "...", "message": "..." }`의 배열이다.

### 판정과 다시 하기

- **OK**: `status`가 `OK`이고, `failing_after`가 0이고, `existing_tests.failed`가 0이고, `lint`가 `pass`이고, 「테스트 해시」가 같다.
- **다시 하기**: `status`가 `FAIL`이거나, `OK`인데 숫자가 위 조건에 맞지 않거나, JSON 모양이 틀렸다. 새 `general-purpose` 서브에이전트로 Green을 다시 한다. 진행 표시는 `[Green] RETRY(n/3)`.
- **바로 STOP(다시 하지 않음)**:
  - `status`가 `STOP`이다.
  - `test_change_needed`가 비어 있지 않다(`테스트 고쳐야 통과`).
  - `signature_change_needed`가 비어 있지 않다.
  - 「테스트 해시」가 달라졌다(`테스트 파일 바뀜`).
- 3번째도 OK가 아니면 STOP(`3번 실패`).

테스트 해시: Red가 끝났을 때 기억한 `test_files`의 `git hash-object` 값과 지금 값을 비교한다. 하나라도 다르면 테스트 파일이 바뀐 것이다.

## 4. 화면 연결

시나리오 결과의 `play_conditions`가 비어 있으면 `SKIP(Play 조건 없음)`으로 건너뛴다. 아니면 새 `general-purpose` 서브에이전트 하나로 한다. 대응하는 Skill이 없으므로 요청에 절차를 모두 적는다.

이 단계는 「Play로 확인」 조건이 **코드와 씬에서 성립하도록 구현**하는 데까지만 한다. Play를 실행해 확인하는 일은 사람 몫이다.

### 요청

> 이슈 {N}의 「Play로 확인」 조건을 만족하도록 화면과 씬 연결을 구현하라. 기능 폴더는 `docs/features/{기능}`, 시나리오 문서는 `{issue_doc}`이다. 조건 목록은 아래와 같다.
> `{play_conditions 원문, 번호를 붙여서}`
>
> 먼저 `CLAUDE.md`의 UI·입력·코드 규칙과 `.claude/rules/outgame.md`(인게임이면 `ingame.md`), `issues.md`, `{issue_doc}`를 읽고 따른다.
> - 조건을 만족하는 데 필요한 것만 만든다. 조건에 없는 기능은 더하지 않는다(CLAUDE.md 「범위」).
> - 제공 UI 프리팹과 자식 이름을 그대로 쓴다. 코드로 UI를 새로 만들지 않는다. 매니저는 UI를 모르고 이벤트만 낸다. UI가 구독해서 스스로 갱신한다.
> - 씬·프리팹 연결은 Unity Editor(unity CLI 또는 MCP)로 하고 저장한다. GameScene Hierarchy의 네 묶음 중 맞는 곳에 둔다. `04_Animation`의 클립과 Animator Controller는 건드리지 않는다.
> - 이번 이슈 Red에서 만든 테스트 파일은 고치지 않는다. 시그니처(이슈 문서에 적힌 이름·타입)도 바꾸지 않는다.
> - 조건마다 `result`를 정한다.
>   - `wired`: 코드와 씬 연결이 끝나 Play에서 볼 수 있는 상태다.
>   - `manual`: 구현하지 못했다. 이유가 모호함(문서가 정하지 않은 UI 배치·이름·동작), 필요한 제공 프리팹이나 자식이 없음, 문서와 코드가 어긋남 중 하나일 때다. **이 단계에서는 모호하다고 멈추지 않는다.** 그 조건만 구현하지 않고 `reason`에 한두 문장으로 적는다. 그 조건을 위해 반쯤 만든 코드·씬 변경은 직접 편집으로 지워 남기지 않는다(git checkout, restore 금지).
> - 끝나기 전에 Unity를 재컴파일해 컴파일 오류가 0인지 보고, EditMode 테스트를 모두 돌린 결과를 `tests`에 적는다. 오류와 실패를 스스로 풀 수 없으면 status를 `STOP`으로 한다. 이 경우만 STOP이다.
> - `how_to_check`에는 사람이 Play에서 따라 할 순서와 볼 결과를 한 줄로 적는다(예: 출석 버튼 → 수령 버튼을 누른다 → HUD 젬이 10 늘어난다). `manual`인 조건도 구현 뒤에 어떻게 확인할지 적는다.
> - 위 「모호하면 STOP」 규칙은 조건 구현에 한해 `manual` 처리로 대신한다. 나머지(컴파일 오류, 테스트 실패, 테스트 파일 변경 필요)는 STOP이다.

### JSON

```json
{
  "step": "wiring",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "conditions": [
    { "condition": "Given 오늘 받을 보상이 있을 때, When 수령 버튼을 누르면, Then 젬이 보상만큼 늘어난다.", "result": "wired", "reason": null, "how_to_check": "출석 버튼 → 수령 버튼을 누른다 → HUD 젬이 10 늘어난다" },
    { "condition": "Given … When … Then …", "result": "manual", "reason": "UI_AttendancePopup에 수령 완료 표시 자식이 없어 배치를 정할 수 없다", "how_to_check": "수령 뒤 해당 칸이 완료 표시로 바뀐다" }
  ],
  "compile_errors": 0,
  "tests": { "passed": 42, "failed": 0 },
  "files": [
    "Assets/01_Script/UI/UI_AttendancePopup.cs",
    "Assets/00_Scene/GameScene.unity"
  ],
  "lint": "pass"
}
```

`status`: `OK` | `STOP`. `result`: `wired` | `manual`. `reason`은 `wired`면 `null`이다.

### STOP 조건

- `status`가 `STOP`이다.
- `compile_errors`가 1 이상이거나 `tests.failed`가 1 이상이다.
- `lint`가 `fail`이다.
- 「테스트 해시」가 달라졌다(`테스트 파일 바뀜`).
- `conditions`의 개수가 `play_conditions`의 개수와 다르다.

`manual`이 몇 개든 STOP이 아니다. 이 세션은 `conditions`를 이슈의 「Play 체크리스트」 재료로 기억한다.

## 5. 완료 조건 검증 (ac-verifier)

Green을 한 서브에이전트, 화면 연결을 한 서브에이전트와 반드시 다른, 새 `ac-verifier` 서브에이전트로 한다.

### 요청

> 이슈 {N}의 완료 조건을 검증하라. 기능 폴더는 `docs/features/{기능}`이다. 에이전트 정의의 「읽을 것」과 「검증 방법」을 그대로 따르되, 「출력」의 마크다운 대신 아래 JSON 한 블록만 돌려준다.
> - 「Play로 확인」 조건은 화면 연결 단계가 구현했다. 그 단계 결과 `{wiring JSON의 conditions}`를 참고해, `wired`인 조건은 코드와 씬 연결이 조건 문장대로 되어 있는지 읽어서 판정하고, `manual`인 조건은 그 사실과 이유만 적고 `unmet`으로 판정한다. Play를 실행하지 않았으므로 실제 동작은 사람이 확인한다고 `note`에 적는다. 화면 연결을 건너뛴 이슈면 연결이 없다는 사실만 적고 판정한다.
> - `verdict`는 `met`(✅), `partial`(⚠️), `unmet`(❌) 중 하나다.
> - `add_scenarios`는 에이전트 정의의 「더할 테스트 시나리오」를 issue 문서 형식 그대로 한 줄씩 넣는다.

### JSON

```json
{
  "step": "verify",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "editmode": { "met": 6, "partial": 0, "unmet": 0 },
  "editmode_problems": [
    { "condition": "Given 오늘 이미 받았을 때 … Then false를 돌려준다", "verdict": "partial", "reason": "...", "evidence": "AttendanceClaimTest.오늘_이미_받았으면_false를_돌려준다, ClaimAttendanceUseCase.cs:31" }
  ],
  "play": [
    { "condition": "Given 오늘 받을 보상이 있을 때, When 수령 버튼을 누르면, Then 젬이 보상만큼 늘어난다.", "verdict": "unmet", "note": "UI 연결 전", "how_to_check": "출석 버튼 → 수령 버튼을 누른다 → HUD 젬이 10 늘어난다" }
  ],
  "out_of_scope": [],
  "add_scenarios": []
}
```

`status`: `OK` | `STOP`. 이 세션은 `status`를 믿지 않고 숫자로 판정한다.

### STOP 조건

- `status`가 `STOP`이다.
- `editmode.partial` 또는 `editmode.unmet`이 1 이상이다(`완료 조건 미충족`). STOP 처리에 `editmode_problems`와 `add_scenarios`를 그대로 적는다. 다음에 사람이 Red로 돌아가 시나리오를 더하게 하려는 것이다.
- `out_of_scope`가 비어 있지 않다(`범위 밖 구현`).

`play`의 판정은 STOP 조건이 아니다. `play`의 `verdict`·`note`·`how_to_check`는 「Play 체크리스트」에 쓴다.

## 6. Refactor

### 요청

> Skill 도구로 `tdd-refactor`를 인자 `{N}`으로 실행하라.
> - 5단계의 승인은 스스로 한다. 표에서 추천이 「고침」인 항목만 승인하고, 「선택」 항목은 건너뛴다(`skipped`에 이유 "선택 항목"으로 넣는다). 고칠 것이 없으면 0개 적용으로 끝낸다.
> - 7단계에서 되돌리고 건너뛴 항목은 `reverted`에 넣는다.
> - 끝나기 전에 EditMode 테스트를 모두 한 번 더 돌린 결과를 `tests`에 적는다.

### JSON

```json
{
  "step": "refactor",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "planned": 3,
  "applied": 2,
  "skipped": [{ "item": "이름: claimed → claimedCount", "reason": "선택 항목" }],
  "reverted": [],
  "proposals_only": ["UI_AttendancePopup._slots 직렬화 필드 이름 변경"],
  "tests": { "passed": 42, "failed": 0 },
  "files": ["Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs"],
  "lint": "pass"
}
```

`status`: `OK` | `STOP`. `reverted`는 `{ "item": "...", "reason": "..." }`의 배열이다.

### STOP 조건

- `status`가 `STOP`이다(출발점에서 테스트 실패 등).
- `tests.failed`가 1 이상이다(`리팩터 뒤 테스트 깨짐`).
- `lint`가 `fail`이다.
- 「테스트 해시」가 달라졌다(`테스트 파일 바뀜`).

## Play 체크리스트 (이 세션이 직접, 커밋 직전)

사람이 Play에서 볼 항목을 이슈마다 `docs/features/{기능}/play-checklist.md`에 쌓는다. 루프가 끝날 때까지 사람을 기다리지 않고, 파일에 쌓은 것을 끝 보고에서 한 번에 보여 준다.

1. 파일이 없으면 첫 줄을 `# {기능 한국어 이름} Play 확인 체크리스트`로 만든다. 있으면 맨 끝에 이어 쓴다. 이 이슈의 절이 이미 있으면(다시 실행한 경우) 그 절을 새 내용으로 바꾼다.
2. 아래 절을 더한다. 항목은 시나리오 단계의 `play_conditions` 순서와 원문을 그대로 쓰고, 화면 연결의 `result`·`reason`·`how_to_check`와 검증의 `verdict`·`note`를 붙인다.

   ```markdown
   ## 이슈 2. 오늘 보상 받기

   - [ ] Given 오늘 받을 보상이 있을 때, When 수령 버튼을 누르면, Then 젬이 보상만큼 늘어난다.
     - 연결: wired
     - 코드 검증(ac-verifier): ✅ (Play 미실행)
     - 볼 것: 출석 버튼 → 수령 버튼을 누른다 → HUD 젬이 10 늘어난다
   - [ ] Given … When … Then …
     - 연결: manual — UI_AttendancePopup에 수령 완료 표시 자식이 없어 배치를 정할 수 없다
     - 코드 검증(ac-verifier): ❌
     - 할 일: 사람이 구현하고 Play로 확인
     - 볼 것: 수령 뒤 해당 칸이 완료 표시로 바뀐다
   ```

3. `play_conditions`가 비어 있으면 절 대신 `- Play로 볼 항목 없음`을 한 줄 쓴다.
4. 이 파일은 그 이슈의 커밋 파일 목록에 넣는다. 이 세션이 `Write`·`Edit`로 쓰는 문서는 이 파일 하나뿐이다.
5. 이슈가 STOP이면 이 절은 쓰지 않는다. STOP한 이슈의 Play 조건은 끝 보고에만 「검증 전」으로 올린다.

## 7. 커밋

### 이 세션이 먼저 할 일: 커밋할 파일 정하기

1. 앞 단계 JSON의 `files`를 모두 모은다(시나리오, Red, Green 마지막 시도, 화면 연결, Refactor). 여기에 `docs/features/{기능}/play-checklist.md`를 더한다.
2. `git status --porcelain -uall`을 본다.
3. 커밋할 파일 = 1의 파일 중 2에 나온 것 + 그 파일의 `.meta` + 1의 파일이 들어 있는 **새 폴더**의 `.meta`(2에 untracked로 나온 것만).
4. 2에 나왔는데 3에 없는 파일은 커밋하지 않고 「남은 변경」으로 기억한다(Unity가 스스로 바꾼 에셋 등).

### 요청

> 아래 파일만 `git add`하고 커밋하라. 다른 파일은 add하지 않는다. `git add -A`, `git add .`를 쓰지 않는다. 커밋까지만 하고 `git push`는 하지 않는다.
> - 파일: `{커밋할 파일 목록}`
> - 메시지 첫 줄: `{type}: {기능 한국어 이름} 이슈 {N} {이슈 제목}` (예: `feat: 출석 이슈 2 오늘 보상 받기`). type은 `{feat 또는 docs}`다(코드나 씬이 바뀌었으면 feat, 문서만이면 docs).
> - 빈 줄 하나 뒤에 구현 또는 변경 사항 요약을 두세 줄로 적는다. 요약은 `{issue_doc}`의 시그니처와 Green·Refactor 결과(`{요약 재료}`)로 쓴다. 세션에 커밋 서명 규칙이 있으면 그대로 붙인다.
> - pre-commit 훅(린트)이나 commit-msg 훅이 막으면 고치지 말고 훅의 출력을 stop_reason에 넣고 STOP한다.

`{기능 한국어 이름}`은 `issues.md` 첫 제목에서 「이슈 분해」 앞부분의 첫 낱말이다(예: `# 출석 체크 이슈 분해` → `출석`). 모호하면 기능 폴더 이름을 쓴다.

### JSON

```json
{
  "step": "commit",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "commit": "a1b2c3d",
  "message_title": "feat: 출석 이슈 2 오늘 보상 받기",
  "added": [
    "Assets/01_Script/Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs",
    "Assets/01_Script/Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs.meta",
    "docs/features/attendance/issue-2.md"
  ]
}
```

`status`: `OK` | `STOP`

### STOP 조건

- `status`가 `STOP`이다(훅이 막음).
- `added`가 이 세션이 넘긴 목록과 다르다.
- `git log -1 --format=%h`가 `commit`과 다르다(이 세션이 확인).

커밋 뒤 「남은 변경」이 있으면 범위의 다음 이슈는 0단계 3번에서 STOP한다. 이것은 의도한 동작이다. 남은 변경은 끝 보고에 적는다.

## STOP 처리

1. 진행 표시에 `[단계] STOP(이유)`를 쓴다.
2. 0단계가 아니면 `{issue_doc}`(없으면 `docs/features/{기능}/issue-{N}.md`를 `# 이슈 {N}. {이슈 제목}` 한 줄로 만든다) 맨 끝에 아래 절을 더한다. 이미 그 절이 있으면 그 아래에 항목을 이어 적는다.

   ```markdown
   ## 자율 루프 STOP

   - 날짜: 2026-12-08
   - 단계: Green (3번째 시도)
   - 이유: ClaimAttendanceUseCase 테스트 2개가 세 번 모두 실패했다.
   - 근거:
     - `오늘_이미_받았으면_false를_돌려준다`: Expected False but was True
   - 지금 상태: 커밋하지 않음. Red와 Green 1~3번째의 변경이 작업 트리에 남아 있다.
   - 사람이 볼 것: <JSON의 add_scenarios, test_change_needed, signature_change_needed 같은 다음 손댈 곳>
   ```

   - 「근거」에는 그 단계 JSON에서 STOP을 만든 값만 옮긴다. 코드를 열어 보지 않는다.
3. 그 이슈의 남은 단계와 범위의 다음 이슈를 모두 하지 않는다. 사람에게 묻지 않는다.
4. 「끝 보고」를 쓴다.

Stop 훅(`.claude/hooks/domain-tests.sh`)이 끝날 때 Red·Green 중간 상태의 테스트 실패를 알릴 수 있다. STOP으로 끝난 경우 그 알림은 기대한 것이므로 고치지 말고, 끝 보고에 「Stop 훅이 알린 실패는 STOP 지점의 상태다」라고 한 줄만 더한다.

## 끝 보고

모든 이슈가 끝나거나 STOP하면, 이슈마다 아래를 쓴다.

```markdown
## 이슈 2. 오늘 보상 받기 — 완료 (a1b2c3d)

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 0단계 | OK | |
| 시나리오 | OK | 정상 4 / 경계 3 / 예외 3, 이미 동작 1 |
| Red | OK | 새 테스트 10: 구현 없음 7, 동작 없음 2, 그 밖 0, 이미 동작 1 |
| Green | OK (2번째) | 실패 9 → 0, 기존 32 통과 |
| 화면 연결 | OK | Play 조건 2개 중 wired 1, manual 1 |
| 검증 | OK | EditMode ✅6 ⚠️0 ❌0 |
| Refactor | OK | 3개 중 2개 적용, 테스트 42 통과 |
| 커밋 | OK | feat: 출석 이슈 2 오늘 보상 받기 |

```

이슈별 절을 모두 쓴 뒤, 맨 끝에 **모든 이슈의 Play 확인 항목을 한 번에 모은 절**을 쓴다.

```markdown
## Play로 확인 (사람이 볼 것, 전체)

파일: docs/features/attendance/play-checklist.md

### 이슈 2. 오늘 보상 받기
- [ ] Given 오늘 받을 보상이 있을 때, When 수령 버튼을 누르면, Then 젬이 보상만큼 늘어난다.
  - 연결: wired / 코드 검증: ✅
  - 볼 것: 출석 버튼 → 수령 버튼을 누른다 → HUD 젬이 10 늘어난다

### 이슈 3. … (STOP이라 검증 전)
- [ ] Given … 
```

- 결과 칸은 `OK`, `SKIP`, `STOP`, `-`(하지 않음) 중 하나다. STOP한 이슈는 제목을 `— STOP (단계)`로 쓰고 STOP 절을 적은 파일 경로를 붙인다.
- 「Play로 확인」 전체 절은 `play-checklist.md`에 커밋된 이슈 절을 그대로 옮기고, STOP한 이슈와 시작하지 못한 이슈의 Play 조건은 「검증 전」으로 덧붙인다(STOP한 이슈의 조건은 issues.md의 「Play로 확인」 원문을 쓴다).
- 「남은 변경」이 있으면 마지막에 파일 목록을 적는다.
- 사람이 할 다음 일을 한 줄로 끝낸다: Play에서 위 체크리스트 확인(`manual` 항목은 먼저 구현), 또는 STOP 절을 보고 고칠 곳.
