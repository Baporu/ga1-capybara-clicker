using UnityEngine;

// 클릭을 하면 카피바라가 맞게 하고 싶다.
// 맞은 대미지를 골드로 바꿔 GameManager에 전달하는 카피바라 클래스
public class Capybara : MonoBehaviour
{
    private FeedbackContainer _feedbackContainer;


    private void Awake()
    {
        // 자식의 IFeedback을 모아 컨테이너에 담는다.
        _feedbackContainer = new FeedbackContainer(GetComponentsInChildren<IFeedback>());
    }

    public void Hit(double damage, Vector2 position, ClickType type)
    {
        // 0 이하의 대미지는 무시한다.
        if (damage <= 0)
            return;

        // 클릭 정보를 만든다.
        ClickInfo clickInfo = new ClickInfo(damage, position, type);

        // 대미지만큼 골드를 번다.
        GameManager.Instance.AddGold(damage);

        // 피격 연출을 모두 재생한다.
        _feedbackContainer.PlayAll(clickInfo);
    }
}