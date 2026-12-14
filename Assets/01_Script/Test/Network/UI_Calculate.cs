using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

// Calculate/Add가 반환해주는 JSON <-> Class 직렬화 객체
[Serializable]
public class CalculateResult
{
    public float result;
}

public class UI_Calculate : MonoBehaviour
{
    public enum OperationType
    {
        add,
        sub,
        mul,
        div
    }

    [SerializeField] private string _url = "http://127.0.0.1:8000/calculate";
    [SerializeField] private TMP_InputField _inputField1;
    [SerializeField] private TMP_InputField _inputField2;
    [SerializeField] private Button[] _buttons;
    [SerializeField] private TextMeshProUGUI _resultText;


    private void Awake()
    {
        for (int i = 0; i < _buttons.Length; i++)
        {
            if (_buttons[i] == null)
                continue;

            OperationType operation = (OperationType)(i % _buttons.Length);
            _buttons[i].onClick.AddListener(() => Calculate(operation));
        }
    }

    private async void Calculate(OperationType operation)
    {
        if (!int.TryParse(_inputField1.text, out int number1) || !int.TryParse(_inputField2.text, out int number2))
        {
            _resultText.text = "숫자를 입력해주세요.";
            return;
        }

        if (operation == OperationType.div && number2 == 0)
        {
            _resultText.text = "0으로 나눌 수 없습니다.";
            return;
        }

        // 1. 결과 값을 네트워크로 받아오고
        // 호출과 결과 값을 기다릴 수 있고 UI와 분리할 수도 있다.
        string result = await GetCalculation(operation, number1, number2);

        // 2. 그 결과 값을 UI에 적용하고 싶다.
        // result = {"result" : 50}

        /*
         * JObject jsonText = result;
         * _resultText.text = jsonText["result"].ToString();
         */

        CalculateResult calculateResult = JsonUtility.FromJson<CalculateResult>(result);
        _resultText.text = calculateResult.result.ToString();
    }

    private async Task<string> GetCalculation(OperationType operation, int number1, int number2)
    {
        string finalUrl = $"{_url}/{operation.ToString()}?number1={number1}&number2={number2}";
        Debug.Log(finalUrl);

        // 1. 주소로 보낼 요청 객체를 만든다.
        UnityWebRequest request = UnityWebRequest.Get(finalUrl);

        // 2. 요청을 보낸다.
        await request.SendWebRequest();

        // 3. 요청이 실패한다면 이유를 확인한다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"텍스트를 받지 못 했습니다: {request.result}, {request.error}");
            return null;
        }

        return request.downloadHandler.text;
    }
}