using System;
using UnityEngine;

// 보상 표로 Roulette를 만들고 돌리기를 맡는 싱글톤 클래스. UI를 모른다.
public class RouletteManager : SingletonBehaviour<RouletteManager>
{
    [SerializeField] private RouletteTableSO _rouletteTable;

    // 룰렛 엔티티
    private Roulette _roulette;


    protected override void Awake()
    {
        // 싱글톤 중복 제거를 먼저 처리한다.
        base.Awake();

        // 1단계: 보상 표가 연결됐는지 확인한다.
        if (_rouletteTable == null)
        {
            throw new InvalidOperationException("RouletteManager에 RouletteTableSO가 연결되지 않았습니다.");
        }

        // 2단계: 보상 표로 룰렛 엔티티를 만든다. 표가 잘못됐으면 여기서 예외가 난다.
        _roulette = new Roulette(_rouletteTable.Slots);
    }

    // 룰렛 상태를 읽기 전용으로 돌려준다
    public IReadOnlyRoulette Get()
    {
        return _roulette;
    }

    // 지금 돌릴 수 있는지 돌려준다 (하루 횟수 제한은 작업 2에서 더한다)
    public bool CanSpin()
    {
        return true;
    }

    // 룰렛을 돌려 결과를 정한다. 실패하면 result는 default다
    public bool TrySpin(out RouletteSpinResult result)
    {
        // 1단계: 돌릴 수 없으면 아무것도 바꾸지 않고 실패한다.
        if (!CanSpin())
        {
            result = default;
            return false;
        }

        // 2단계: 무작위 값으로 당첨 칸을 뽑는다.
        double roll = UnityEngine.Random.value;
        result = _roulette.Pick(roll);
        return true;
    }
}
