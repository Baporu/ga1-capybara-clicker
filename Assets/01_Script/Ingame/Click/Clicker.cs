using UnityEngine;
using UnityEngine.InputSystem;

// 클릭을 하면 카피바라를 때리는 클리커
public class Clicker : MonoBehaviour
{
    private void Update()
    {
        // 클릭 처리
        HandleClick();
    }

    // 누른 위치에 카피바라가 있으면 때린다
    private void HandleClick()
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || pointer.press.wasPressedThisFrame == false)
            return;

        // 스크린 좌표계를 월드 좌표계로
        Vector2 screenPosition = pointer.position.ReadValue();
        Vector2 worldPosition = Camera.main.ScreenToWorldPoint(screenPosition);

        // 콜라이더 감지
        Collider2D hitCollider = Physics2D.OverlapPoint(worldPosition);

        if (hitCollider == null)
            return;

        if (hitCollider.TryGetComponent(out Capybara capybara))
        {
            // 클릭 정보를 만들어 카피바라에게 넘긴다
            ClickInfo clickInfo = new ClickInfo(UpgradeManager.Instance.ClickPower, worldPosition, ClickType.Manual);
            capybara.Hit(clickInfo);
        }
    }
}
