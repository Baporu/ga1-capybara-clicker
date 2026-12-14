using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class AttendanceRewardData
{
    public int Day;
    public string Type;
    public int Amount;
}

[Serializable]
public class AttendanceRewardDataTableDTO
{
    public List<AttendanceRewardData> datas;
}

public class RewardTableTest : MonoBehaviour
{
    private async void Start()
    {
        using UnityWebRequest request = UnityWebRequest.Get("http://localhost:8000/tables/attendance_reward");
        await request.SendWebRequest();

        string jsonText = request.downloadHandler.text;
        Debug.Log(jsonText);

        AttendanceRewardDataTableDTO table = JsonUtility.FromJson<AttendanceRewardDataTableDTO>(jsonText);
        foreach (AttendanceRewardData reward in table.datas)
        {
            Debug.Log("---------------------------------");
            Debug.Log($"{reward.Type}: {reward.Amount}");
        }
    }
}
