using DG.Tweening;
using UnityEngine;

// 손으로 누를 때만 카메라를 흔드는 연출 클래스
public class CameraShakeFeedback : MonoBehaviour, IFeedback
{
    [Header("참조")]
    [SerializeField] private Camera _camera;

    [Header("흔들기 (DOShakePosition)")]
    [SerializeField] private float _shakeDuration = 0.15f;
    [SerializeField] private float _shakeStrength = 0.12f;
    [SerializeField] private int _shakeVibrato = 10;

    private Transform _cameraTransform;
    private Vector3 _originalPosition;


    private void Awake()
    {
        // 비어 있으면 메인 카메라를 찾는다.
        if (_camera == null)
        {
            _camera = Camera.main;
        }

        // 카메라가 없으면 어떤 칸이 비었는지 알린다.
        if (_camera == null)
        {
            Debug.LogError($"{name}의 CameraShakeFeedback: _camera 칸이 비어 있고 메인 카메라도 없습니다.");
            return;
        }

        // 카메라 Transform과 원래 위치를 기억해둔다.
        _cameraTransform = _camera.transform;
        _originalPosition = _cameraTransform.localPosition;
    }

    public void Play(ClickInfo clickInfo)
    {
        // 손으로 누른 경우에만 흔든다.
        if (clickInfo.ClickType != ClickType.Manual)
        {
            return;
        }

        // 카메라를 못 찾았으면 재생하지 않는다. (Awake에서 오류를 이미 알렸다)
        if (_cameraTransform == null)
        {
            return;
        }

        // 이전의 DOTween을 끊고 원래 위치로 되돌린다.
        _cameraTransform.DOKill();
        _cameraTransform.localPosition = _originalPosition;

        // 흔든 뒤 원래 위치로 돌아온다.
        _cameraTransform.DOShakePosition(_shakeDuration, _shakeStrength, _shakeVibrato)
            .OnComplete(() => _cameraTransform.localPosition = _originalPosition);
    }
}
