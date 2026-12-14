using UnityEngine;
using UnityEngine.EventSystems;

// 증강 타일을 놓을 수 있는 칸(티어 줄 또는 아래 풀). 놓인 위치에 맞춰 순서를 정해 넣는다.
public class UI_AugmentDropZone : MonoBehaviour, IDropHandler
{
    // 타일이 붙을 부모 (격자 레이아웃이 있는 오브젝트)
    [SerializeField] private RectTransform _content;

    // 아래 풀인지 (티어 줄이면 false)
    [SerializeField] private bool _isPool;


    public void OnDrop(PointerEventData eventData)
    {
        // 1. 끌고 온 오브젝트가 증강 타일인지 확인한다.
        GameObject dragged = eventData.pointerDrag;
        if (dragged == null)
        {
            return;
        }

        UI_AugmentItem item = dragged.GetComponent<UI_AugmentItem>();
        if (item == null)
        {
            return;
        }

        // 2. 놓인 위치로 끼워 넣을 순서를 정해 옮긴다.
        int index = GetInsertIndex(eventData);
        item.PlaceInto(_content, index, _isPool);
    }

    private int GetInsertIndex(PointerEventData eventData)
    {
        // 1. 기본은 맨 뒤에 넣는다. (칸이 비어 있으면 0번)
        int insertIndex = _content.childCount;
        float bestDistance = float.MaxValue;

        // 2. 보이는 타일 중 포인터와 가장 가까운 타일을 찾는다.
        for (int i = 0; i < _content.childCount; i++)
        {
            Transform child = _content.GetChild(i);
            if (!child.gameObject.activeSelf)
            {
                continue;
            }

            Vector2 center = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, child.position);
            float distance = (center - eventData.position).sqrMagnitude;
            if (distance >= bestDistance)
            {
                continue;
            }

            // 3. 포인터가 그 타일의 오른쪽이면 뒤에, 왼쪽이면 앞에 넣는다.
            bestDistance = distance;
            insertIndex = eventData.position.x > center.x ? i + 1 : i;
        }

        return insertIndex;
    }
}
