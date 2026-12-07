using UnityEngine;

// 클릭 파워와 자동 클릭 파워 같은 게임의 전역 데이터를 관리하는 싱글톤 클래스
public class GameManager : SingletonBehaviour<GameManager>
{
    // 클릭 한 번당 대미지(골드)
    [SerializeField] private double _clickPower = 1f;
    // 오리 자동 공격 한 번당 대미지(골드)
    [SerializeField] private double _autoPower = 1f;


    public double ClickPower => _clickPower;
    public double AutoPower => _autoPower;
}
