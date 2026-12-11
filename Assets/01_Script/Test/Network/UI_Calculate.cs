using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public enum OperationType
{
    add,
    sub,
    mul,
    div
}

public class UI_Calculate : MonoBehaviour
{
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

    private void Calculate(OperationType operation)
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

        StopAllCoroutines();
        StartCoroutine(GetCalculation(operation, number1, number2));
    }

    private IEnumerator GetCalculation(OperationType operation, int number1, int number2)
    {
        string finalUrl = $"{_url}/{operation.ToString()}?number1={number1}&number2={number2}";
        Debug.Log(finalUrl);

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

        // 4. 응답의 데이터를 확인한다.
        _resultText.text = request.downloadHandler.text;
    }
}