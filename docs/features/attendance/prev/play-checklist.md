# 출석 Play 확인 체크리스트

## 이슈 4. 7일 한 바퀴 돌기

- [ ] Given 저장된 받은 칸 수를 6, 마지막 수령일을 어제로 바꿨을 때, When 창을 열면, Then 1~6일차가 체크되고 7일차가 강조되고 수령 버튼이 활성이다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: Play를 멈춘 상태에서 레지스트리 HKCU\Software\Unity\UnityEditor\DefaultCompany\CapybaraClicker의 `{이메일}_Attendance_ClaimedCount_h…`(DWORD)를 6으로, `{이메일}_Attendance_LastClaimDate_h…`(yyyy-MM-dd 문자열, 끝에 null 바이트가 붙은 바이너리)를 어제 날짜로 바꾼다 → Play → 로그인 → 출석 버튼을 누른다 → 1~6일차 체크, 7일차 강조, 수령 버튼 활성
- [ ] Given 위 상태에서, When 수령 버튼을 누르면, Then 젬이 100 늘고, 7칸 모두 체크되고, 어느 칸도 강조되지 않고, 수령 버튼이 회색이다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 조건 1의 상태에서 수령 버튼을 누른다 → HUD 젬이 100 늘고, 7칸 모두 체크되고, 강조 칸이 없고, 수령 버튼이 회색이다
- [ ] Given 7일차를 받은 상태에서 저장된 마지막 수령일을 어제로 바꿨을 때, When Play를 시작해 창을 열면, Then 체크가 모두 꺼지고, 1일차가 강조되고, 수령 버튼이 활성이다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 조건 2 다음에 Play를 멈추고 레지스트리의 `{이메일}_Attendance_LastClaimDate_h…`를 어제 날짜(yyyy-MM-dd)로 바꾼다. ClaimedCount는 7 그대로 둔다 → Play → 로그인 → 출석 버튼을 누른다 → 체크가 모두 꺼지고, 1일차가 강조되고, 수령 버튼이 활성이다
- [ ] Given 위 상태에서, When 수령 버튼을 누르면, Then 젬이 10 늘고 1일차만 체크된다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 조건 3의 상태에서 수령 버튼을 누른다 → HUD 젬이 10 늘고 1일차만 체크되고 2일차가 강조된다

## 이슈 5. 앱 복귀 시 날짜 반영

- [ ] Given 오늘 이미 받아 창의 수령 버튼이 회색일 때, When 다른 창으로 전환한 뒤 PC 날짜를 다음 날로 바꾸고 게임 창으로 돌아오면, Then 수령 버튼이 활성이 되고, 다음 칸이 강조되고, `MessageText`가 보인다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: Play → 로그인 → 출석 버튼 → 수령 버튼을 눌러 회색으로 만든다 → 다른 창으로 전환해 PC 날짜를 다음 날로 바꾼다 → 게임 창을 클릭한다 → 수령 버튼이 활성이 되고, 다음 칸이 강조되고, MessageText가 보인다
- [ ] Given 위 상태에서, When 수령 버튼을 누르면, Then 다음 칸의 보상을 받는다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 위 상태에서 수령 버튼을 누른다 → HUD 젬이 다음 칸 보상만큼 늘고, 그 칸이 받은 칸으로 체크되며, 수령 버튼이 다시 회색이 된다
- [ ] Given 날짜가 바뀌지 않았을 때, When 다른 창으로 전환했다가 돌아오면, Then 화면이 그대로이고 오류가 나지 않는다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 출석 창을 연 채 다른 창으로 전환했다가 날짜를 바꾸지 않고 게임 창을 클릭한다 → 칸·수령 버튼·MessageText가 그대로이고 Console에 오류가 없다
- [ ] Given 출석 창이 닫혀 있을 때, When 날짜가 바뀐 뒤 게임 창으로 돌아오면, Then 창은 저절로 열리지 않는다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 출석 창을 닫는다 → 다른 창으로 전환해 PC 날짜를 다음 날로 바꾼다 → 게임 창을 클릭한다 → 출석 창이 닫힌 채로 있다(출석 버튼을 누르면 수령 버튼이 활성인 창이 열린다)
- [ ] Given 게임 창에 포커스를 둔 채 창을 열어 두었을 때, When PC 날짜를 다음 날로 바꾸면, Then 수령 버튼은 회색 그대로다(알려진 단점, 창을 다시 열면 갱신된다).
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 오늘 받아 수령 버튼이 회색인 창을 연 채 게임 창에서 포커스를 옮기지 않고 날짜를 바꾼다 → 수령 버튼이 회색 그대로다 → 창을 닫았다 다시 열면 수령 버튼이 활성이 된다

## 이슈 6. 게임 씬 진입 시 자동 열기

- [ ] Given 오늘 받을 보상이 있을 때, When 로그인해서 게임 씬에 들어오면, Then 출석 창이 자동으로 열려 있고 수령 버튼이 활성이다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 오늘 아직 받지 않은 계정으로 LoginScene에서 로그인한다 → GameScene이 열리면 출석 창이 이미 열려 있고 수령 버튼을 누를 수 있다
- [ ] Given 오늘 이미 받았을 때, When 로그인해서 게임 씬에 들어오면, Then 출석 창이 열리지 않는다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 오늘 이미 받은 계정으로 로그인한다 → GameScene에 들어와도 출석 창이 닫혀 있다
- [ ] Given 자동으로 열린 창을 받지 않고 닫았을 때, When 게임을 계속하거나 다른 창으로 전환했다가 돌아오면, Then 창이 다시 자동으로 열리지 않는다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 자동으로 열린 출석 창을 닫기 버튼으로 닫는다 → 카피바라를 몇 번 누르고 다른 앱 창으로 갔다가 Game 뷰로 돌아온다 → 출석 창이 다시 열리지 않는다
- [ ] Given 자동으로 열린 창을 닫았을 때, When HUD 출석 버튼을 누르면, Then 창이 열리고 수령할 수 있다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 자동으로 열린 출석 창을 닫는다 → HUD 출석 버튼을 누른다 → 창이 열린다 → 수령 버튼을 누른다 → HUD 재화가 보상만큼 늘어난다
- [ ] Given 날짜가 손상된 계정일 때, When 게임 씬에 들어오면, Then 출석 창이 열리지 않는다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 그 계정의 PlayerPrefs 출석 마지막 수령일 값을 날짜가 아닌 글자로 바꾼다 → 그 계정으로 로그인한다 → Console에 손상 경고가 뜨고 출석 창이 열리지 않는다
- [ ] Given 계정 A로 오늘 보상을 받았을 때, When Play를 다시 시작해 아직 받지 않은 계정 B로 로그인하면, Then 출석 창이 자동으로 열린다.
  - 연결: wired
  - 코드 검증(ac-verifier): ✅ (Play 미실행)
  - 볼 것: 계정 A로 로그인해 수령한다 → Play를 멈췄다가 다시 시작한다 → 오늘 받지 않은 계정 B로 로그인한다 → GameScene에 들어오면 출석 창이 자동으로 열려 있다
- 참고(ac-verifier, 추측): 로그인 없이 GameScene에서 바로 Play하면 AttendanceManager.Awake가 LoginScene으로 보내며 return하는데, 같은 프레임의 UI_AttendanceButton.Start에서 CanClaim이 NullReferenceException을 낼 수 있다. 정상 로그인 흐름은 해당 없음. GameScene 직접 Play 시 Console을 볼 것.
