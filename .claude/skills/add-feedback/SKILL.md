---
name: add-feedback
description: IFeedback을 구현하는 새 피드백(피격 연출) 컴포넌트를 Assets/01_Script/Ingame/Feedback/ 에 추가한다. "피드백 추가", "타격 시 화면 흔들기", "대미지 숫자 띄우기"처럼 새 연출을 만들 때 사용한다.
---

# add-feedback

`IFeedback`을 구현하는 피드백 컴포넌트를 **파일 하나**만 새로 만든다. 이 Skill이 만드는 파일은 `Assets/01_Script/Ingame/Feedback/<이름>Feedback.cs` 하나뿐이며, 다른 파일은 바꾸지 않는다.

## 먼저 읽을 것

- `CLAUDE.md` (코드 규칙, 주석 규칙, 빈 줄 두 줄 규칙, 매니저·UI 분리, 범위)
- `Assets/01_Script/Ingame/Feedback/IFeedback.cs`, `FeedbackContainer.cs`
- 같은 폴더의 기존 피드백(`ScaleFeedback`, `FlashFeedback`, `SoundFeedback` 등)과 `ClickInfo`(`Assets/01_Script/Ingame/Click/ClickInfo.cs`)

현재 인터페이스의 재생 메서드는 `void Play(ClickInfo clickInfo)`이다. 요청에서 "PlayFeedback"이라 부르는 것은 이 메서드다. 시그니처는 읽은 파일 기준으로 확인한다.

## 작업 순서

1. **확인**: `Play`의 매개변수(`ClickInfo`의 `Damage`, `HitPosition`, `ClickType` 등)와 새 연출에 필요한 참조(Transform, SpriteRenderer, Camera, AudioSource 등)·조절값(세기, 시간, 색 등)을 정리한다.
2. **멈춤 판단**: 연출을 구현하려면 `Capybara`, `FeedbackContainer`, `IFeedback`, `UpgradeManager`나 기존 피드백을 바꿔야 하는 경우, 파일을 만들기 전에 멈추고 그 이유를 사용자에게 알린다. 사용자 승인 없이 진행하지 않는다. (예: `ClickInfo`에 없는 정보가 필요하거나, 컨테이너가 새 피드백을 모으지 못하는 경우)
3. **작성**: `Assets/01_Script/Ingame/Feedback/<이름>Feedback.cs` 하나만 만든다. 클래스 이름은 파일 이름과 같다.
4. **검증**
   - `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 실행한다. 실패하면 `dotnet format Tools/Lint/Lint.csproj --severity warn`으로 고치고 다시 검사한다. 이름 규칙 위반은 직접 고친다. `--no-verify` 등으로 우회하지 않는다.
   - Unity CLI(unity-editor-mcp)가 연결돼 있으면 다시 컴파일(`recompile`)하고 Console에 오류가 없는지 확인한다. 연결이 없으면 **컴파일 미확인**이라고 보고한다.

## 구현 규칙

- `MonoBehaviour, IFeedback`을 구현한다. 클래스 위에 무엇을 하는 클래스인지 한국어 주석 한 줄, 메서드 안에는 단계마다 한 줄 주석을 단다.
- `Play`는 **연출만** 한다. 골드나 게임 데이터를 바꾸지 않는다. 다른 피드백, `Capybara`, `UpgradeManager`를 참조하지 않는다.
- 조절값은 기본값을 둔 `[SerializeField] private _camelCase` 필드로 둔다(`[Header]`로 묶는다). public 필드는 쓰지 않는다.
- 고정된 참조(`GetComponent` 등)는 `Awake`에서 한 번 찾아 필드에 저장한다. `Play`에서 매번 찾지 않는다. 원래 값(크기, 색, 위치 등)도 `Awake`에서 저장한다.
- 같은 대상에 Tween을 다시 시작하면 이전 Tween을 `DOKill()`로 끊고, 저장해둔 기준값으로 되돌린 뒤 시작한다. (기존 `ScaleFeedback`, `FlashFeedback` 방식)
- 필수 Inspector 칸이나 필수 컴포넌트가 비어 있으면 조용히 건너뛰지 않는다. `Awake`에서 `Debug.LogError`로 어떤 오브젝트의 어떤 칸이 비었는지 알리거나 `[RequireComponent]`를 쓴다.
- 코드 규칙은 `CLAUDE.md`를 따른다: PascalCase 메서드, `_camelCase` private 필드, Allman 중괄호, 4칸 공백, `private` 명시(`Awake`에도), 필드 선언이 끝나면 빈 줄 두 줄 뒤에 첫 메서드.
- 씬(`.unity`)과 프리팹(`.prefab`)은 건드리지 않는다. 오브젝트에 붙이는 일은 사용자가 Unity Editor에서 한다.
- 요청에 없는 기능은 추가하지 않는다.

## 보고할 것

- 새 파일 경로와 기존 파일 변경 여부(없어야 한다)
- 서식 검사 결과와 Console 확인 여부(컴파일 미확인이면 그렇게 명시)
- 사용자가 Unity에서 할 일: **붙일 오브젝트**, **연결할 Inspector 칸**, **Play에서 볼 동작**
- `FeedbackContainer`가 피드백을 모으는 방식 때문에 추가로 연결해야 하는 것이 있으면 그 내용(직접 고치지 말고 알리기만 한다)
