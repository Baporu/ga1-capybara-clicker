using DG.Tweening;
using UnityEngine;

// 클릭을 하면 카피바라가 맞게 하고 싶다.
// 맞은 대미지를 골드로 바꿔 GameManager에 전달하는 카피바라 클래스
public class Capybara : MonoBehaviour
{
    [Header("그림")]
    [SerializeField] private Transform _visual;

    [Header("움찔 (DOPunchScale)")]
    [SerializeField] private float _punchScale = 0.2f;
    [SerializeField] private float _punchDuration = 0.15f;
    [SerializeField] private int _punchVibrato = 5;
    [SerializeField] private float _punchElasticity = 0.5f;

    private Vector3 _originalScale = Vector3.one;

    public void Hit(double damage)
    {
        // 0 이하의 대미지는 무시한다.
        if (damage <= 0)
            return;

        // 대미지만큼 골드를 번다.
        GameManager.Instance.AddGold(damage);

        _visual.DOKill();
        _visual.localScale = _originalScale;
        _visual.DOPunchScale(_originalScale * _punchScale, _punchDuration, _punchVibrato, _punchElasticity);
    }
}