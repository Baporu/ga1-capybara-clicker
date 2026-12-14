using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 티어리스트에 올릴 수 있는 증강 타일. 아이콘과 이름만 보여주고, 누르기와 드래그 입력을 이벤트로 알린다.
public class UI_AugmentItem : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float DragAlpha = 0.8f;

    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private CanvasGroup _canvasGroup;

    private RectTransform _dragLayer;
    private Transform _originParent;
    private int _originSiblingIndex;
    private bool _originInPool;

    // 이 타일이 보여주는 증강 데이터
    public AugmentTooltipEntry Entry { get; private set; }

    // 이 타일이 보여주는 증강의 등급
    public AugmentRarity Rarity { get; private set; }

    // 지금 아래쪽 풀에 있는지 (티어 줄에 올라가 있으면 false)
    public bool InPool { get; private set; } = true;

    // 타일을 눌렀을 때(클릭·드래그 시작 모두) 발생한다.
    public event Action<UI_AugmentItem> OnSelected;

    // 드래그가 끝나 자리가 정해졌을 때 발생한다.
    public event Action<UI_AugmentItem> OnDragEnded;


    public void Setup(AugmentTooltipEntry entry, RectTransform dragLayer)
    {
        // 1. 데이터와 등급을 보관한다.
        Entry = entry;
        Rarity = entry.rarity.ToAugmentRarity();
        _dragLayer = dragLayer;

        // 2. 이름을 넣고 아이콘은 받을 때까지 숨긴다.
        _nameText.text = entry.nameKo;
        _icon.enabled = false;
    }

    public void SetIcon(Sprite sprite)
    {
        // 받은 아이콘을 넣고 보이게 한다.
        _icon.sprite = sprite;
        _icon.enabled = true;
    }

    public void PlaceInto(Transform parent, int siblingIndex, bool inPool)
    {
        // 놓을 칸의 자식으로 옮기고 순서와 풀 여부를 정한다.
        transform.SetParent(parent, false);
        transform.SetSiblingIndex(siblingIndex);
        InPool = inPool;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // 눌렀다고 알린다.
        OnSelected?.Invoke(this);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // 1. 돌아갈 자리를 기억한다.
        _originParent = transform.parent;
        _originSiblingIndex = transform.GetSiblingIndex();
        _originInPool = InPool;

        // 2. 맨 위 드래그 층으로 올려 포인터를 따라가게 하고, 아래 칸이 드롭을 받도록 레이캐스트를 막지 않는다.
        transform.SetParent(_dragLayer, true);
        transform.SetAsLastSibling();
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.alpha = DragAlpha;
        MoveToPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        // 포인터를 따라 움직인다.
        MoveToPointer(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // 1. 드래그 표시를 되돌린다.
        _canvasGroup.blocksRaycasts = true;
        _canvasGroup.alpha = 1f;

        // 2. 어느 칸에도 놓이지 않았으면 원래 자리로 돌아간다.
        if (transform.parent == _dragLayer)
        {
            PlaceInto(_originParent, _originSiblingIndex, _originInPool);
        }

        // 3. 자리가 정해졌다고 알린다.
        OnDragEnded?.Invoke(this);
    }

    private void MoveToPointer(PointerEventData eventData)
    {
        // 화면 좌표를 드래그 층의 월드 좌표로 바꿔 위치를 옮긴다.
        RectTransformUtility.ScreenPointToWorldPointInRectangle(_dragLayer, eventData.position, eventData.pressEventCamera, out Vector3 worldPosition);
        transform.position = worldPosition;
    }
}
