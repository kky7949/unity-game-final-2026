using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class HungryGuestsCamera : MonoBehaviour
{
    public Transform player;
    public Transform doorway;
    public Transform outsideCenter;
    public Transform workView;
    public Transform streetView;
    public Transform revealFrom;
    public Transform revealTo;
    public Transform exitView;
    public Transform eastStreetView;
    public Renderer[] outdoorRenderers;
    public Renderer[] indoorStationLabels;
    public GameObject outdoorLighting;
    public HungryGuestsGame game;
    public GameObject storefront;
    public Transform doorHinge;
    public AudioSource doorSound;
    [SerializeField] private float outsideSize = 2.65f;
    [SerializeField] private float workViewSize = 4.50f;
    [SerializeField] private float streetViewSize = 2.45f;
    [SerializeField] private float transitionSpeed = 9f;

    private Camera view;
    private Vector3 insidePosition;
    private Vector3 outsidePosition;
    private Quaternion insideRotation;
    private float insideSize;
    private float doorAngle;
    private bool doorWasNear;
    private bool? exteriorVisible;
    public bool IsOutside { get { return IsBeyondDoor(player.position); } }
    // 씬에서 입구보다 월드 Z가 작은 쪽을 실외로 사용한다.
    internal bool IsBeyondDoor(Vector3 point) { return point.z < doorway.position.z; }
    public float StorefrontReveal
    {
        get
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(revealFrom.position.x, revealTo.position.x, player.position.x));
        }
    }

    private void Awake()
    {
        view = GetComponent<Camera>();
        insidePosition = transform.position;
        insideRotation = transform.rotation;
        insideSize = view.orthographicSize;
        // 실내 시선 각도를 유지하면서 화면 중심이 실외 기준점을 향하도록 카메라 위치를 구한다.
        float distance = (insidePosition.y - outsideCenter.position.y) / -transform.forward.y;
        outsidePosition = outsideCenter.position - transform.forward * distance;
    }

    internal void SnapToWorkView()
    {
        Vector3 position;
        Quaternion rotation;
        float size;
        WorkFraming(out position, out rotation, out size);
        transform.position = position;
        transform.rotation = rotation;
        view.orthographicSize = size;
        ShowExterior(true);
    }

    internal void SnapToCourtyard()
    {
        Vector3 position;
        Quaternion rotation;
        float size;
        ExitFraming(out position, out rotation, out size);
        transform.position = position;
        transform.rotation = rotation;
        view.orthographicSize = size;
        ShowExterior(true);
    }

    private void LateUpdate()
    {
        if (game.OpeningIntroPlaying)
            return;
        FollowPlayer();
        UpdateEntranceDoor();
    }

    private void FollowPlayer()
    {
        bool outside = IsOutside && !game.ChairBitePlaying;
        bool workArrival = game.ArrivingForWork && outside;
        // 프레임 간격이 달라져도 구도가 비슷한 속도로 목표에 가까워지게 한다.
        float blend = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);
        Vector3 position = outside ? outsidePosition : insidePosition;
        float size = outside ? outsideSize : insideSize;
        Quaternion rotation = insideRotation;
        if (workArrival)
            WorkFraming(out position, out rotation, out size);
        else if (outside && exitView != null)
            ExitFraming(out position, out rotation, out size);
        transform.position = Vector3.Lerp(transform.position, position, blend);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotation, blend);
        view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, blend);
        ShowExterior(outside);
    }

    private void UpdateEntranceDoor()
    {
        Vector3 distance = player.position - doorway.position;
        bool nearDoor = Mathf.Abs(distance.x) < 1.35f && Mathf.Abs(distance.z) < 1.50f;
        foreach (var guest in game.guests)
        {
            Vector3 offset = guest.transform.position - doorway.position;
            if (guest.HasEntered && Mathf.Abs(offset.x) < 1f && Mathf.Abs(offset.z) < .95f)
                nearDoor = true;
        }
        // 문 근처에 누군가 처음 들어온 프레임에만 여는 소리를 재생한다.
        if (nearDoor && !doorWasNear && doorSound != null)
            doorSound.Play();
        doorWasNear = nearDoor;
        doorAngle = Mathf.MoveTowards(doorAngle, nearDoor ? -93f : 0f, Time.deltaTime * 260f);
        doorHinge.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
    }

    internal void FrameOpeningShot(Vector3 position, Vector3 focus, float size)
    {
        ShowExterior(true);
        transform.position = position;
        transform.rotation = Quaternion.LookRotation(focus - position);
        view.orthographicSize = size;
    }

    private void ShowExterior(bool visible)
    {
        if (exteriorVisible == visible)
            return;
        exteriorVisible = visible;
        storefront.SetActive(visible);
        if (outdoorLighting != null)
            outdoorLighting.SetActive(visible);
        foreach (var renderer in outdoorRenderers)
            if (renderer != null)
                renderer.enabled = visible;
        if (indoorStationLabels != null)
            foreach (var label in indoorStationLabels)
                if (label != null)
                    label.enabled = !visible;
    }

    private void ExitFraming(out Vector3 position, out Quaternion rotation, out float size)
    {
        float courtyard = StorefrontReveal;
        Vector3 drift = new Vector3(Mathf.Clamp(player.position.x, -2f, 2f) * .22f, 0f,
            Mathf.Clamp(player.position.z - outsideCenter.position.z, -2f, 2f) * .20f);
        Vector3 destination = exitView.position + drift;
        Quaternion angle = exitView.rotation;
        float courtyardSize = outsideSize;
        if (game.ShowGuestApproach)
        {
            destination = new Vector3(.4f, 7.8f, -14.2f);
            angle = Quaternion.LookRotation(new Vector3(-.4f, .85f, -5.15f) - destination);
            courtyardSize = 6.1f;
        }
        position = Vector3.Lerp(StreetTrackingPosition(), destination, courtyard);
        rotation = Quaternion.Slerp(streetView.rotation, angle, courtyard);
        size = Mathf.Lerp(streetViewSize, courtyardSize, courtyard);
        if (eastStreetView != null)
        {
            float east = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.1f, 5.4f, player.position.x));
            Vector3 eastTracking = eastStreetView.position + Vector3.right * (player.position.x - 5.4f);
            position = Vector3.Lerp(position, eastTracking, east);
            rotation = Quaternion.Slerp(rotation, eastStreetView.rotation, east);
            size = Mathf.Lerp(size, 3.1f, east);
        }
    }

    private void WorkFraming(out Vector3 position, out Quaternion rotation, out float size)
    {
        // 인도에서는 직원을 따라가고, 씬의 기준점 사이를 지나면서 가게 외관을 보여 준다.
        float reveal = StorefrontReveal;
        position = Vector3.Lerp(StreetTrackingPosition(), workView.position, reveal);
        rotation = Quaternion.Slerp(streetView.rotation, workView.rotation, reveal);
        size = Mathf.Lerp(streetViewSize, workViewSize, reveal);
    }

    private Vector3 StreetTrackingPosition()
    {
        return streetView.position + Vector3.right * (player.position.x - game.workStart.position.x);
    }
}
