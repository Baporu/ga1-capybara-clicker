using System;
using System.Collections;
using UnityEngine;

// 풀에서 나온 오브젝트에 붙어 풀로 반납하는 일과 재사용 초기화를 맡는 클래스
public class PooledObject : MonoBehaviour
{
    private Action _release;
    private ParticleSystem[] _particles;


    public void Initialize(Action release)
    {
        // 반납 동작을 보관하고 자식 파티클을 한 번만 찾아 둔다.
        _release = release;
        _particles = GetComponentsInChildren<ParticleSystem>(true);

        // 재생이 끝나도 스스로 꺼지거나 파괴되지 않게 한다. (수명은 풀의 반납이 정한다)
        foreach (ParticleSystem particle in _particles)
        {
            ParticleSystem.MainModule main = particle.main;
            main.stopAction = ParticleSystemStopAction.None;
        }
    }

    public void Restart()
    {
        // 재사용될 때 꺼져 있던 자식을 다시 켜고, 남은 파티클을 지운 뒤 처음부터 재생한다.
        foreach (ParticleSystem particle in _particles)
        {
            particle.gameObject.SetActive(true);
            particle.Clear(false);
            particle.Play(false);
        }
    }

    public void Release()
    {
        // 이미 반납되어 비활성이면 중복 반납하지 않는다.
        if (!gameObject.activeSelf)
        {
            return;
        }

        // 풀로 돌려보낸다.
        _release?.Invoke();
    }

    public void ReleaseAfter(float delay)
    {
        // 일정 시간이 지난 뒤 반납하도록 예약한다.
        StartCoroutine(ReleaseRoutine(delay));
    }

    private IEnumerator ReleaseRoutine(float delay)
    {
        // 기다린 뒤 반납한다.
        yield return new WaitForSeconds(delay);
        Release();
    }
}
