using UnityEngine;

// 일정 간격마다 카피바라를 자동으로 때리는 오리 클래스
public class AutoClicker : MonoBehaviour
{
    [SerializeField] private float _interval = 1f;

    private Capybara _capybara;
    private float _elapsed;


    private void Awake()
    {
        _capybara = FindAnyObjectByType<Capybara>();
    }

    private void Update()
    {
        // 카피바라가 있을 때만 자동 공격을 진행한다
        if (_capybara == null)
            return;

        HandleAutoClick();
    }

    private void HandleAutoClick()
    {
        // 경과 시간을 누적한다
        _elapsed += Time.deltaTime;

        // 공격 간격이 지나지 않았으면 대기한다
        if (_elapsed < _interval)
            return;

        // 타이머를 초기화하고 카피바라를 공격한다
        _elapsed = 0f;

        // 클릭 정보를 만들어 카피바라에게 넘긴다
        ClickInfo clickInfo = new ClickInfo(UpgradeManager.Instance.AutoPower, _capybara.transform.position, ClickType.Auto);
        _capybara.Hit(clickInfo);
    }
}