using System;
using System.Threading.Tasks;

// 인스펙터에 연결된 보상 표(ScriptableObject)를 그대로 내주는 공급자 클래스. 서버 표를 못 받았을 때의 폴백이다.
public class AssetAttendanceRewardTableProvider : IAttendanceRewardTableProvider
{
    // 내줄 보상 표
    private readonly IAttendanceRewardTable _table;


    public AssetAttendanceRewardTableProvider(IAttendanceRewardTable table)
    {
        // 1단계: 보상 표가 없으면 만들 수 없다.
        if (table == null)
        {
            throw new ArgumentNullException(nameof(table), "출석 보상 표가 null입니다.");
        }

        // 2단계: 보상 표를 들고 있는다.
        _table = table;
    }

    public Task<IAttendanceRewardTable> LoadAsync()
    {
        // 이미 메모리에 있으니 기다릴 것 없이 완료된 작업으로 돌려준다.
        return Task.FromResult(_table);
    }
}
