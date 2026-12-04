using System;
using UnityEngine;

public sealed class HungryGuestsGame : MonoBehaviour
{
    [Serializable]
    public sealed class Table
    {
        public Transform interactionPoint;
        public Transform dishPoint;
        public Transform guestPoint;
        public GameObject intact;
        public GameObject bitten;
    }

    public CharacterController player;
    public Transform playerModel;
    public Transform heldPoint;
    public Transform[] pickupPoints;
    public GameObject[] dishes;
    public Table[] tables;
    public RestaurantGuest[] guests;
    public Transform[] refugePoints;
    public Camera gameCamera;
    public AudioSource sound;
    public AudioClip pickupSound;
    public AudioClip serveSound;
    public AudioClip biteSound;
    public AudioClip breakSound;

    private readonly RestaurantRound round = new RestaurantRound();
    private readonly float[] eating = new float[2];
    private readonly string[] guestNotes = new string[2];
    private Vector3 playerStart;
    private int nearby = -1;
    private int avoidingBreadTable = -1;
    private int bitingGuest = -1;
    private int bitingTable;
    private float biteDeadline;
    private float biteEnd;
    private string notice;
    private float noticeEnd;
    private Font font;
    private GUIStyle titleStyle;
    private GUIStyle headingStyle;
    private GUIStyle bodyStyle;
    private GUIStyle smallStyle;
    private GUIStyle centerStyle;
    private GUIStyle buttonStyle;

    private static readonly Color Cream = new Color32(250, 237, 212, 255);
    private static readonly Color Accent = new Color32(255, 204, 112, 255);
    private static readonly Color Cyan = new Color32(149, 227, 213, 255);
    private static readonly Color Panel = new Color32(22, 34, 35, 242);

    private void Awake()
    {
        playerStart = player.transform.position;
        foreach (var guest in guests)
            guest.RememberStart();
        guestNotes[0] = "빵을 기다리는 중";
        guestNotes[1] = "수프를 기다리는 중";
        SyncDishes();
    }

    private void Begin()
    {
        round.Begin();
        player.enabled = false;
        player.transform.position = playerStart;
        playerModel.rotation = Quaternion.identity;
        player.enabled = true;
        Array.Clear(eating, 0, eating.Length);
        foreach (var table in tables)
        {
            table.intact.SetActive(true);
            table.bitten.SetActive(false);
        }
        foreach (var guest in guests)
            guest.ResetGuest();
        bitingGuest = -1;
        avoidingBreadTable = -1;
        biteEnd = 0f;
        noticeEnd = 0f;
        nearby = FindNearbyStation();
        SyncDishes();
    }

    private void Update()
    {
        if (round.State != RestaurantRoundState.Playing)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R))
                Begin();
            else if (Input.GetKeyDown(KeyCode.Escape))
                Application.Quit();
            return;
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            Begin();
            return;
        }

        round.Advance(Time.deltaTime);
        if (round.State == RestaurantRoundState.Playing)
        {
            MovePlayer();
            nearby = FindNearbyStation();
            if (nearby >= 0 && Input.GetKeyDown(KeyCode.E))
                UseStation();
            UpdateGuests();
        }
        SyncDishes();
        if (round.State != RestaurantRoundState.Playing)
            foreach (var guest in guests)
                guest.Stop();
    }

    private void MovePlayer()
    {
        var direction = Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"), 0,
            Input.GetAxisRaw("Vertical")), 1);
        player.SimpleMove(direction * 4.65f);
        if (direction.sqrMagnitude > .01f)
            playerModel.rotation = Quaternion.Slerp(playerModel.rotation, Quaternion.LookRotation(direction),
                16f * Time.deltaTime);
    }

    private int FindNearbyStation()
    {
        int result = -1;
        float nearest = 1.35f * 1.35f;
        for (int index = 0; index < pickupPoints.Length + tables.Length; index++)
        {
            var point = index < pickupPoints.Length ? pickupPoints[index] : tables[index - pickupPoints.Length].interactionPoint;
            float distance = FlatDistanceSquared(player.transform.position, point.position);
            if (distance < nearest)
            {
                result = index;
                nearest = distance;
            }
        }
        return result;
    }

    private void UseStation()
    {
        bool changed;
        if (nearby < pickupPoints.Length)
        {
            var food = (RestaurantFood)(nearby + 1);
            changed = round.Held == RestaurantFood.None ? round.TryTake(food) : round.ReturnHeld();
        }
        else
        {
            changed = round.TryUseTable(nearby - pickupPoints.Length);
        }
        if (changed)
            sound.PlayOneShot(pickupSound, .65f);
    }

    private void UpdateGuests()
    {
        if (round.TryBiteTable())
        {
            bitingGuest = round.WasServed(RestaurantFood.Bread) ? 1 : 0;
            bitingTable = FlatDistanceSquared(guests[bitingGuest].transform.position, tables[0].guestPoint.position) <
                FlatDistanceSquared(guests[bitingGuest].transform.position, tables[1].guestPoint.position) ? 0 : 1;
            biteDeadline = Time.time + 2.0f;
            ShowNotice("손님이 식탁을 노려봅니다  ·  5초 차감", 3.5f);
        }
        for (int index = 0; index < guests.Length; index++)
        {
            var guest = guests[index];
            if (index == bitingGuest)
            {
                UpdateBite(guest, index);
                continue;
            }
            if (round.WasServed(guest.order))
            {
                guestNotes[index] = "식사 완료";
                continue;
            }
            int breadTable = round.FindTable(RestaurantFood.Bread);
            if (guest.order == RestaurantFood.Soup && TryAvoidBread(guest, breadTable))
            {
                guestNotes[index] = "빵 냄새를 피하는 중";
                eating[index] = 0;
                continue;
            }
            int target = round.FindTable(guest.order);
            if (target < 0)
            {
                guest.Stop();
                guestNotes[index] = FoodObject(guest.order) + " 기다리는 중";
                eating[index] = 0;
                continue;
            }
            var position = tables[target].guestPoint.position;
            if (!guest.IsNear(position))
            {
                guest.GoTo(position);
                guestNotes[index] = FoodName(guest.order) + " 쪽으로 이동";
                eating[index] = 0;
                continue;
            }
            guest.Stop();
            guestNotes[index] = "냠냠";
            eating[index] += Time.deltaTime;
            if (eating[index] >= .7f && round.TryServe(guest.order, target))
            {
                sound.PlayOneShot(serveSound, .8f);
                guestNotes[index] = "식사 완료";
                ShowNotice(FoodName(guest.order) + " 서빙 완료", 2f);
            }
        }
    }

    private bool TryAvoidBread(RestaurantGuest guest, int breadTable)
    {
        if (breadTable < 0)
        {
            avoidingBreadTable = -1;
            return false;
        }
        Vector3 refuge = refugePoints[1 - breadTable].position;
        if (guest.IsNear(refuge))
        {
            avoidingBreadTable = -1;
            return false;
        }
        const float smellRadius = 2.65f;
        if (avoidingBreadTable != breadTable && FlatDistanceSquared(guest.transform.position,
                tables[breadTable].guestPoint.position) >= smellRadius * smellRadius)
            return false;
        avoidingBreadTable = breadTable;
        guest.GoTo(refuge);
        return true;
    }

    private void UpdateBite(RestaurantGuest guest, int index)
    {
        var table = tables[bitingTable];
        if (biteEnd > 0f)
        {
            if (Time.time >= biteEnd)
            {
                guest.ReturnToIdle();
                biteEnd = 0;
                bitingGuest = -1;
            }
            return;
        }
        guestNotes[index] = "식탁을 노리는 중";
        if (!guest.IsNear(table.guestPoint.position) && Time.time < biteDeadline)
        {
            guest.GoTo(table.guestPoint.position);
            return;
        }
        table.intact.SetActive(false);
        table.bitten.SetActive(true);
        guest.BiteTable();
        sound.PlayOneShot(breakSound, .85f);
        sound.PlayOneShot(biteSound, .8f);
        biteEnd = Time.time + .8f;
        ShowNotice("손님이 식탁 모서리를 먹었습니다!", 3f);
    }

    private void SyncDishes()
    {
        for (int index = 0; index < dishes.Length; index++)
        {
            var food = (RestaurantFood)(index + 1);
            var model = dishes[index];
            model.SetActive(!round.WasServed(food));
            int table = round.FindTable(food);
            model.transform.position = round.Held == food ? heldPoint.position :
                table >= 0 ? tables[table].dishPoint.position : pickupPoints[index].position;
        }
    }

    private static float FlatDistanceSquared(Vector3 first, Vector3 second)
    {
        float x = first.x - second.x;
        float z = first.z - second.z;
        return x * x + z * z;
    }

    private static string FoodName(RestaurantFood food)
    {
        return food == RestaurantFood.Bread ? "빵" : food == RestaurantFood.Soup ? "수프" : "없음";
    }

    private static string FoodObject(RestaurantFood food)
    {
        return food == RestaurantFood.Bread ? "빵을" : "수프를";
    }

    private void ShowNotice(string text, float duration)
    {
        notice = text;
        noticeEnd = Time.time + duration;
    }

    private void OnGUI()
    {
        if (titleStyle == null)
            CreateStyles();
        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        var offset = new Vector3((Screen.width - 960 * scale) * .5f, (Screen.height - 540 * scale) * .5f, 0);
        GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1));

        if (round.State == RestaurantRoundState.Playing)
            DrawGameHud(scale, offset);
        else
            DrawOverlay();

        GUI.matrix = previous;
    }

    private void CreateStyles()
    {
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 22);
        titleStyle = MakeStyle(39, FontStyle.Bold, Cream, TextAnchor.MiddleCenter);
        headingStyle = MakeStyle(23, FontStyle.Bold, Cream, TextAnchor.MiddleLeft);
        bodyStyle = MakeStyle(18, FontStyle.Normal, Cream, TextAnchor.MiddleLeft);
        smallStyle = MakeStyle(15, FontStyle.Normal, Cream, TextAnchor.MiddleLeft);
        centerStyle = MakeStyle(17, FontStyle.Bold, Cream, TextAnchor.MiddleCenter);
        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.font = font;
        buttonStyle.fontSize = 19;
        buttonStyle.fontStyle = FontStyle.Bold;
    }

    private GUIStyle MakeStyle(int size, FontStyle weight, Color color, TextAnchor anchor)
    {
        var style = new GUIStyle(GUI.skin.label);
        if (font != null)
            style.font = font;
        style.fontSize = size;
        style.fontStyle = weight;
        style.alignment = anchor;
        style.normal.textColor = color;
        return style;
    }

    private void DrawGameHud(float scale, Vector3 offset)
    {
        Fill(new Rect(18, 16, 924, 71), Panel);
        Fill(new Rect(18, 16, 5, 71), Accent);
        GUI.Label(new Rect(35, 21, 360, 33), "손님이 식탁을 먹어요", headingStyle);
        GUI.Label(new Rect(35, 53, 350, 24), "운반 중  " + FoodName(round.Held), smallStyle);
        GUI.Label(new Rect(680, 24, 126, 33), "서빙  " + round.ServedCount + "/2", headingStyle);
        GUI.Label(new Rect(815, 24, 120, 33), Mathf.CeilToInt(round.TimeLeft) + "초", headingStyle);
        Fill(new Rect(815, 61, 100, 4), new Color32(65, 83, 78, 255));
        Fill(new Rect(815, 61, 100 * round.TimeLeft / 60f, 4), round.TimeLeft < 15 ? Accent : Cyan);

        for (int index = 0; index < guests.Length; index++)
        {
            Vector3 world = guests[index].transform.position + Vector3.up * (index == 0 ? .9f : 1.8f);
            Vector3 screen = gameCamera.WorldToScreenPoint(world);
            float x = (screen.x - offset.x) / scale;
            float y = (Screen.height - screen.y - offset.y) / scale;
            if (screen.z <= 0 || x < 80 || x > 880 || y < 118 || y > 460)
                continue;
            Fill(new Rect(x - 79, y - 21, 158, 25), Panel);
            GUI.Label(new Rect(x - 75, y - 21, 150, 25), guestNotes[index], centerStyle);
        }
        Fill(new Rect(18, 480, 924, 43), Panel);
        GUI.Label(new Rect(32, 484, 342, 34), "WASD 이동   ·   E 집기/놓기   ·   R 재시작", smallStyle);
        GUI.Label(new Rect(430, 484, 495, 34), StationPrompt(), bodyStyle);
        if (Time.time < noticeEnd)
        {
            Fill(new Rect(258, 101, 444, 34), Panel);
            GUI.Label(new Rect(258, 101, 444, 34), notice, centerStyle);
        }
    }

    private string StationPrompt()
    {
        if (nearby < 0)
            return "음식을 옮겨 두 손님을 서빙하세요";
        if (nearby < 2)
        {
            if (round.Held != RestaurantFood.None)
                return "E  음식 돌려놓기";
            var food = (RestaurantFood)(nearby + 1);
            if (round.WasServed(food) || round.FindTable(food) >= 0)
                return "카운터에 음식이 없어요";
            return "E  " + FoodName(food) + " 집기";
        }
        var dish = round.FoodAt(nearby - 2);
        if (round.Held != RestaurantFood.None)
            return dish != RestaurantFood.None ? "식탁에 이미 음식이 있어요" : "E  식탁에 " + FoodName(round.Held) + " 놓기";
        return dish != RestaurantFood.None ? "E  식탁에서 " + FoodName(dish) + " 집기" : "빈 식탁";
    }

    private void DrawOverlay()
    {
        Fill(new Rect(0, 0, 960, 540), new Color32(12, 20, 21, 160));
        Fill(new Rect(202, 106, 556, 328), Panel);
        Fill(new Rect(202, 106, 556, 5), Accent);
        bool waiting = round.State == RestaurantRoundState.Waiting;
        string title = waiting ? "손님이 식탁을 먹어요" :
            round.State == RestaurantRoundState.Won ? "두 손님 모두 만족!" : "영업 시간이 끝났어요";
        GUI.Label(new Rect(220, 132, 520, 64), title, titleStyle);
        if (waiting)
        {
            GUI.Label(new Rect(230, 205, 500, 33), "슬라임은 빵을 좋아해요. 해골은 빵을 피해요.", centerStyle);
            GUI.Label(new Rect(230, 240, 500, 32), "빵과 수프를 다른 식탁에 놓고 60초 안에 서빙하세요.", centerStyle);
        }
        else
            GUI.Label(new Rect(230, 220, 500, 40), "서빙 " + round.ServedCount + " / 2", centerStyle);
        if (GUI.Button(new Rect(366, 299, 228, 51), waiting ? "영업 시작  ·  Enter" : "다시 하기  ·  Enter",
            buttonStyle))
            Begin();
        GUI.Label(new Rect(230, 367, 500, 28), "WASD / 방향키 이동     E  집기·놓기     R  재시작", centerStyle);
    }

    private static void Fill(Rect area, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
