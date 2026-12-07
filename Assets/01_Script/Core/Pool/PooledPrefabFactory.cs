using UnityEngine;
using UnityEngine.Pool;

// 프리팹 하나를 풀에서 꺼내 쓰도록 만들어 주는 팩토리 (풀에 없으면 새로 생성한다)
public class PooledPrefabFactory<T> : IFactory<T> where T : Component
{
    private readonly T _prefab;
    private readonly Transform _parent;
    private readonly float _autoReleaseTime;
    private readonly ObjectPool<T> _pool;


    public PooledPrefabFactory(T prefab, Transform parent, int defaultCapacity, int maxSize, float autoReleaseTime = 0f)
    {
        // 생성에 필요한 값을 보관하고 풀을 만든다.
        _prefab = prefab;
        _parent = parent;
        _autoReleaseTime = autoReleaseTime;
        _pool = new ObjectPool<T>(
            OnCreate,
            null,
            OnRelease,
            OnDestroyInstance,
            true,
            defaultCapacity,
            maxSize);
    }

    public T Create(Vector3 position, Quaternion rotation)
    {
        // 풀에서 꺼내 위치를 잡은 뒤 활성화한다. (위치를 잡기 전에 보이지 않도록)
        T instance = _pool.Get();
        instance.transform.SetPositionAndRotation(position, rotation);
        instance.gameObject.SetActive(true);

        // 재사용 초기화를 하고, 자동 반납 시간이 있으면 예약한다.
        PooledObject pooled = instance.GetComponent<PooledObject>();
        pooled.Restart();
        if (_autoReleaseTime > 0f)
        {
            pooled.ReleaseAfter(_autoReleaseTime);
        }

        return instance;
    }

    private T OnCreate()
    {
        // 프리팹을 생성하고 비활성으로 둔 뒤 반납 동작을 가진 PooledObject를 붙인다.
        T instance = Object.Instantiate(_prefab, _parent);
        instance.gameObject.SetActive(false);
        PooledObject pooled = instance.gameObject.AddComponent<PooledObject>();
        pooled.Initialize(() => _pool.Release(instance));
        return instance;
    }

    private void OnRelease(T instance)
    {
        // 반납된 인스턴스는 비활성화한다.
        instance.gameObject.SetActive(false);
    }

    private void OnDestroyInstance(T instance)
    {
        // 씬 정리로 이미 파괴된 인스턴스면 건너뛴다. (플레이 종료 시 풀 Clear 대응)
        if (instance == null)
        {
            return;
        }

        // 풀이 넘치면 인스턴스를 제거한다.
        Object.Destroy(instance.gameObject);
    }
}
