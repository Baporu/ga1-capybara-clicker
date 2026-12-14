using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// 게임 서버에서 출석 보상 표(JSON)를 받아 DTO로 바꿔 내주는 공급자 클래스.
public class ServerAttendanceRewardTableProvider : IAttendanceRewardTableProvider
{
    // 서버 응답을 기다리는 최대 시간(초)
    private const int TimeoutSeconds = 5;

    // 보상 표를 받아올 주소
    private readonly string _url;


    public ServerAttendanceRewardTableProvider(string url)
    {
        // 1단계: 주소가 비어 있으면 요청할 수 없다.
        if (string.IsNullOrEmpty(url))
        {
            throw new ArgumentException("서버 주소가 비어 있습니다.", nameof(url));
        }

        // 2단계: 주소를 들고 있는다.
        _url = url;
    }

    public async Task<IAttendanceRewardTable> LoadAsync()
    {
        // 1단계: 서버에 보상 표를 요청하고 응답을 기다린다.
        using UnityWebRequest request = UnityWebRequest.Get(_url);
        request.timeout = TimeoutSeconds;
        await request.SendWebRequest();

        // 2단계: 요청이 성공하지 못했으면 예외로 알린다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            throw new InvalidOperationException($"출석 보상 표 요청에 실패했습니다: {request.error}");
        }

        // 3단계: JSON을 DTO로 바꾼다.
        string jsonText = request.downloadHandler.text;
        AttendanceRewardDataTableDTO table = JsonUtility.FromJson<AttendanceRewardDataTableDTO>(jsonText);

        // 4단계: 표나 줄이 비어 있으면 예외로 알린다. 줄 수와 값 검증은 엔티티가 한다.
        if (table == null || table.datas == null)
        {
            throw new InvalidOperationException("출석 보상 표 JSON에 datas가 없습니다.");
        }

        return table;
    }
}
