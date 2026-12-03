using UnityEngine;

// 피격 시 피치를 무작위로 바꿔 효과음을 재생하는 연출 클래스
[RequireComponent(typeof(AudioSource))]
public class SoundFeedback : MonoBehaviour, IFeedback
{
    [Header("피치 범위")]
    [SerializeField] private float _minPitch = 0.9f;
    [SerializeField] private float _maxPitch = 1.1f;

    private AudioSource _audioSource;


    private void Awake()
    {
        // AudioSource를 찾는다.
        _audioSource = GetComponent<AudioSource>();
    }

    public void Play(ClickInfo clickInfo)
    {
        // 피치를 무작위로 정한다.
        _audioSource.pitch = Random.Range(_minPitch, _maxPitch);
        // 효과음을 재생한다.
        _audioSource.PlayOneShot(_audioSource.clip);
    }
}