using DG.Tweening;
using UnityEngine;

public class FlashFeedback : MonoBehaviour, IFeedback
{
    [Header("번쩍임 (DOColor)")]
    [SerializeField] private Color _flashColor = Color.red;
    [SerializeField] private float _flashDuration = 0.2f;

    private SpriteRenderer _spriteRenderer;
    private Color _originalColor;


    private void Awake()
    {
        // SpriteRenderer를 찾고 원래 스케일을 저장한다.
        _spriteRenderer = transform.GetComponent<SpriteRenderer>();

        // 원래 색을 저장한다.
        _originalColor = _spriteRenderer.color;
    }

    public void Play()
    {
        _spriteRenderer.DOKill();

        _spriteRenderer.color = _flashColor;
        _spriteRenderer.DOColor(_originalColor, _flashDuration);
    }
}