using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// 서버 JSON 한 줄(Day, Type, Amount)을 담는 출석 보상 DTO. JsonUtility가 채우므로 필드 이름이 JSON 키와 같다.
[Serializable]
public class AttendanceRewardData : IAttendanceReward
{
    public int Day;
    public string Type;
    public int Amount;

    // 문자열 Type을 CurrencyType으로 바꾼다. 읽지 못하면 Count를 돌려줘 엔티티 검증이 막게 한다
    CurrencyType IAttendanceReward.Type
    {
        get
        {
            // 1단계: 대소문자를 가리지 않고 enum으로 읽는다
            bool isParsed = Enum.TryParse(Type, true, out CurrencyType type);

            // 2단계: 읽지 못했으면 유효하지 않은 값(Count)으로 돌려준다
            return isParsed ? type : CurrencyType.Count;
        }
    }

    // DTO의 Amount는 int라서 double로 넓혀 돌려준다
    double IAttendanceReward.Amount => Amount;
}

// 서버가 내려준 출석 보상 JSON 표(datas 배열)를 담는 DTO. 리스트 순서가 일차 순서다.
[Serializable]
public class AttendanceRewardDataTableDTO : IAttendanceRewardTable
{
    public List<AttendanceRewardData> datas;

    // 출석 보상 목록 (읽기 전용)
    IReadOnlyList<IAttendanceReward> IAttendanceRewardTable.Rewards => datas;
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