#!/usr/bin/env bash
# Stop 훅: 커밋하지 않은 Domain 변경이 있으면 컴파일 후 EditMode 테스트를 돌린다.

# 1단계: 훅 입력(stdin JSON)을 읽는다
input=$(cat)

# 2단계: 이미 훅 때문에 이어진 턴이면 같은 실패로 막히지 않게 바로 끝낸다
if printf '%s' "$input" | grep -Eq '"stop_hook_active"[[:space:]]*:[[:space:]]*true'; then
    exit 0
fi

# 3단계: 프로젝트 루트로 이동한다
cd "${CLAUDE_PROJECT_DIR:-$(dirname "$0")/../..}" || exit 0

# 4단계: 커밋하지 않은 변경에 Domain 폴더 파일이 없으면 아무것도 하지 않는다
if ! git status --porcelain -uall -- Assets/01_Script | grep -Eq 'Assets/01_Script/(.*/)?([0-9]+\.)?Domain/'; then
    exit 0
fi

reminder="테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다."

# 도메인 리로드 중이라 Pipeline 서버에 연결되지 않으면 잠시 기다렸다가 다시 시도하는 함수
run_unity()
{
    local output
    for _ in $(seq 1 60); do
        output=$(unity --json "$@" 2>&1)
        local code=$?
        if printf '%s' "$output" | grep -q 'PIPELINE_UNREACHABLE'; then
            sleep 3
            continue
        fi
        printf '%s\n' "$output"
        return $code
    done
    printf '%s\n' "$output"
    return 1
}

# 5단계: 컴파일을 요청하고 끝날 때까지 기다린다 (unity recompile은 400으로 실패해 pipeline 명령을 쓴다)
run_unity command script recompile > /dev/null
status_output=""
for _ in $(seq 1 120); do
    status_output=$(run_unity command script recompile_status)
    if printf '%s' "$status_output" | grep -Eq '"status"[[:space:]]*:[[:space:]]*"(idle|triggered|compiling)"'; then
        sleep 2
        continue
    fi
    break
done

# 6단계: 컴파일 오류가 있거나 상태를 못 읽으면 종료 코드 2로 끝낸다
if printf '%s' "$status_output" | grep -Eq '"(failed|compilationFailed)"[[:space:]]*:[[:space:]]*true' \
    || ! printf '%s' "$status_output" | grep -Eq '"status"[[:space:]]*:[[:space:]]*"(completed|up_to_date)"'; then
    {
        echo "컴파일 오류가 있어 테스트를 돌리지 못했다:"
        echo "$status_output"
        echo "$reminder"
    } >&2
    exit 2
fi

# 7단계: EditMode 테스트를 돌린다
test_output=$(run_unity command test run --mode editor --timeout 600)
test_exit=$?

# 8단계: 실패한 테스트의 이름과 메시지를 JSON 텍스트에서 뽑는다 (jq 없이 awk 사용)
failed=$(printf '%s\n' "$test_output" | awk '
    /"fullName":/ { sub(/^[^:]*:[[:space:]]*"/, ""); sub(/",?[[:space:]]*$/, ""); name = $0 }
    /"status":/   { sub(/^[^:]*:[[:space:]]*"/, ""); sub(/",?[[:space:]]*$/, ""); status = $0 }
    /"message":/  {
        sub(/^[^:]*:[[:space:]]*/, ""); sub(/,?[[:space:]]*$/, ""); gsub(/^"|"$/, "")
        if (status == "Failed" || status == "Error") print "- " name ": " $0
    }')

# 9단계: 실패한 테스트가 있거나 실행 자체가 실패하면 종료 코드 2로 끝낸다
if [ -n "$failed" ]; then
    {
        echo "실패한 EditMode 테스트:"
        echo "$failed"
        echo "$reminder"
    } >&2
    exit 2
fi
if [ $test_exit -ne 0 ] || ! printf '%s' "$test_output" | grep -Eq '"success"[[:space:]]*:[[:space:]]*true'; then
    {
        echo "EditMode 테스트가 실패했다:"
        # 실패 시 CLI는 결과 목록 대신 오류 문구(실패한 테스트 이름 포함)만 준다
        error_lines=$(printf '%s
' "$test_output" | grep '"message":' | sed -E 's/^[[:space:]]*"message":[[:space:]]*"//; s/",?$//')
        if [ -n "$error_lines" ]; then
            echo "$error_lines"
        else
            echo "$test_output"
        fi
        echo "$reminder"
    } >&2
    exit 2
fi

exit 0
