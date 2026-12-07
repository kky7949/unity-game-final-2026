using UnityEngine;

public sealed class HungryGuestsPlayerLook : MonoBehaviour
{
    public Transform body;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftLeg;
    public Transform rightLeg;

    private Vector3 previousPosition;
    private float phase;
    private float stride;

    private void OnEnable()
    {
        previousPosition = transform.position;
    }

    private void LateUpdate()
    {
        // 수평 이동 거리에 맞춰 걸음 주기를 진행하고, 순간이동은 보행으로 세지 않는다.
        Vector3 delta = transform.position - previousPosition;
        previousPosition = transform.position;
        delta.y = 0f;
        float distance = delta.magnitude;
        bool walking = distance > .001f && distance < 1f;
        if (walking)
            phase = Mathf.Repeat(phase + distance * 12f, Mathf.PI * 2f);

        // 출발하거나 멈출 때 팔다리 흔들림이 갑자기 바뀌지 않도록 크기를 보간한다.
        stride = Mathf.MoveTowards(stride, walking ? 1f : 0f, Time.deltaTime * 8f);
        float swing = Mathf.Sin(phase) * stride;
        leftArm.localRotation = Quaternion.Euler(24f * swing, 0f, 7f);
        rightArm.localRotation = Quaternion.Euler(-24f * swing, 0f, -7f);
        leftLeg.localRotation = Quaternion.Euler(-30f * swing, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(30f * swing, 0f, 0f);
        body.localPosition = Vector3.up * (Mathf.Abs(swing) * .055f);
    }
}
