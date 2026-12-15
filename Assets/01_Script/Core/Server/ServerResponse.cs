using UnityEngine;

// 게임 API 서버가 돌려주는 상태 코드와 본문 데이터를 담는 클래스
public class ServerResponse
{
    // 200번대는 성공, 400번대는 클라이언트의 오류, 500번대의 서버의 오류
    public long StatusCode { get; }
    public string Body { get; }

    public bool IsSuccess => StatusCode >= 200 && StatusCode < 300;

    public ServerResponse(long statusCode, string body)
    {
        StatusCode = statusCode;
        Body = body;
    }
}