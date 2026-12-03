using UnityEngine;

// 클릭할 때마다 DamageFloater 프리팹을 생성해 대미지 숫자를 보여주는 연출 클래스
public class DamageFloaterFeedback : MonoBehaviour, IFeedback
{
    [Header("참조")]
    [SerializeField] private DamageFloater _floaterPrefab;

    [Header("랜덤 오프셋 (같은 곳에 겹쳐 뜨지 않도록)")]
    [SerializeField] private float _randomOffsetX = 0.3f;
    [SerializeField] private float _randomOffsetY = 0.15f;


    private void Awake()
    {
        // 프리팹이 비어 있으면 어떤 칸이 비었는지 알린다.
        if (_floaterPrefab == null)
        {
            Debug.LogError($"{name}의 DamageFloaterFeedback: _floaterPrefab 칸이 비어 있습니다.");
        }
    }

    public void Play(ClickInfo clickInfo)
    {
        // 프리팹이 없으면 재생하지 않는다. (Awake에서 오류를 이미 알렸다)
        if (_floaterPrefab == null)
        {
            return;
        }

        // 피격 위치에 랜덤 오프셋을 더한 클릭 정보를 만든다.
        Vector2 offset = new Vector2(
            Random.Range(-_randomOffsetX, _randomOffsetX),
            Random.Range(-_randomOffsetY, _randomOffsetY));
        ClickInfo shiftedInfo = new ClickInfo(clickInfo.Damage, clickInfo.HitPosition + offset, clickInfo.ClickType);

        // 프리팹을 생성하고 대미지 숫자를 보여준다.
        DamageFloater floater = Instantiate(_floaterPrefab);
        floater.Show(shiftedInfo);
    }
}
