// 오늘 출석 보상을 받는 일(출석 수령 + 재화 지급)을 맡는 유스케이스 클래스.
public class ClaimAttendanceUseCase
{
    public bool CanExecute()
    {
        // 오늘 수령할 수 있는지는 출석 매니저에 묻는다.
        return AttendanceManager.Instance.CanClaim();
    }

    public bool Execute()
    {
        // 1단계: 출석을 수령한다. 수령할 수 없으면 아무것도 바꾸지 않고 끝낸다.
        if (!AttendanceManager.Instance.TryClaim(out Currency reward))
        {
            return false;
        }

        // 2단계: 받은 보상을 재화에 더한다.
        CurrencyManager.Instance.Add(reward);
        return true;
    }
}
