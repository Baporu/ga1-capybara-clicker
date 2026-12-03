using UnityEngine;

// 클릭할 때마다 지정한 VFX 프리팹을 피격 위치에 생성해 재생하고 일정 시간 뒤 제거하는 연출 클래스
public class EffectFeedback : MonoBehaviour, IFeedback
{
    [Header("참조")]
    [SerializeField] private GameObject _effectPrefab;

    [Header("재생")]
    [SerializeField] private float _lifetime = 2f;
    [SerializeField] private Vector2 _positionOffset = Vector2.zero;


    private void Awake()
    {
        // 프리팹이 비어 있으면 어떤 칸이 비었는지 알린다.
        if (_effectPrefab == null)
        {
            Debug.LogError($"{name}의 EffectFeedback: _effectPrefab 칸이 비어 있습니다.");
        }
    }

    public void Play(ClickInfo clickInfo)
    {
        // 프리팹이 없으면 재생하지 않는다. (Awake에서 오류를 이미 알렸다)
        if (_effectPrefab == null)
        {
            return;
        }

        // 피격 위치에 오프셋을 더한 생성 위치를 정한다. (z는 프리팹 값을 유지한다)
        Vector3 spawnPosition = _effectPrefab.transform.position;
        spawnPosition.x = clickInfo.HitPosition.x + _positionOffset.x;
        spawnPosition.y = clickInfo.HitPosition.y + _positionOffset.y;

        // VFX를 생성한다. (생성 즉시 파티클은 자동 재생된다)
        GameObject effect = Instantiate(_effectPrefab, spawnPosition, Quaternion.identity);

        // 재생이 끝날 시간이 지나면 제거한다.
        Destroy(effect, _lifetime);
    }
}
