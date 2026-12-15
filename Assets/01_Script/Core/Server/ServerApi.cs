using UnityEngine;
using UnityEngine.Networking;
using Cysharp.Threading.Tasks;

// 게임 API 서버에 요청을 보내고 응답(ServerResponse)를 반환하는 정적 클래스
public static class ServerApi
{
    // 서버의 주소
    private const string BaseUrl = "http://127.0.0.1:8000";


    // UniTask란 기존 C# Task를 좀 더 유니티에 맞게 개조한 외부 라이브러리
    // - 클래스 대신 구조체를 씀으로써 매 번 메모리 힙 할당 X
    // - 유니티 이벤트 사이클에 맞춘 여러 추가적인 비동기 함수들이 있음
    public static async UniTask<ServerResponse> GetAsync(string path)
    {
        // 1. 주소와 경로를 합쳐서 최종 주소를 만든다.
        string finalUrl = BaseUrl + path;

        // 2. GET 요청을 만든다.
        using UnityWebRequest request = UnityWebRequest.Get(finalUrl);

        // 3. 요청을 보낸다. (비동기 함수이기 때문에 완료될 때까지 기다려야 한다.)
        try
        {
            await request.SendWebRequest();
            // 이미 암시적 형변환이 일어나지만 명시적으로 변환하고 싶을 땐 이렇게
            // await request.SendWebRequest().ToUniTask();
        }

        catch (System.Exception exception)
        {
            Debug.LogError($"서버 요청에 실패했습니다: {path}, {exception.Message}");
        }

        return new ServerResponse(request.responseCode, request.downloadHandler.text);
    }

    public static async UniTask<ServerResponse> PostAsync(string path, string json)
    {
        // 1. 주소와 경로를 합쳐서 최종 주소를 만든다.
        string finalUrl = BaseUrl + path;

        // 2. POST 요청을 만든다. (뒤에 contentType을 빼면 Obsolete 경고가 뜨는데, 어떤 데이터를 보낼 건지 알려줘야 한다.)
        using UnityWebRequest request = UnityWebRequest.Post(finalUrl, json, "application/json");

        // 3. 요청을 보낸다. (비동기 함수이기 때문에 완료될 때까지 기다려야 한다.)
        try
        {
            await request.SendWebRequest();
        }

        catch (System.Exception exception)
        {
            Debug.LogError($"서버 요청에 실패했습니다: {path}, {exception.Message}");
        }

        return new ServerResponse(request.responseCode, request.downloadHandler.text);
    }
}