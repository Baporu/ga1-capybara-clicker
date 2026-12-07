---
paths:
  - "Assets/01_Script/Ingame/**/*.cs"
---

# 인게임 구조

- 대미지는 모두 `Capybara.Hit(ClickInfo)` 한 곳으로 들어간다. 입력을 받는 클래스는 `ClickInfo`를 만들어 `Hit`에 넘기기만 하고, 골드를 직접 바꾸거나 연출을 직접 부르지 않는다.
- 클릭 대미지와 자동 대미지는 `UpgradeManager.ClickPower`, `UpgradeManager.AutoPower`에서 읽어 `ClickInfo`에 담는다. 인게임 코드가 업그레이드 레벨과 효과를 직접 계산하지 않는다.
- 골드는 `CurrencyManager.Add(Currency)`로만 바꾼다. 인게임은 재화 규칙을 직접 만들지 않고, 재화와 업그레이드의 구조는 `.claude/rules/outgame.md`를 따른다.
- 새 연출을 추가할 때는 `IFeedback` 구현 컴포넌트를 더하고 `Capybara`, `FeedbackContainer`, `IFeedback`을 고치지 않는다. 순서는 `add-feedback` Skill을 따른다.
