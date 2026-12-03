using DG.Tweening;
using TMPro;
using UnityEngine;

// 대미지 숫자 프리팹에 붙어 튀어나오고 떠오르며 흐려진 뒤 스스로 사라지는 클래스
public class DamageFloater : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private TMP_Text _text;

    [Header("손 클릭 (Manual)")]
    [SerializeField] private Color _manualColor = Color.white;
    [SerializeField] private float _manualScale = 1f;

    [Header("오리 공격 (Auto)")]
    [SerializeField] private Color _autoColor = new Color(0.53f, 0.81f, 0.98f);
    [SerializeField] private float _autoScale = 0.85f;

    [Header("튀어나오기 (Ease.OutBack)")]
    [SerializeField] private float _popStartScale = 0.3f;
    [SerializeField] private float _popDuration = 0.2f;

    [Header("떠오르기")]
    [SerializeField] private float _riseDistance = 1f;
    [SerializeField] private float _riseDuration = 0.8f;

    [Header("흐려지기")]
    [SerializeField] private float _fadeDelay = 0.4f;

    private PooledObject _pooled;


    private void Awake()
    {
        // 텍스트 칸이 비어 있으면 어떤 칸이 비었는지 알린다.
        if (_text == null)
        {
            Debug.LogError($"{name}의 DamageFloater: _text 칸이 비어 있습니다. 자식 DamageText를 연결하세요.");
        }
    }

    public void Show(ClickInfo clickInfo)
    {
        // 텍스트가 없으면 보여줄 수 없으니 끝낸다.
        if (_text == null)
        {
            Finish();
            return;
        }

        // 클릭 종류에 따라 색과 목표 크기를 정한다.
        bool isManual = clickInfo.ClickType == ClickType.Manual;
        Color color = isManual ? _manualColor : _autoColor;
        float targetScale = isManual ? _manualScale : _autoScale;

        // 피격 위치에 놓고 대미지 숫자를 적는다.
        transform.position = clickInfo.HitPosition;
        _text.text = "+" + clickInfo.Damage.ToFormattedString();
        _text.color = color;
        transform.localScale = Vector3.one * (targetScale * _popStartScale);

        // 튀어나오기, 떠오르기, 흐려지기를 하나의 Sequence로 만든다. 오브젝트가 꺼지거나 사라지면 함께 끊긴다.
        Sequence sequence = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);

        // 0.3배에서 목표 크기로 튀어나온다.
        sequence.Insert(0f, transform.DOScale(targetScale, _popDuration).SetEase(Ease.OutBack));

        // 위로 떠오른다.
        sequence.Insert(0f, transform.DOMoveY(transform.position.y + _riseDistance, _riseDuration));

        // 일정 시간이 지난 뒤부터 끝까지 흐려진다.
        float fadeDuration = Mathf.Max(0.01f, _riseDuration - _fadeDelay);
        sequence.Insert(_fadeDelay, DOTween.ToAlpha(() => _text.color, c => _text.color = c, 0f, fadeDuration));

        // 끝나면 풀로 돌려보낸다.
        sequence.OnComplete(Finish);
    }

    private void Finish()
    {
        // 풀에서 나온 오브젝트면 반납하고, 아니면 제거한다.
        if (_pooled == null)
        {
            TryGetComponent(out _pooled);
        }

        if (_pooled != null)
        {
            _pooled.Release();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
