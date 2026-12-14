using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// AramDataManager가 읽은 증강을 스크롤 목록(프리즘 → 골드 → 실버 순)으로 미리 다 만들어 두고, 등급 드롭다운에 맞춰 켜고 끄는 클래스
public class UI_AugmentList : MonoBehaviour
{
    private const string AllLabel = "전체";

    [SerializeField] private AramDataManager _manager;
    [SerializeField] private UI_AugmentItem _itemPrefab;
    [SerializeField] private RectTransform _content;
    [SerializeField] private ScrollRect _scrollRect;
    [SerializeField] private TMP_Dropdown _rarityDropdown;

    // 티어 줄에 올린 증강을 전부 풀로 내리는 버튼
    [SerializeField] private Button _resetButton;

    // 드래그 중인 타일을 올려 둘 맨 위 층
    [SerializeField] private RectTransform _dragLayer;

    // 처음 보여줄 등급
    [SerializeField] private AugmentRarity _defaultRarity = AugmentRarity.Silver;

    // 아이콘을 동시에 몇 개까지 받을지
    [SerializeField] private int _iconConcurrency = 8;

    private readonly List<UI_AugmentItem> _items = new List<UI_AugmentItem>();
    private readonly List<AugmentRarity?> _options = new List<AugmentRarity?>();
    private readonly List<UI_AugmentItem> _iconQueue = new List<UI_AugmentItem>();
    private AugmentRarity? _currentFilter;
    private int _nextIconIndex;

    // 증강 타일을 눌렀을 때 발생한다. (설명 텍스트가 이 이벤트를 받아 갱신한다)
    public event Action<AugmentTooltipEntry> OnAugmentSelected;


    private void Start()
    {
        // 이벤트를 구독하고, 이미 데이터가 읽혀 있으면 바로 만든다.
        _manager.OnAugmentsLoaded += OnAugmentsLoaded;
        if (_resetButton != null)
        {
            _resetButton.onClick.AddListener(ResetTiers);
        }

        if (_manager.Augments.Count > 0)
        {
            OnAugmentsLoaded();
        }
    }

    private void OnDestroy()
    {
        // 구독과 리스너를 해제한다.
        if (_manager != null)
        {
            _manager.OnAugmentsLoaded -= OnAugmentsLoaded;
        }

        if (_rarityDropdown != null)
        {
            _rarityDropdown.onValueChanged.RemoveListener(OnDropdownChanged);
        }

        if (_resetButton != null)
        {
            _resetButton.onClick.RemoveListener(ResetTiers);
        }
    }

    private void OnAugmentsLoaded()
    {
        // 목록을 새로 만든다.
        StopAllCoroutines();
        StartCoroutine(Build());
    }

    private IEnumerator Build()
    {
        // 1. 기존 목록을 비운다.
        foreach (UI_AugmentItem item in _items)
        {
            Destroy(item.gameObject);
        }

        _items.Clear();

        // 2. 증강을 전부 만든다. (이후에는 만들거나 지우지 않고 켜고 끄기만 한다)
        IReadOnlyList<AugmentTooltipEntry> augments = _manager.Augments;
        foreach (AugmentTooltipEntry entry in augments)
        {
            UI_AugmentItem item = Instantiate(_itemPrefab, _content);
            item.Setup(entry, _dragLayer);
            item.OnSelected += HandleItemSelected;
            item.OnDragEnded += HandleItemDragEnded;
            _items.Add(item);
            if (item.Rarity == AugmentRarity.Unknown)
            {
                Debug.LogWarning($"등급을 알 수 없는 증강입니다: {item.Entry.augmentNameId}({item.Entry.rarity})");
            }
        }

        // 3. 프리즘 → 골드 → 실버 순(같은 등급은 기존 순서)으로 정렬해 풀에 늘어놓는다.
        List<UI_AugmentItem> sorted = _items.OrderByDescending(item => (int)item.Rarity).ToList();
        _items.Clear();
        _items.AddRange(sorted);
        RelayoutPool();

        // 4. 켠 채로 한 프레임 기다려 글자와 레이아웃을 미리 계산해 둔다. (첫 전환 때 렉이 나지 않게)
        yield return null;
        Canvas.ForceUpdateCanvases();

        // 5. 드롭다운 옵션을 만들고 기본 등급을 고른다.
        int defaultIndex = BuildDropdown();

        // 6. 기본 필터에 맞는 타일만 켠다.
        ShowFilter(_options[defaultIndex]);

        // 7. 보이는 등급의 아이콘부터 받도록 순서를 정하고 일꾼 코루틴을 띄운다.
        BuildIconQueue(_defaultRarity);
        _nextIconIndex = 0;
        int workerCount = Mathf.Max(1, _iconConcurrency);
        for (int i = 0; i < workerCount; i++)
        {
            StartCoroutine(IconWorker());
        }
    }

    private int BuildDropdown()
    {
        // 1. 맨 앞에 "전체"를 두고, enum 값에서 Unknown을 뺀 등급을 이어서 옵션을 만든다.
        _options.Clear();
        List<string> labels = new List<string>();
        _options.Add(null);
        labels.Add(AllLabel);
        foreach (AugmentRarity rarity in Enum.GetValues(typeof(AugmentRarity)))
        {
            if (rarity == AugmentRarity.Unknown)
            {
                continue;
            }

            _options.Add(rarity);
            labels.Add(rarity.ToKoreanName());
        }

        _rarityDropdown.ClearOptions();
        _rarityDropdown.AddOptions(labels);

        // 2. 기본 등급의 위치를 골라 알림 없이 표시한다.
        int defaultIndex = _options.IndexOf(_defaultRarity);
        if (defaultIndex < 0)
        {
            defaultIndex = 0;
        }

        _rarityDropdown.SetValueWithoutNotify(defaultIndex);
        _rarityDropdown.RefreshShownValue();

        // 3. 값이 바뀔 때 등급을 전환하도록 연결한다.
        _rarityDropdown.onValueChanged.RemoveListener(OnDropdownChanged);
        _rarityDropdown.onValueChanged.AddListener(OnDropdownChanged);
        return defaultIndex;
    }

    private void OnDropdownChanged(int index)
    {
        // 드롭다운에서 고른 위치를 등급으로 바꿔 전환한다.
        if (index < 0 || index >= _options.Count)
        {
            return;
        }

        ShowFilter(_options[index]);
    }

    private void HandleItemSelected(UI_AugmentItem item)
    {
        // 눌린 증강을 알린다.
        OnAugmentSelected?.Invoke(item.Entry);
    }

    private void HandleItemDragEnded(UI_AugmentItem item)
    {
        // 풀에 놓인 타일은 정렬된 제자리로 돌려놓고, 지금 필터에 맞게 보이거나 숨긴다. (티어 줄에 있는 타일은 그대로 둔다)
        if (!item.InPool)
        {
            return;
        }

        RelayoutPool();
        ApplyVisibility();
    }

    private void ResetTiers()
    {
        // 1. 티어 줄에 올라가 있는 타일을 전부 풀로 되돌린다.
        foreach (UI_AugmentItem item in _items)
        {
            if (!item.InPool)
            {
                item.PlaceInto(_content, 0, true);
            }
        }

        // 2. 정렬된 순서로 다시 늘어놓고 지금 필터에 맞게 보이거나 숨긴다.
        RelayoutPool();
        ApplyVisibility();
    }

    private void RelayoutPool()
    {
        // 풀에 있는 타일을 정렬된 순서(프리즘 → 골드 → 실버)대로 형제 순서에 다시 매긴다.
        int index = 0;
        foreach (UI_AugmentItem item in _items)
        {
            if (!item.InPool)
            {
                continue;
            }

            item.transform.SetSiblingIndex(index);
            index++;
        }
    }

    private void ApplyVisibility()
    {
        // 풀에 있는 타일만 지금 필터에 맞으면 켜고 아니면 끈다. (티어 줄에 올린 타일은 건드리지 않는다)
        foreach (UI_AugmentItem item in _items)
        {
            if (!item.InPool)
            {
                continue;
            }

            bool visible = !_currentFilter.HasValue || item.Rarity == _currentFilter.Value;
            if (item.gameObject.activeSelf != visible)
            {
                item.gameObject.SetActive(visible);
            }
        }
    }

    private void ShowFilter(AugmentRarity? filter)
    {
        // 1. 필터를 바꾸고 풀 타일을 켜고 끈다. (null이면 전체)
        _currentFilter = filter;
        ApplyVisibility();

        // 2. 스크롤을 맨 위로 되돌린다.
        _scrollRect.StopMovement();
        _scrollRect.verticalNormalizedPosition = 1f;
    }

    private void BuildIconQueue(AugmentRarity firstRarity)
    {
        // 지금 보이는 등급의 아이콘을 먼저, 나머지를 뒤에 받도록 줄을 세운다.
        _iconQueue.Clear();
        foreach (UI_AugmentItem item in _items)
        {
            if (item.Rarity == firstRarity)
            {
                _iconQueue.Add(item);
            }
        }

        foreach (UI_AugmentItem item in _items)
        {
            if (item.Rarity != firstRarity)
            {
                _iconQueue.Add(item);
            }
        }
    }

    private IEnumerator IconWorker()
    {
        // 남은 항목이 없을 때까지 다음 항목의 아이콘을 하나씩 받는다.
        while (_nextIconIndex < _iconQueue.Count)
        {
            UI_AugmentItem item = _iconQueue[_nextIconIndex];
            _nextIconIndex++;
            yield return _manager.LoadIcon(item.Entry, item.SetIcon);
        }
    }
}
