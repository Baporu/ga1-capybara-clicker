using UnityEngine;

// 지정한 위치에 인스턴스를 만들어 돌려주는 팩토리 인터페이스
public interface IFactory<T>
{
    T Create(Vector3 position, Quaternion rotation);
}
