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
