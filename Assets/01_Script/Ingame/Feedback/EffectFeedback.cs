using UnityEngine;

// 클릭할 때마다 지정한 VFX 프리팹을 피격 위치에 생성해 재생하고 일정 시간 뒤 제거하는 연출 클래스
public class EffectFeedback : MonoBehaviour, IFeedback
{
    [Header("참조")]
    [SerializeField] private GameObject _effectPrefab;

    [Header("재생")]
    [SerializeField] private float _lifetime = 2f;
    [SerializeField] private Vector2 _positionOffset = Vector2.zero;

    [Header("풀")]
    [SerializeField] private int _poolCapacity = 10;
    [SerializeField] private int _poolMaxSize = 30;

    private IFactory<Transform> _factory;


    private void Awake()
    {
        // 프리팹이 비어 있으면 어떤 칸이 비었는지 알린다.
        if (_effectPrefab == null)
        {
            Debug.LogError($"{name}의 EffectFeedback: _effectPrefab 칸이 비어 있습니다.");
            return;
        }

        // 재생 시간이 지나면 스스로 반납되는 VFX 팩토리를 만든다. (이 오브젝트의 크기 연출에 휩쓸리지 않도록 부모는 두지 않는다)
        _factory = new PooledPrefabFactory<Transform>(_effectPrefab.transform, null, _poolCapacity, _poolMaxSize, _lifetime);
    }

    public void Play(ClickInfo clickInfo)
    {
        // 프리팹이 없으면 재생하지 않는다. (Awake에서 오류를 이미 알렸다)
        if (_factory == null)
        {
            return;
        }

        // 피격 위치에 오프셋을 더한 생성 위치를 정한다. (z는 프리팹 값을 유지한다)
        Vector3 spawnPosition = _effectPrefab.transform.position;
        spawnPosition.x = clickInfo.HitPosition.x + _positionOffset.x;
        spawnPosition.y = clickInfo.HitPosition.y + _positionOffset.y;

        // 팩토리로 VFX를 받아 재생한다. (재생 시간이 지나면 팩토리가 풀로 반납한다)
        _factory.Create(spawnPosition, Quaternion.identity);
    }
}
