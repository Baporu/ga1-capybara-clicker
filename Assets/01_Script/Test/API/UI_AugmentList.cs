using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// AramDataManager가 읽은 증강을 스크롤 목록으로 만들고, 아이콘이 받아지는 대로 채우는 클래스
public class UI_AugmentList : MonoBehaviour
{
    [SerializeField] private AramDataManager _manager;
    [SerializeField] private UI_AugmentItem _itemPrefab;
    [SerializeField] private RectTransform _content;

    // 아이콘을 동시에 몇 개까지 받을지
    [SerializeField] private int _iconConcurrency = 8;

    private readonly List<UI_AugmentItem> _items = new List<UI_AugmentItem>();
    private int _nextIconIndex;


    private void Start()
    {
        // 이벤트를 구독하고, 이미 데이터가 읽혀 있으면 바로 그린다.
        _manager.OnAugmentsLoaded += Build;
        if (_manager.Augments.Count > 0)
        {
            Build();
        }
    }

    private void OnDestroy()
    {
        // 구독을 해제한다.
        if (_manager != null)
        {
            _manager.OnAugmentsLoaded -= Build;
        }
    }

    private void Build()
    {
        // 1. 기존 목록을 비운다.
        StopAllCoroutines();
        foreach (UI_AugmentItem item in _items)
        {
            Destroy(item.gameObject);
        }

        _items.Clear();

        // 2. 증강마다 항목을 만든다.
        IReadOnlyList<AugmentTooltipEntry> augments = _manager.Augments;
        foreach (AugmentTooltipEntry entry in augments)
        {
            UI_AugmentItem item = Instantiate(_itemPrefab, _content);
            item.Setup(entry);
            _items.Add(item);
        }

        // 3. 아이콘 받는 일꾼 코루틴을 여러 개 띄운다.
        _nextIconIndex = 0;
        int workerCount = Mathf.Max(1, _iconConcurrency);
        for (int i = 0; i < workerCount; i++)
        {
            StartCoroutine(IconWorker());
        }
    }

    private IEnumerator IconWorker()
    {
        // 남은 항목이 없을 때까지 다음 항목의 아이콘을 하나씩 받는다.
        while (_nextIconIndex < _items.Count)
        {
            int index = _nextIconIndex;
            _nextIconIndex++;
            UI_AugmentItem item = _items[index];
            AugmentTooltipEntry entry = _manager.Augments[index];
            yield return _manager.LoadIcon(entry, item.SetIcon);
        }
    }
}
