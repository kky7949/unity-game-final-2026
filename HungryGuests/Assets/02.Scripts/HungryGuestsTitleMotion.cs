using UnityEngine;

/// <summary>메뉴는 고정하고 타이틀 배경의 카메라와 간판만 천천히 움직인다.</summary>
public sealed class HungryGuestsTitleMotion : MonoBehaviour
{
    [SerializeField] private Transform hangingSign;
    private Vector3 cameraRest;
    private Quaternion signRest;
    private Camera view;
    private float baseSize;

    private void Awake()
    {
        cameraRest = transform.localPosition;
        signRest = hangingSign.localRotation;
        view = GetComponent<Camera>();
        baseSize = view.orthographicSize;
    }

    private void LateUpdate()
    {
        float phase = Time.unscaledTime * .28f;
        transform.localPosition = cameraRest + new Vector3(Mathf.Sin(phase) * .19f, Mathf.Sin(phase * .7f) * .045f, 0f);
        hangingSign.localRotation = signRest * Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 3f) * 1.4f);
        // 16:9보다 좁은 창에서는 가로 구도가 잘리지 않도록 카메라를 줌아웃한다.
        view.orthographicSize = baseSize * Mathf.Max(1f, (16f / 9f) / view.aspect);
    }
}
