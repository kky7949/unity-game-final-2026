using UnityEngine;
using UnityEngine.UI;

/// <summary>타이틀에서 새 게임을 시작하면 첫 출근 연출을 한 번 재생한다. 씬을 직접 열면 바로 게임을 시작한다.</summary>
public sealed class HungryGuestsOpeningIntro : MonoBehaviour
{
    private const float DoorCut = 1.32f;
    private const float EndFade = 2.76f;
    private const float Duration = 3.12f;
    private static bool requested;

    [SerializeField] private HungryGuestsCamera sceneCamera;
    [SerializeField] private RectTransform letterbox;
    [SerializeField] private Image fade;

    private float elapsed;
    private float revealRemaining;
    internal bool IsPlaying { get; private set; }

    internal static void Request() { requested = true; }
    internal static void CancelRequest() { requested = false; }

    private void Start()
    {
        bool play = requested;
        requested = false;
        if (play)
            Play();
    }

    private void Play()
    {
        elapsed = 0f;
        IsPlaying = true;
        letterbox.gameObject.SetActive(true);
        DrawShot();
    }

    private void Update()
    {
        if (!IsPlaying)
        {
            RevealGameplay();
            return;
        }
        elapsed += Time.unscaledDeltaTime;
        bool skip = elapsed > .15f && (Input.GetKeyDown(KeyCode.Escape) ||
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter));
        if (skip || elapsed >= Duration)
        {
            Finish();
            return;
        }
        DrawShot();
    }

    private void DrawShot()
    {
        // 첫 장면에서 가게 전체를 보여 준 뒤 창과 출입문이 보이는 가까운 구도로 전환한다.
        Vector3 doorway = sceneCamera.doorway.position;
        if (elapsed < DoorCut)
        {
            float track = Mathf.SmoothStep(0f, 1f, elapsed / DoorCut);
            var offset = Vector3.Lerp(new Vector3(6.7f, 4.8f, -10.8f), new Vector3(4.4f, 4.15f, -10.2f), track);
            sceneCamera.FrameOpeningShot(doorway + offset, doorway + new Vector3(.25f, 1.17f, .65f), 4.0f);
        }
        else
        {
            float track = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorCut, Duration, elapsed));
            var offset = Vector3.Lerp(new Vector3(-2.75f, 2.36f, -6.7f), new Vector3(-2.12f, 2.08f, -5.65f), track);
            sceneCamera.FrameOpeningShot(doorway + offset, doorway + new Vector3(.18f, 1.31f, 0f), 2.25f);
        }
        float opacity = elapsed < .45f ? 1f - elapsed / .45f : Mathf.InverseLerp(EndFade, Duration, elapsed);
        fade.color = new Color(0f, 0f, 0f, opacity);
    }

    private void Finish()
    {
        // 건너뛰거나 끝까지 본 경우 모두 게임 카메라와 개점 전 상태로 이어진다.
        IsPlaying = false;
        sceneCamera.SnapToWorkView();
        sceneCamera.game.ShowFirstCommuteThought();
        foreach (Transform item in letterbox)
            item.gameObject.SetActive(item == fade.transform);
        fade.color = Color.black;
        fade.raycastTarget = false;
        revealRemaining = .26f;
    }

    private void RevealGameplay()
    {
        if (revealRemaining <= 0f)
            return;
        revealRemaining = Mathf.Max(0f, revealRemaining - Time.unscaledDeltaTime);
        fade.color = new Color(0f, 0f, 0f, revealRemaining / .26f);
        if (revealRemaining == 0f)
            letterbox.gameObject.SetActive(false);
    }
}
