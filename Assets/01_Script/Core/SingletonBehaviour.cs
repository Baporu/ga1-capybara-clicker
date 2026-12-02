using UnityEngine;

// MonoBehaviour 싱글톤의 공통 구조를 제공하는 제네릭 베이스 클래스
public abstract class SingletonBehaviour<T> : MonoBehaviour where T : SingletonBehaviour<T>
{
    private static T _instance;
    public static T Instance => _instance;


    protected virtual void Awake()
    {
        // 이미 다른 인스턴스가 있으면 중복된 오브젝트를 제거한다
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // 자신을 싱글톤 인스턴스로 등록한다
        _instance = (T)this;
    }
}
