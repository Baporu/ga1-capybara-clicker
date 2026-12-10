using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// 게임 서버에서 출석 보상 CSV를 내려받아 파싱해 돌려주는 저장소 구현체.
public class ServerAttendanceRewardRepository : IAttendanceRewardRepository
{
    // 요청 제한 시간(초)
    private const int TimeoutSeconds = 10;

    // CSV를 내려받을 주소
    private readonly string _url;

    // CSV 문자열을 보상 목록으로 바꾸는 파서
    private readonly AttendanceRewardCsvParser _parser;


    public ServerAttendanceRewardRepository(string url)
    {
        // 주소를 들고 파서를 만든다.
        _url = url;
        _parser = new AttendanceRewardCsvParser();
    }

    public IEnumerator Load(Action<IReadOnlyList<AttendanceReward>> onLoaded)
    {
        // 1단계: 주소로 GET 요청을 보낸다.
        using (UnityWebRequest request = UnityWebRequest.Get(_url))
        {
            request.timeout = TimeoutSeconds;
            yield return request.SendWebRequest();

            // 2단계: 요청이 실패하면 이유를 남기고 null로 알린다.
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"출석 보상 CSV를 받지 못했습니다: {request.result}, {request.error}");
                onLoaded(null);
                yield break;
            }

            // 3단계: 받은 문자열을 파싱한다. 형식이 틀리면 이유를 남기고 null로 알린다.
            string csvText = request.downloadHandler.text;
            IReadOnlyList<AttendanceReward> rewards;
            try
            {
                rewards = _parser.Parse(csvText);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"출석 보상 CSV를 읽지 못했습니다: {exception.Message}");
                onLoaded(null);
                yield break;
            }

            // 4단계: 파싱한 보상 목록을 넘긴다.
            onLoaded(rewards);
        }
    }
}