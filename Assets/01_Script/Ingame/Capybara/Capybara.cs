using UnityEngine;

// 클릭을 하면 카피바라가 맞게 하고 싶다.
// 맞은 대미지를 골드로 바꿔 GameManager에 전달하는 카피바라 클래스
public class Capybara : MonoBehaviour
{
    // 카피바라를 때리는 방법
    // 1. 사용자: 마우스 클릭
    // 2. 오리: 자동 클릭
    // 3. 스페이스 바: 클릭
    // 그리고 이 모든 것은 상호작용에 의해서 이루어진다.

    public void Hit(double damage)
    {
        // 0 이하의 대미지는 무시한다.
        if (damage <= 0)
            return;

        // 대미지만큼 골드를 번다.
        GameManager.Instance.AddGold(damage);
    }
}
