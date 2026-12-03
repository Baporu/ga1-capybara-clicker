using UnityEngine;

// 클릭을 하면 카피바라가 맞게 하고 싶다.
// 맞은 대미지를 골드로 바꿔 GameManager에 전달하는 카피바라 클래스
public class Capybara : MonoBehaviour
{
    private ScaleFeedback _scaleFeedback;
    private FlashFeedback _flashFeedback;


    private void Awake()
    {
        _scaleFeedback = GetComponentInChildren<ScaleFeedback>();
        _flashFeedback = GetComponentInChildren<FlashFeedback>();
    }

    public void Hit(double damage)
    {
        // 0 이하의 대미지는 무시한다.
        if (damage <= 0)
            return;

        // 대미지만큼 골드를 번다.
        GameManager.Instance.AddGold(damage);

        // 1. Punch
        _scaleFeedback.PlayScale();

        // 2. Color
        _flashFeedback.PlayFlash();
    }
}