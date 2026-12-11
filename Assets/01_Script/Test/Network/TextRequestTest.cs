using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// 목표: 웹(HTTP) 서버가 제공해주는 텍스트를 받아온다.
public class TextRequestTest : MonoBehaviour
{
    // 0. URL: 특정 데이터가 있는 '주소'
    [SerializeField] private string _url = "https://www.google.com";
    // add, sub, mul, div
    [SerializeField] private string _operation = "add";
    [SerializeField] private int _number1 = 20;
    [SerializeField] private int _number2 = 30;


    private void Start()
    {
        StartCoroutine(GetText());
    }

    private IEnumerator GetText()
    {
        // HTTP(Hyper Text Transfer Protocol) 웹 서버는
        // 요청(Request)을 보내면
        // 응답(Response)을 주는 약속을 가지고 있다.

        // Hyper Text = 링크가 있는 문자열

        string finalUrl = $"{_url}/{_operation}?number1={_number1}&number2={_number2}";

        // 1. 주소로 보낼 요청 객체를 만든다.
        UnityWebRequest request = UnityWebRequest.Get(finalUrl);

        // 2. 요청을 보낸다.
        yield return request.SendWebRequest();

        // 3. 요청이 실패한다면 이유를 확인한다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"텍스트를 받지 못 했습니다: {request.result}, {request.error}");
            yield break;
        }

        // 응답의 데이터를 확인한다.
        Debug.Log(request.downloadHandler.text);
    }
}