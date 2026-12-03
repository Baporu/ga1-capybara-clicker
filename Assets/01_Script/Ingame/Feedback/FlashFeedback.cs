using DG.Tweening;
using UnityEngine;

// 피격 시 스프라이트 색을 번쩍였다가 되돌리는 연출 클래스
public class FlashFeedback : MonoBehaviour, IFeedback
{
    [Header("번쩍임 (DOColor)")]
    [SerializeField] private Color _flashColor = Color.red;
    [SerializeField] private float _flashDuration = 0.2f;

    private SpriteRenderer _spriteRenderer;
    private Color _originalColor;


    private void Awake()
    {
        // SpriteRenderer를 찾는다.
        _spriteRenderer = transform.GetComponent<SpriteRenderer>();

        // 원래 색을 저장한다.
        _originalColor = _spriteRenderer.color;
    }

    public void Play(ClickInfo clickInfo)
    {
        // 이전의 DOTween을 끊는다.
        _spriteRenderer.DOKill();

        // 번쩍임 색으로 바꾼 뒤 원래 색으로 되돌린다.
        _spriteRenderer.color = _flashColor;
        _spriteRenderer.DOColor(_originalColor, _flashDuration);
    }
}