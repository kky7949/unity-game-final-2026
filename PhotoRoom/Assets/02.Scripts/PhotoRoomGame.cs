using UnityEngine;

public sealed class PhotoRoomGame : MonoBehaviour
{
    public CharacterController player;
    public Camera view;
    public PhotoEvidenceCamera photoCamera;
    public Transform startLocation;
    public Transform ghost;
    public Animator ghostAnimator;
    public Transform[] patrol;
    public Transform keypadLocation;
    public Transform door;
    public LayerMask obstacles;
    public AudioSource interfaceAudio;
    public AudioSource ghostAudio;
    public AudioClip shutter;
    public AudioClip footstep;
    public AudioClip denied;
    public AudioClip opened;
    public string exitCode;

    private PhotoPuzzleRound round;
    private float yaw;
    private float pitch;
    private int nextPatrol;
    private float patrolWait;
    private float nextFootstep;
    private bool viewingPhoto;
    private bool keypadOpen;
    private string digits = "";
    private string notice;
    private float noticeUntil;
    private float flashUntil;
    private float ignoreMouseUntil;
    private Vector3 closedDoor;
    private GUIStyle title;
    private GUIStyle heading;
    private GUIStyle body;
    private GUIStyle small;
    private GUIStyle button;

    private static readonly Color Panel = new Color32(13, 24, 29, 246);
    private static readonly Color Ivory = new Color32(235, 240, 231, 255);
    private static readonly Color Green = new Color32(153, 228, 202, 255);
    private static readonly Color Amber = new Color32(252, 181, 102, 255);

    private void Awake()
    {
        round = new PhotoPuzzleRound(exitCode);
        closedDoor = door.position;
        ResetPositions();
        SetCursor();
    }

    private void Begin()
    {
        round.Begin();
        viewingPhoto = false;
        keypadOpen = false;
        digits = "";
        noticeUntil = 0;
        flashUntil = 0;
        ResetPositions();
        SetCursor();
    }

    private void ResetPositions()
    {
        player.enabled = false;
        player.transform.position = startLocation.position;
        player.enabled = true;
        yaw = startLocation.eulerAngles.y;
        pitch = 0;
        UpdateView();
        ghost.position = patrol[0].position;
        ghost.rotation = Quaternion.identity;
        ghostAnimator.Play("Walking", 0, 0f);
        ghostAnimator.speed = 0f;
        nextPatrol = 1;
        patrolWait = Time.time + 5f;
        nextFootstep = patrolWait;
        door.position = closedDoor;
    }

    private void Update()
    {
        if (round.State != PhotoRoomState.Searching)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R))
                Begin();
            return;
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            Begin();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (keypadOpen || viewingPhoto)
            {
                keypadOpen = false;
                viewingPhoto = false;
            }
            else
                round.ReturnToTitle();
            SetCursor();
            return;
        }
        if (keypadOpen)
            ReadKeypad();
        else
            ReadExplorationKeys();

        if (round.State == PhotoRoomState.Searching)
            UpdateGhost();
    }

    private void ReadExplorationKeys()
    {
        if (Input.GetKeyDown(KeyCode.Tab) && round.CaptureCount > 0)
        {
            viewingPhoto = !viewingPhoto;
            SetCursor();
            return;
        }
        if (viewingPhoto)
            return;

        float turn = Key(KeyCode.RightArrow) - Key(KeyCode.LeftArrow);
        float look = Key(KeyCode.DownArrow) - Key(KeyCode.UpArrow);
        float mouseX = Time.unscaledTime >= ignoreMouseUntil ? Input.GetAxisRaw("Mouse X") : 0;
        float mouseY = Time.unscaledTime >= ignoreMouseUntil ? Input.GetAxisRaw("Mouse Y") : 0;
        yaw += mouseX * 2.2f + turn * 100f * Time.deltaTime;
        pitch = Mathf.Clamp(pitch - mouseY * 2.2f + look * 75f * Time.deltaTime, -74, 74);
        UpdateView();
        float side = Key(KeyCode.D) - Key(KeyCode.A);
        float forward = Key(KeyCode.W) - Key(KeyCode.S);
        var movement = player.transform.right * side + player.transform.forward * forward;
        player.SimpleMove(Vector3.ClampMagnitude(movement, 1f) * 3.45f);

        if (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0))
            Capture();
        if (Input.GetKeyDown(KeyCode.E) && NearKeypad())
        {
            keypadOpen = true;
            digits = "";
            noticeUntil = 0;
            SetCursor();
        }
    }

    private void UpdateView()
    {
        player.transform.rotation = Quaternion.Euler(0, yaw, 0);
        view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    private void Capture()
    {
        photoCamera.Capture();
        if (!round.RecordCapture())
            return;
        flashUntil = Time.time + .12f;
        interfaceAudio.PlayOneShot(shutter, .8f);
        Notice(round.CaptureCount == 1 ? "사진 1장 저장  ·  Tab으로 확인" : "마지막 사진을 새 사진으로 덮어썼습니다.", 2.7f);
    }

    private void UpdateGhost()
    {
        if (Time.time >= patrolWait)
        {
            Vector3 target = patrol[nextPatrol].position;
            Vector3 direction = target - ghost.position;
            direction.y = 0;
            if (direction.sqrMagnitude < .04f)
            {
                nextPatrol = (nextPatrol + 1) % patrol.Length;
                patrolWait = Time.time + 1.3f;
                ghostAnimator.speed = 0f;
            }
            else
            {
                ghost.rotation = Quaternion.Slerp(ghost.rotation, Quaternion.LookRotation(direction), 7f * Time.deltaTime);
                ghost.position = Vector3.MoveTowards(ghost.position, target, 1.18f * Time.deltaTime);
                ghostAnimator.speed = 1f;
                if (Time.time >= nextFootstep)
                {
                    ghostAudio.PlayOneShot(footstep, .8f);
                    nextFootstep = Time.time + .62f;
                }
            }
        }
        if (FlatDistance(ghost.position, player.transform.position) < .65f &&
            !Physics.Linecast(ghost.position + Vector3.up, player.transform.position + Vector3.up, obstacles.value))
        {
            round.Catch();
            viewingPhoto = false;
            keypadOpen = false;
            interfaceAudio.PlayOneShot(denied, .65f);
            SetCursor();
        }
    }

    private void ReadKeypad()
    {
        for (int digit = 0; digit <= 9; digit++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + digit)) ||
                Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + digit)))
                AddDigit(digit);
        if (Input.GetKeyDown(KeyCode.Backspace) && digits.Length > 0)
            digits = digits.Substring(0, digits.Length - 1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            SubmitCode();
    }

    private void AddDigit(int digit)
    {
        if (digits.Length < exitCode.Length)
            digits += digit.ToString();
    }

    private void SubmitCode()
    {
        if (round.TryUnlock(digits))
        {
            door.position = closedDoor + Vector3.up * 2.5f;
            keypadOpen = false;
            interfaceAudio.PlayOneShot(opened, .8f);
            SetCursor();
            return;
        }
        Notice(round.CaptureCount == 0 ? "기록판을 먼저 촬영하세요." :
            digits.Length < exitCode.Length ? "숫자 세 자리를 입력하세요." : "번호가 맞지 않습니다.", 2.4f);
        digits = "";
        interfaceAudio.PlayOneShot(denied, .45f);
    }

    private bool NearKeypad()
    {
        return FlatDistance(player.transform.position, keypadLocation.position) < 1.65f;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused && round != null)
            SetCursor();
    }

    private void SetCursor()
    {
        bool locked = round.State == PhotoRoomState.Searching && !viewingPhoto && !keypadOpen;
        var desired = locked ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != desired)
        {
            Cursor.lockState = desired;
            ignoreMouseUntil = Time.unscaledTime + .18f;
        }
        Cursor.visible = !locked;
    }

    private void Notice(string value, float seconds)
    {
        notice = value;
        noticeUntil = Time.time + seconds;
    }

    private static int Key(KeyCode key) { return Input.GetKey(key) ? 1 : 0; }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y = 0;
        return Vector3.Distance(a, b);
    }

    private void OnGUI()
    {
        if (title == null)
            CreateStyles();
        var original = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960 * scale) * .5f,
            (Screen.height - 540 * scale) * .5f, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        if (round.State != PhotoRoomState.Searching)
            DrawResult();
        else if (keypadOpen)
            DrawKeypad();
        else if (viewingPhoto)
            DrawPhoto();
        else
            DrawHud();
        GUI.matrix = original;
    }

    private void CreateStyles()
    {
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 22);
        title = Style(font, 42, TextAnchor.MiddleCenter, FontStyle.Bold, Ivory);
        heading = Style(font, 22, TextAnchor.MiddleCenter, FontStyle.Bold, Green);
        body = Style(font, 18, TextAnchor.MiddleCenter, FontStyle.Normal, Ivory);
        small = Style(font, 15, TextAnchor.MiddleCenter, FontStyle.Normal, Ivory);
        button = new GUIStyle(GUI.skin.button);
        button.font = font;
        button.fontSize = 19;
    }

    private static GUIStyle Style(Font font, int size, TextAnchor alignment, FontStyle weight, Color color)
    {
        var style = new GUIStyle(GUI.skin.label);
        style.font = font;
        style.fontSize = size;
        style.alignment = alignment;
        style.fontStyle = weight;
        style.normal.textColor = color;
        return style;
    }

    private void DrawHud()
    {
        Fill(new Rect(471, 268, 18, 2), Green);
        Fill(new Rect(479, 260, 2, 18), Green);
        Fill(new Rect(220, 481, 520, 43), Panel);
        string prompt = NearKeypad() ? "E  출구 키패드 열기" : "WASD 이동    ·    F 촬영    ·    Tab 마지막 사진";
        GUI.Label(new Rect(220, 481, 520, 43), prompt, body);
        if (round.CaptureCount > 0)
        {
            Fill(new Rect(726, 22, 214, 145), Panel);
            GUI.DrawTexture(new Rect(733, 29, 200, 112), photoCamera.Photograph, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(730, 141, 207, 22), "마지막 사진  /  Tab", small);
        }
        if (FlatDistance(ghost.position, player.transform.position) < 2.5f)
        {
            Fill(new Rect(380, 26, 200, 33), Panel);
            GUI.Label(new Rect(380, 26, 200, 33), "가까운 발소리", body);
        }
        DrawNotice(443);
        if (Time.time < flashUntil)
            Fill(new Rect(0, 0, 960, 540), new Color(1, .96f, .82f, (flashUntil - Time.time) * 4.2f));
    }

    private void DrawPhoto()
    {
        Fill(new Rect(0, 0, 960, 540), new Color32(5, 10, 14, 230));
        Fill(new Rect(148, 48, 664, 443), Panel);
        GUI.Label(new Rect(160, 56, 640, 39), "마지막 사진", heading);
        GUI.DrawTexture(new Rect(160, 97, 640, 360), photoCamera.Photograph, ScaleMode.ScaleToFit);
        GUI.Label(new Rect(160, 459, 640, 27), "Tab 닫기  ·  다시 촬영하면 이 사진이 사라집니다.", small);
    }

    private void DrawKeypad()
    {
        Fill(new Rect(0, 0, 960, 540), new Color32(5, 10, 14, 193));
        Fill(new Rect(307, 67, 346, 400), Panel);
        GUI.Label(new Rect(320, 82, 320, 37), "출구 잠금", heading);
        GUI.Label(new Rect(320, 120, 320, 59), digits.PadRight(exitCode.Length, '·'), title);
        for (int digit = 1; digit <= 9; digit++)
        {
            int index = digit - 1;
            if (GUI.Button(new Rect(373 + index % 3 * 72, 187 + index / 3 * 52, 66, 45), digit.ToString(), button))
                AddDigit(digit);
        }
        if (GUI.Button(new Rect(373, 343, 66, 45), "지우기", button))
            digits = "";
        if (GUI.Button(new Rect(445, 343, 66, 45), "0", button))
            AddDigit(0);
        if (GUI.Button(new Rect(517, 343, 66, 45), "확인", button))
            SubmitCode();
        GUI.Label(new Rect(322, 402, 316, 28), "숫자 키 / Enter 확인  ·  Esc 닫기", small);
        DrawNotice(432);
    }

    private void DrawResult()
    {
        Fill(new Rect(0, 0, 960, 540), new Color32(6, 10, 13, 184));
        Fill(new Rect(196, 120, 568, 298), Panel);
        Fill(new Rect(196, 120, 568, 4), round.State == PhotoRoomState.Caught ? Amber : Green);
        bool intro = round.State == PhotoRoomState.Title;
        string text = intro ? "방금 찍은 방" : round.State == PhotoRoomState.Escaped ? "문이 열렸습니다" : "기록이 끊겼습니다";
        GUI.Label(new Rect(209, 144, 542, 64), text, title);
        string description = intro ? "빈 복도에서 사진에만 남는 출구 번호를 찾으세요." :
            round.State == PhotoRoomState.Escaped ? "사진 " + round.CaptureCount + "장  ·  기록실 탈출" : "발소리가 가까워지면 자리를 옮기세요.";
        GUI.Label(new Rect(209, 221, 542, 38), description, body);
        if (GUI.Button(new Rect(362, 282, 236, 51), intro ? "기록실 들어가기  ·  Enter" : "다시 하기  ·  Enter", button))
            Begin();
        GUI.Label(new Rect(211, 355, 539, 36), "WASD 이동  ·  마우스 / 방향키 시점  ·  F 촬영  ·  E 상호작용", small);
    }

    private void DrawNotice(float y)
    {
        if (Time.time >= noticeUntil)
            return;
        Fill(new Rect(275, y, 410, 31), Panel);
        GUI.Label(new Rect(275, y, 410, 31), notice, small);
    }

    private static void Fill(Rect area, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
