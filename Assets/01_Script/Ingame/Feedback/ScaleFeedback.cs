using DG.Tweening;
using UnityEngine;

public class ScaleFeedback : MonoBehaviour, IFeedback
{
    [Header("움찔 (DOPunchScale)")]
    [SerializeField] private float _punchScale = 0.2f;
    [SerializeField] private float _punchDuration = 0.15f;
    [SerializeField] private int _punchVibrato = 5;
    [SerializeField] private float _punchElasticity = 0.5f;

    private Vector3 _originalScale;


    private void Awake()
    {
        // 원래 크기를 기억해둔다.
        _originalScale = transform.localScale;
    }

    public void Play()
    {
        // 이전의 DOTween을 끊는다. (StopCoroutine처럼)
        transform.DOKill();

        // 원래 크기로 초기화한 후 다시 튕긴다.
        transform.localScale = _originalScale;
        transform.DOPunchScale(_originalScale * _punchScale, _punchDuration, _punchVibrato, _punchElasticity);
    }
}