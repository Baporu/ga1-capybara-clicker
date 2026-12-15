using UnityEngine;

public class AccountRequestTest : MonoBehaviour
{
    public class AccountRequest
    {
        public string email;
        public string password;

        public AccountRequest(string email, string password)
        {
            this.email = email;
            this.password = password;
        }
    }

    [SerializeField] private string _path = "/auth/login";

    private async void Start()
    {
        AccountRequest requestData = new AccountRequest("1@3.4", "1q2w3e4r");
        string data = JsonUtility.ToJson(requestData);

        ServerResponse response = await ServerApi.PostAsync(_path, data);

        if (response.IsSuccess)
        {
            Debug.Log(response.Body);
        }
        else
        {
            Debug.LogError(response.StatusCode);
        }
    }
}