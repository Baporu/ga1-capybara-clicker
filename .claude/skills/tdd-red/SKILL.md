---
name: tdd-red
description: 승인된 테스트 시나리오(docs/features/{기능}/issue-{N}.md)를 실패하는 NUnit EditMode 테스트로 바꾼다. 시그니처대로 NotImplementedException만 던지는 stub을 만들어 컴파일되게 하고, 새 테스트가 "구현이 없어서" 실패하는지 확인한다. "/tdd-red 1", "시나리오를 테스트로", "실패하는 테스트 만들기"처럼 test-scenarios 다음 단계에서 사용한다.
argument-hint: <이슈 번호>
---

# tdd-red

`test-scenarios`로 승인받은 시나리오를 **실패하는 테스트**로 바꾸는 절차다. 구현은 다음 단계에서 한다.

입력: 이슈 번호 `$ARGUMENTS`

## 원칙

- **테스트 파일과 stub만 만든다.** stub에 구현을 넣지 않는다. 씬, 프리팹, 에셋은 만들지 않는다.
- 시그니처와 시나리오는 승인된 그대로 쓴다. 이름, 매개변수, 반환 타입, 예외 종류를 바꾸지 않는다. 바꿔야 할 것 같으면 멈추고 묻는다.
- 시나리오 하나가 테스트 하나다. 시나리오를 합치거나 빼거나 새로 더하지 않는다.
- 이 단계에서는 새 테스트가 실패하는 것이 정상이다. `CLAUDE.md`의 "Domain을 고친 뒤 EditMode 테스트가 모두 통과해야 끝난 것"은 다음(구현) 단계에서 지킨다. 단, **기존 테스트는 지금도 모두 통과해야 한다.**
- Stop 훅(`.claude/hooks/domain-tests.sh`)은 커밋하지 않은 Domain 변경이 있으면 EditMode 테스트를 돌리고 실패를 알린다. Red 단계에서 새 테스트 실패가 보고되는 것은 기대한 결과다. 그 보고를 이유로 테스트나 stub을 고치지 않고, 5단계 형식으로 결과만 알린다. 기존 테스트 실패가 섞여 있으면 그것은 따로 알린다.
- 커밋은 사람이 요청할 때만 한다.

## 0단계. 시작 전 확인

- `$ARGUMENTS`가 비었거나 숫자가 아니면 멈추고 이슈 번호를 묻는다.
- `docs/features/` 아래에서 `issue-{N}.md`가 있는 기능 폴더를 찾는다. 여럿이면 어느 기능인지 묻는다. 없으면 `/test-scenarios {N}`을 먼저 하라고 알리고 멈춘다.
- `issue-{N}.md` 맨 위 승인 줄에 **시그니처와 시나리오 둘 다 승인 날짜**가 있어야 한다. "(승인 전)"이 있으면 멈춘다.
- 테스트 파일이나 stub 파일이 이미 있으면 읽고, 무엇이 있는지 보고한 뒤 이어서 할지 묻는다. 이미 구현이 들어 있는 파일은 덮어쓰지 않는다.

## 1단계. 읽기

- `issue-{N}.md`의 `## 1. 시그니처`와 `## 2. 테스트 시나리오`
- 테스트 파일 자리: `issue-{N}.md`에 적힌 테스트 파일. 없으면 `issues.md`의 이슈 {N} "만드는 것"의 테스트 줄과 `prd.md` 파일 표(예: `Test/Editor/Attendance/AttendanceTest`)를 따르고, 어느 문서에서 가져왔는지 보고한다. 어디에도 없으면 묻는다.
- 기존 테스트의 모양: `Assets/01_Script/Test/Editor/Upgrade/UpgradeTest.cs` (테스트 데이터 만드는 법, 주석, 단언 방식)
- `CLAUDE.md`의 코드 규칙

## 2단계. stub 만들기

목적은 **테스트가 컴파일되는 것** 하나다.

- 만드는 범위: 테스트가 참조하는 타입과, 그 타입이 컴파일되는 데 필요한 타입만 만든다. 보통 `4.Domain`(엔티티, 읽기 전용 인터페이스, 기획 값 줄과 표)이다. 테스트가 참조하지 않는 매니저, 유스케이스, UI는 만들지 않는다(구현 단계에서 만든다).
- 파일 자리, 이름, 접근 제한자, 매개변수, 반환 타입은 시그니처 그대로 쓴다.
- 본문 규칙:
  - 메서드, 생성자, 프로퍼티 getter 본문에는 `throw new NotImplementedException();`만 둔다. 식 본문이면 `=> throw new NotImplementedException();`로 쓴다.
  - 검증, 필드 대입, 계산, 기본 값 반환(`return 0;`, `return false;`)을 넣지 않는다. 기본 값을 돌려주면 우연히 통과하는 테스트가 생긴다.
  - 예외: `const` 값, `[SerializeField] private` 필드 선언, `[Serializable]`·`[CreateAssetMenu]` 같은 특성, 인터페이스 선언은 시그니처대로 적는다. 이것은 동작이 아니라 모양이다.
  - `out` 매개변수가 있는 메서드도 본문은 `throw`만 둔다(컴파일된다).
- `CLAUDE.md` 코드 규칙을 지킨다. 클래스 위에 한 줄 한국어 주석을 달고, stub 메서드에는 `// 구현 전` 주석만 단다.
- `.meta` 파일은 Unity가 만든다. 3단계 뒤 컴파일(4단계)에서 에디터가 새 파일을 가져오면 `.meta`가 생겼는지 확인한다. 손으로 만들지 않는다.

## 3단계. 시나리오를 테스트로 바꾸기

- 자리: 1단계에서 정한 테스트 파일. 클래스 이름은 파일 이름과 같게 하고, 클래스 위에 무엇을 확인하는 테스트인지 한 줄 주석을 단다.
- 시나리오 한 줄마다 `[Test]` 메서드 하나를 만든다. 순서는 문서의 정상 → 경계 → 예외 순서를 따른다.
- **이름**: 시나리오의 「조건이면 기대 동작이다」를 밑줄로 이은 한국어로 쓴다(기존 테스트처럼).
  - 예: `- [ ] [경계] Attendance.GetReward — day가 0이면 ArgumentOutOfRangeException을 던진다` → `day가_0이면_ArgumentOutOfRangeException을_던진다`
  - 대상과 `[정상]` 같은 갈래 표시는 이름에 넣지 않는다. 이름이 겹치면 대상을 앞에 붙인다(예: `GetReward_...`).
  - C# 식별자로 쓸 수 없는 글자(`.`, `-`, `~`, `(`, `)`, `,`, 공백)는 밑줄로 바꾸거나 말로 푼다(예: `-1` → `마이너스_1`, `1~7일차` → `1일차부터_7일차까지`).
- **본문**: `// 준비:`, `// 실행:`, `// 확인:` 주석을 단다. 예외를 확인하는 테스트는 실행과 확인이 한 줄이면 `// 실행과 확인:`으로 쓴다.
- **단언**:
  - 예외는 `Assert.Throws<정확한 예외 타입>`으로 확인한다. `Assert.Catch`나 부모 타입을 쓰지 않는다. `NotImplementedException`이 우연히 잡혀 통과하지 않게 하려는 것이다.
  - 메시지 조건이 있으면 `Assert.Throws`가 돌려준 예외로 `Assert.That(exception.Message, Does.Contain("3일차"))`처럼 확인한다.
  - "예외 없이 만들어진다"는 `Assert.DoesNotThrow`로 확인한다.
  - 값은 `Assert.That(..., Is.EqualTo(...))`로 확인한다. 기대 값은 시나리오에 적힌 값을 그대로 쓴다.
- **테스트 데이터**:
  - 비공개 직렬화 필드를 가진 기획 값 줄은 `UpgradeTest.CreateSpec()`처럼 `JsonUtility.FromJson`으로 만든다. 숫자는 `CultureInfo.InvariantCulture`로 글자를 만든다.
  - NaN, 무한대처럼 표준 JSON 숫자로 쓸 수 없는 값은 `JsonUtility`가 그 글자를 읽는지 먼저 확인한다. 읽지 못하면 리플렉션 같은 우회를 스스로 고르지 말고 어떤 방법을 쓸지 묻는다.
  - 기본 기획 값은 테스트 클래스의 `private const`나 도우미 메서드로 한 번만 적는다.
- 코드 규칙(`CLAUDE.md`)을 지킨다: 4칸 들여쓰기, 새 줄 중괄호, 접근 제한자 명시, 필드 선언 뒤 빈 줄 두 줄, 함수 호출 안에 함수 호출 넣지 않기(단순한 것은 허용).

## 4단계. 컴파일하고 테스트 돌리기

1. 린트: `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`. 걸리면 `--severity warn`으로 자동 수정하고, 이름 규칙은 직접 고친다.
2. 컴파일: `unity --json command script recompile`을 요청하고 `unity --json command script recompile_status`가 `completed` 또는 `up_to_date`가 될 때까지 기다린다. `PIPELINE_UNREACHABLE`이면 잠시 뒤 다시 시도한다. 방법은 `.claude/hooks/domain-tests.sh`의 5~6단계와 같다.
   - 컴파일 오류가 있으면 테스트나 stub의 **모양**(오타, using, 타입)을 고친다. 시그니처를 바꿔야 고쳐지면 멈추고 묻는다.
3. 테스트: `unity --json command test run --mode editor --timeout 600`
4. 결과를 테스트마다 나눈다.
   - **새 테스트**: 모두 실패해야 하고, 실패 이유가 `NotImplementedException`이어야 한다. `Assert.Throws<ArgumentException>` 같은 테스트는 "Expected ArgumentException but was NotImplementedException" 형태면 맞다.
   - **다른 이유로 실패한 새 테스트**(예: 테스트 데이터를 만들다가 난 예외, `NullReferenceException`, 단언 값 오타): 테스트를 고치고 다시 돌린다. 시나리오의 뜻은 바꾸지 않는다.
   - **처음부터 통과한 새 테스트**: 고치지 말고 왜 통과하는지 찾아 알린다(예: 단언이 너무 느슨함, stub이 값을 돌려줌, 시나리오가 이미 있는 코드의 동작을 확인함). 단언이 느슨해서라면 고치고, 그 밖의 이유면 사람에게 묻는다.
   - **기존 테스트**: 모두 통과해야 한다. 실패하면 테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다(stub이 기존 이름과 겹치는 경우 등).

## 5단계. 보고

첫 줄에 아래 형식으로 알린다.

```
새 테스트 N개 중 N개 실패, 기존 테스트 N개 통과
```

그 다음에:

- 만든 파일 경로(stub, 테스트, `.meta` 생성 여부)
- 새 테스트 이름과 실패 이유를 표로(`| 시나리오 | 테스트 이름 | 실패 이유 |`)
- 처음부터 통과한 테스트와 그 이유, 다른 이유로 실패해 고친 테스트
- 린트 결과
- Stop 훅이 새 테스트 실패를 알릴 수 있으며 Red 단계에서는 정상이라는 것
- 다음 단계는 "테스트를 통과하게 구현하기"라는 것
