// 룰렛을 돌리는 일(당첨 칸 뽑기 + 재화 지급)을 맡는 유스케이스 클래스.
public class SpinRouletteUseCase
{
    public bool CanExecute()
    {
        // 지금 돌릴 수 있는지는 룰렛 매니저에 묻는다.
        return RouletteManager.Instance.CanSpin();
    }

    public bool Execute(out RouletteSpinResult result)
    {
        // 1단계: 룰렛을 돌려 결과를 정한다. 돌릴 수 없으면 아무것도 바꾸지 않고 끝낸다.
        if (!RouletteManager.Instance.TrySpin(out result))
        {
            return false;
        }

        // 2단계: 당첨 보상을 재화에 더한다.
        CurrencyManager.Instance.Add(result.Reward);
        return true;
    }
}
