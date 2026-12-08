"""Unity EditMode 테스트 결과(TestResults.xml)를 테스트별로 출력한다.

`unity --json command test run`은 실패하면 실패 이름 일부만 주고 이유를 주지 않는다.
Unity는 마지막 실행 결과를 Application.persistentDataPath/TestResults.xml에 남기므로 그 파일을 읽는다.

사용법 (프로젝트 루트에서):
    python -I .claude/skills/tdd-green/test_results.py [클래스 이름 접두사]

출력:
    run: 실행 시각, 전체/통과/실패 수
    테스트마다 한 줄: 결과<TAB>전체 이름<TAB>실패 메시지(줄바꿈을 공백으로 이은 앞 240자)
    마지막 줄: 접두사에 맞는 테스트의 통과/실패 수와 그 밖의 테스트의 통과/실패 수
"""

import os
import re
import sys
import xml.etree.ElementTree as ET


def read_setting(text, key):
    # ProjectSettings.asset에서 "  key: value" 줄의 값을 읽는다
    match = re.search(r"^\s*" + key + r":\s*(.+)$", text, re.MULTILINE)
    return match.group(1).strip() if match else None


def result_path():
    # Windows의 persistentDataPath는 %USERPROFILE%/AppData/LocalLow/<회사>/<제품>이다
    with open("ProjectSettings/ProjectSettings.asset", encoding="utf-8") as f:
        text = f.read()
    company = read_setting(text, "companyName")
    product = read_setting(text, "productName")
    home = os.path.expanduser("~")
    return os.path.join(home, "AppData", "LocalLow", company, product, "TestResults.xml")


def main():
    prefix = sys.argv[1] if len(sys.argv) > 1 else None
    path = result_path()
    if not os.path.exists(path):
        print("결과 파일이 없다: " + path)
        return 1

    root = ET.parse(path).getroot()
    print("run: {0} total={1} passed={2} failed={3}".format(
        root.get("start-time"), root.get("total"), root.get("passed"), root.get("failed")))

    counts = {"target_pass": 0, "target_fail": 0, "other_pass": 0, "other_fail": 0}
    for case in root.iter("test-case"):
        name = case.get("fullname")
        result = case.get("result")
        is_target = prefix is None or name.startswith(prefix)
        passed = result == "Passed"
        key = ("target_" if is_target else "other_") + ("pass" if passed else "fail")
        counts[key] += 1

        # 대상 테스트는 모두, 그 밖의 테스트는 실패만 출력한다
        if is_target or not passed:
            node = case.find("failure/message")
            raw = node.text if node is not None and node.text else ""
            message = " ".join(raw.split())
            print("{0}\t{1}\t{2}".format(result, name, message[:240]))

    print("target: passed={target_pass} failed={target_fail} / other: passed={other_pass} failed={other_fail}".format(**counts))
    return 0


if __name__ == "__main__":
    sys.exit(main())
