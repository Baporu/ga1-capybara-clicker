---
paths:
  - "Assets/01_Script/Ingame/**/*.cs"
  - "Assets/01_Script/UI/**/*.cs"
---

# 인게임 구조

- 대미지는 모두 `Capybara.Hit(ClickInfo)` 한 곳으로 들어간다. 입력을 받는 클래스는 `ClickInfo`를 만들어 `Hit`에 넘기기만 하고, 골드를 직접 바꾸거나 연출을 직접 부르지 않는다.
- 골드는 `CurrencyManager.Add(CurrencyType.Gold, amount)`로만 바꾼다. 화면은 `OnCurrencyChanged`(바뀐 `CurrencyType`를 받는다)를 구독해 바뀔 때만 다시 그리고, `Update`에서 값을 읽지 않는다.
- 새 연출을 추가할 때는 `IFeedback` 구현 컴포넌트를 더하고 `Capybara`, `FeedbackContainer`, `IFeedback`을 고치지 않는다. 순서는 `add-feedback` Skill을 따른다.
- 화면에 보이는 큰 숫자는 `ToFormattedString()`으로 적는다.
