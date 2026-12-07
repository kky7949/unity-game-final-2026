using System;
using UnityEngine;
using UnityEngine.Serialization;

public sealed partial class HungryGuestsGame : MonoBehaviour
{
    [Serializable]
    public sealed class Table
    {
        public Transform interactionPoint;
        public Transform dishPoint;
        public Transform guestPoint;
        public Transform seatPoint;
        public Transform chair;
        public GameObject intact;
        public GameObject bitten;
        public GameObject dirtyDish;
        internal GameObject twiceBitten;
        internal Collider floorCollider;
        internal UnityEngine.AI.NavMeshObstacle floorObstacle;
    }

    public CharacterController player;
    public Transform playerModel;
    public Transform heldPoint;
    public Transform[] pickupPoints;
    public GameObject[] dishes;
    public Table[] tables;
    public RestaurantGuest[] guests;
    public Transform entranceStart;
    public Transform entranceInside;
    public Transform trashPoint;
    public Transform foodShelf;
    public Transform closePoint;
    public Transform outdoorOpeningPoint;
    public TextMesh shopStatusSign;
    public Transform workStart;
    public Transform stageEntry;
    public Transform guestCourtyardTurn;
    public Transform eastStreetStart;
    public Transform eastCourtyardTurn;
    public Camera gameCamera;
    public AudioSource sound;
    public AudioClip pickupSound;
    public AudioClip serveSound;
    public AudioClip biteSound;
    public AudioClip breakSound;
    public HungryGuestsEffects effects;
    public bool hasKitchen;
    public int serviceDay;
    public float shiftSeconds;
    public float queuePatienceSeconds = 18f;
    public float arrivalInterval;
    [Range(0f, 1f)] public float chairBiteChance = .08f;
    [FormerlySerializedAs("tutorialHints")] public bool tutorialDialogue = true;
    [SerializeField] private float guestArrivalSpacing = 5f;
    [SerializeField] private float guestArrivalDelay = 2.5f;
    [SerializeField] private float mealDuration = 2.2f;
    [SerializeField] private float afterMealPause = 1.1f;

    private RestaurantRound round;
    private readonly RestaurantKitchen kitchen = new RestaurantKitchen();
    private float[] eating;
    private float[] leaveAfter;
    private float[] chooseAt;
    private bool[] guestServed;
    private int[] occupants;
    private int[] guestTables;
    private float[] queuePatience;
    private float[] anger;
    private QueueRaid[] queueRaids;
    private RestaurantFood[] pendingFirst;
    private RestaurantFood[] pendingSecond;
    private int raider = -1;
    private int raidTarget;
    private enum RaidReason { Anger, LostTable }
    private sealed class QueueRaid
    {
        public int Target;
        public float TravelUntil;
        public float BiteUntil;
    }
    private RaidReason raidReason;
    private bool followUpBite;
    private float raidBiteUntil;
    private float raidTravelUntil;
    private float angerAttackAt;
    private bool lossRecorded;
    private float[] wrongDishTime;
    private float[] spitUntil;
    private RestaurantFood[] spatDish;
    private GameObject[,] platedModels;
    private GameObject[,] spatModels;
    private GameObject[] carriedModels;
    private GameObject[,] shelfModels;
    private GameObject[] carriedEmptyDishes;
    private int chairBiteGuest = -1;
    private int chairBiteTable;
    private float chairBiteAt;
    private float chairCrumbsAt;
    private float chairBiteEnd;
    private string[] guestNotes;
    private HungryGuestsCamera sceneCamera;
    private HungryGuestsOpeningIntro openingIntro;
    private HungryGuestsCanvas presentation;
    private Transform[][] guestArrivalPaths;
    private Transform[] guestDeparturePath;
    private int nearby = -1;
    private int bitingGuest = -1;
    private int bitingTable;
    private float biteDeadline;
    private float biteEnd;
    private float openingTime;
    private const float BiteWarningSeconds = 3f;
    private string notice;
    private float noticeEnd;
    private string thought;
    private float thoughtUntil;
    internal RestaurantRound Round { get { return round; } }
    internal bool ArrivingForWork { get; private set; }
    internal bool ShowServiceStatus { get { return round.ServiceStarted; } }
    internal int Day { get { return serviceDay > 0 ? serviceDay : hasKitchen ? 2 : 1; } }
    internal bool CanRetry { get { return round.State != RestaurantRoundState.Lost || HungryGuestsJourney.Lives > 0; } }
    internal bool ChairBitePlaying { get { return chairBiteGuest >= 0; } }
    internal bool OpeningIntroPlaying { get { return openingIntro != null && openingIntro.IsPlaying; } }
    private int PerkLevel(RestaurantPerk perk) { return hasKitchen ? HungryGuestsJourney.PerkLevel(perk) : 0; }
    internal float ServiceLimit
    {
        get
        {
            float defaultSeconds = hasKitchen ? 150f : 60f;
            float shiftDuration = shiftSeconds > 0 ? shiftSeconds : defaultSeconds;
            return shiftDuration + 15f * PerkLevel(RestaurantPerk.Overtime);
        }
    }
    private int DoorSignStation { get { return pickupPoints.Length + tables.Length; } }
    private int ShelfStation { get { return DoorSignStation + 1; } }
    internal string GuestNote(int index) { return guestNotes[index]; }
    internal float GuestPatience(int index)
    {
        if (guestServed[index])
            return -1f;
        int table = guestTables[index];
        if (table >= 0 && guests[index].IsSeated)
            return round.PatienceAt(table);
        return guests[index].IsWaitingInLine || queueRaids[index] != null ? queuePatience[index] : -1f;
    }

    internal float GuestAnger(int index) { return guestServed[index] ? 0f : anger[index]; }
    internal Transform AngerTarget
    {
        get { return raider >= 0 && raidReason == RaidReason.Anger && raidBiteUntil == 0f ? tables[raidTarget].dishPoint : null; }
    }
    internal bool GuestInQueue(int index) { return guestTables[index] < 0 && queueRaids[index] == null && guests[index].IsWaitingInLine; }
    internal bool ShowGuestApproach
    {
        get
        {
            foreach (var guest in guests)
                if ((guest.IsWalkingIn || guest.IsWalkingOut) && sceneCamera.IsBeyondDoor(guest.transform.position))
                    return true;
            return false;
        }
    }

    internal bool GuestVisible(RestaurantGuest guest)
    {
        return sceneCamera.IsOutside == sceneCamera.IsBeyondDoor(guest.transform.position);
    }

    private void Awake()
    {
        round = new RestaurantRound(tables.Length, ShelfCount);
        wrongDishTime = new float[tables.Length];
        spitUntil = new float[tables.Length];
        spatDish = new RestaurantFood[tables.Length];
        sceneCamera = gameCamera.GetComponent<HungryGuestsCamera>();
        openingIntro = GetComponent<HungryGuestsOpeningIntro>();
        presentation = FindObjectOfType<HungryGuestsCanvas>();
        var westRoute = new[] { guestCourtyardTurn, entranceStart, entranceInside };
        var eastRoute = eastCourtyardTurn == null ? westRoute : new[] { eastCourtyardTurn, entranceStart, entranceInside };
        guestArrivalPaths = new[] { westRoute, eastRoute };
        guestDeparturePath = eastStreetStart == null ? new[] { entranceStart } : new[] { entranceStart, eastCourtyardTurn, eastStreetStart };
        eating = new float[guests.Length];
        leaveAfter = new float[guests.Length];
        chooseAt = new float[guests.Length];
        guestNotes = new string[guests.Length];
        guestServed = new bool[guests.Length];
        occupants = new int[tables.Length];
        guestTables = new int[guests.Length];
        queuePatience = new float[guests.Length];
        anger = new float[guests.Length];
        queueRaids = new QueueRaid[guests.Length];
        pendingFirst = new RestaurantFood[guests.Length];
        pendingSecond = new RestaurantFood[guests.Length];
        InitializeKitchenShift();
        for (int table = 0; table < tables.Length; table++)
            PrepareTableVisual(tables[table]);
        var emptyDishes = new GameObject("Carried Empty Dish Displays").transform;
        emptyDishes.SetParent(transform, false);
        carriedEmptyDishes = new GameObject[tables.Length];
        for (int table = 0; table < tables.Length; table++)
            carriedEmptyDishes[table] = CopyDish(tables[table].dirtyDish, emptyDishes);
        for (int index = 0; index < guests.Length; index++)
        {
            var table = tables[index % tables.Length];
            guests[index].RememberSeat(table.chair, table.seatPoint, table.dishPoint);
        }
        if (hasKitchen)
        {
            kitchen.Configure(Day, pickupPoints.Length);
            CreateKitchenModels();
        }
        guestNotes[0] = "빵을 기다리는 중";
        guestNotes[1] = "수프를 기다리는 중";
        SyncDishes();
    }

    private void Start()
    {
        Begin();
        RestoreFurnitureLayout();
    }

    internal void Begin()
    {
        // 패배 화면 표시와 재시도 입력이 동시에 와도 목숨은 이 패배에서 한 번만 차감한다.
        if (round.State == RestaurantRoundState.Lost)
            RecordLoss();
        if (!CanRetry)
            return;
        CancelFurniturePreview();
        float bitePenalty = Mathf.Max(0f, 5f - 2f * PerkLevel(RestaurantPerk.TableBracing));
        float seatedPatience = RestaurantShiftRules.SeatedPatienceSeconds(Day) + 6f * PerkLevel(RestaurantPerk.SeatedPatience);
        round.Prepare(hasKitchen, ServiceLimit, bitePenalty, guests.Length, HasKitchenCleanup, seatedPatience);
        lossRecorded = false;
        kitchen.Reset();
        effects.PlayCooking(-1);
        SetShopSign(false);
        player.enabled = false;
        var spawn = stageEntry != null ? stageEntry : workStart;
        player.transform.position = spawn.position;
        playerModel.rotation = spawn.rotation;
        player.enabled = true;
        ArrivingForWork = stageEntry == null;
        if (ArrivingForWork)
            sceneCamera.SnapToWorkView();
        else
            sceneCamera.SnapToCourtyard();
        Array.Clear(eating, 0, eating.Length);
        Array.Clear(leaveAfter, 0, leaveAfter.Length);
        Array.Clear(chooseAt, 0, chooseAt.Length);
        Array.Clear(guestServed, 0, guestServed.Length);
        Array.Clear(anger, 0, anger.Length);
        Array.Clear(queueRaids, 0, queueRaids.Length);
        Array.Clear(pendingFirst, 0, pendingFirst.Length);
        Array.Clear(pendingSecond, 0, pendingSecond.Length);
        ResetKitchenShift();
        for (int index = 0; index < guests.Length; index++)
        {
            guestTables[index] = -1;
            queuePatience[index] = 1f;
            guests[index].ResetGuest(index % 2 == 1 && eastStreetStart != null ? eastStreetStart : workStart);
            guestNotes[index] = "";
        }
        for (int table = 0; table < tables.Length; table++)
            AssignTable(table, table);
        Array.Clear(wrongDishTime, 0, wrongDishTime.Length);
        Array.Clear(spitUntil, 0, spitUntil.Length);
        foreach (var table in tables)
        {
            SetTableVisual(table, 0);
            table.chair.gameObject.SetActive(true);
        }
        bitingGuest = -1;
        raider = -1;
        angerAttackAt = 0f;
        followUpBite = false;
        chairBiteGuest = -1;
        biteDeadline = 0f;
        biteEnd = 0f;
        noticeEnd = 0f;
        if (Day == 1)
            ShowFirstCommuteThought();
        else
            Think(Day == 4 ? "확장 공사가 끝났네. 새 간판에 불도 들어왔다." :
                Day == 3 ? "오늘은 두 가지를 시키는 손님도 온대." : "오늘부터 음식도 직접 만들자.", 4f);
        nearby = FindNearbyStation();
        SyncDishes();
    }

    internal void ShowFirstCommuteThought()
    {
        Think("첫 출근이다. 여긴 몬스터 손님을 받는 식당이래.", 5f);
    }

    private void Update()
    {
        if (furnitureCheck != null || OpeningIntroPlaying || presentation != null && presentation.OverlayOpen)
            return;
        switch (round.State)
        {
            case RestaurantRoundState.Won:
            case RestaurantRoundState.Lost:
                UpdateFinishedShift();
                return;
        }
        if (HungryGuestsSettings.Pressed(RestaurantAction.Retry))
        {
            Begin();
            return;
        }

        if (round.State == RestaurantRoundState.Waiting)
            UpdateBeforeOpening();
        else
            UpdateActiveShift();
    }

    private void UpdateFinishedShift()
    {
        if (round.State == RestaurantRoundState.Lost)
        {
            RecordLoss();
            // 의자 연출이 끝난 뒤에 재시도 입력을 받는다.
            if (ChairBitePlaying)
            {
                UpdateChairBite();
                return;
            }
        }
        if (CanRetry && (presentation == null || !presentation.TransitionBusy) &&
            (Input.GetKeyDown(KeyCode.Return) || HungryGuestsSettings.Pressed(RestaurantAction.Retry)))
            Begin();
        else if (round.State == RestaurantRoundState.Won)
            UpdateGuests();
    }

    private void UpdateBeforeOpening()
    {
        if (UpdateFurniturePlacement())
            return;
        // 개점 준비 중에는 이동과 조리가 가능하고 영업 제한 시간은 흐르지 않는다.
        MovePlayer();
        if (presentation != null && presentation.OverlayOpen)
            return;
        if (!sceneCamera.IsOutside && (ArrivingForWork || HasKitchenCleanup && !prepHintShown))
        {
            ArrivingForWork = false;
            prepHintShown = true;
            Think(movableFurniture != null && movableFurniture.Length > 0 ?
                "개점 전 가구 가까이에서 Tab을 누르면 배치를 바꿀 수 있어." :
                HasKitchenCleanup ? "미리 조리한 뒤 문 밖에서 개점하자." : "문 밖 표지판을 바꾸자.", 4f);
        }
        nearby = FindNearbyStation();
        HandleInteraction();
        SyncDishes();
    }

    private void UpdateActiveShift()
    {
        round.Advance(Time.deltaTime);
        if (round.State == RestaurantRoundState.Playing || round.State == RestaurantRoundState.Closing)
        {
            MovePlayer();
            if (presentation != null && presentation.OverlayOpen)
                return;
            nearby = FindNearbyStation();
            if (round.State == RestaurantRoundState.Playing)
            {
                ShowWastePressure();
                // 공격 기한이 이미 끝난 프레임에서는 공격을 먼저 처리한다.
                if (biteEnd == 0f)
                    UpdateRaids();
                if (raider < 0)
                    UpdateTableAttack();
                else if (bitingGuest >= 0)
                    biteDeadline += Time.deltaTime;
                UpdateQueueRaids();
            }
            if (round.State == RestaurantRoundState.Playing || round.State == RestaurantRoundState.Closing)
            {
                HandleInteraction();
                UpdateGuests();
            }
        }
        SyncDishes();
        if (round.State == RestaurantRoundState.Lost)
            RecordLoss();
    }

    private void RecordLoss()
    {
        if (lossRecorded)
            return;
        lossRecorded = true;
        HungryGuestsJourney.LoseLife();
        effects.PlayCooking(-1);
        SetShopSign(false);
        foreach (var guest in guests)
            guest.Stop();
    }

    private void HandleInteraction()
    {
        bool pressed = HungryGuestsSettings.Pressed(RestaurantAction.Interact);
        if (hasKitchen && UpdateCooking(pressed, HungryGuestsSettings.Held(RestaurantAction.Interact), Time.deltaTime))
            return;
        if (nearby >= 0 && pressed)
            UseStation();
    }

    private void MovePlayer()
    {
        float horizontal = Axis(RestaurantAction.Right, RestaurantAction.Left);
        float vertical = Axis(RestaurantAction.Up, RestaurantAction.Down);
        var direction = Vector3.ClampMagnitude(new Vector3(horizontal, 0f, vertical), 1f);
        player.SimpleMove(direction * PlayerMovementSpeed());
        if (direction.sqrMagnitude > .01f)
        {
            playerModel.rotation = Quaternion.Slerp(playerModel.rotation, Quaternion.LookRotation(direction),
                16f * Time.deltaTime);
            if (presentation != null && sceneCamera.IsOutside &&
                FlatDistanceSquared(player.transform.position, outdoorOpeningPoint.position) < 13f)
                presentation.OfferEntranceGuide();
        }
    }

    private float PlayerMovementSpeed()
    {
        float speed = ArrivingForWork ? 3.2f : 4.65f;
        return speed * (1f + .15f * PerkLevel(RestaurantPerk.QuickStep)) * WasteMovementMultiplier();
    }

    private static float Axis(RestaurantAction positive, RestaurantAction negative)
    {
        return (HungryGuestsSettings.Held(positive) ? 1f : 0f) - (HungryGuestsSettings.Held(negative) ? 1f : 0f);
    }

    private const float BaseInteractionRange = 1.35f;

    private int FindNearbyStation()
    {
        int result = -1;
        float nearest = BaseInteractionRange * BaseInteractionRange;
        if (sceneCamera.IsOutside)
        {
            bool closing = round.State == RestaurantRoundState.Closing;
            float signDistance = FlatDistanceSquared(player.transform.position, outdoorOpeningPoint.position);
            float binDistance = FlatDistanceSquared(player.transform.position, trashPoint.position);
            bool canEmpty = !HasKitchenCleanup && round.HeldDirtyTable >= 0 && binDistance < nearest;
            bool canDiscardBag = HasKitchenCleanup && round.Waste.HoldingBag && binDistance < nearest;
            bool canUseSign = (round.State == RestaurantRoundState.Waiting || closing && round.IsSignOpen) && signDistance < nearest;
            if (canUseSign && (!(canEmpty || canDiscardBag) || signDistance < binDistance))
                return DoorSignStation;
            if (canDiscardBag)
                return OutsideBagStation;
            return canEmpty ? 1 : -1;
        }
        bool beforeOpening = round.State == RestaurantRoundState.Waiting;
        if (beforeOpening && !HasKitchenCleanup)
            return -1;
        // 실외의 문·쓰레기통 탐색을 마친 뒤 실내 작업대에만 긴 팔의 보너스를 적용한다.
        float bonusReach = HungryGuestsJourney.LongReachCentimetersPerLevel * .01f * PerkLevel(RestaurantPerk.LongReach);
        float reach = BaseInteractionRange + bonusReach;
        nearest = reach * reach;
        int stationCount = beforeOpening ? pickupPoints.Length : DoorSignStation;
        for (int index = 0; index < stationCount; index++)
        {
            if (round.State == RestaurantRoundState.Closing && index > 0 && index < pickupPoints.Length)
                continue;
            if (index >= pickupPoints.Length && round.IsTableDestroyed(index - pickupPoints.Length))
                continue;
            CheckStation(StationPoint(index), index, ref result, ref nearest);
        }
        CheckShelfStations(ref result, ref nearest);
        CheckCleanupStations(ref result, ref nearest);
        CheckRecipeStations(ref result, ref nearest);
        return result;
    }

    private void CheckStation(Transform point, int station, ref int result, ref float nearest)
    {
        CheckStation(point.position, station, ref result, ref nearest);
    }

    private void CheckStation(Vector3 point, int station, ref int result, ref float nearest)
    {
        float distance = FlatDistanceSquared(player.transform.position, point);
        if (distance >= nearest)
            return;
        if (distance >= BaseInteractionRange * BaseInteractionRange)
        {
            // 추가 거리에서는 벽을 확인한다. 작업대 본체가 놓인 끝부분은 검사에서 조금 뺀다.
            Vector3 hand = player.transform.position + Vector3.up * .48f;
            point.y = hand.y;
            if (Physics.Linecast(hand, Vector3.MoveTowards(point, hand, .24f), ~0, QueryTriggerInteraction.Ignore))
                return;
        }
        result = station;
        nearest = distance;
    }

    private Transform StationPoint(int index)
    {
        if (index >= pickupPoints.Length)
            return tables[index - pickupPoints.Length].interactionPoint;
        if (round.State == RestaurantRoundState.Closing)
            return index == 0 ? closePoint : trashPoint;
        return pickupPoints[index];
    }

    private void UseStation()
    {
        if (nearby == DoorSignStation && round.State == RestaurantRoundState.Waiting)
        {
            if (sceneCamera.IsOutside && round.TryOpen())
            {
                ArrivingForWork = false;
                openingTime = Time.time;
                SetShopSign(true);
                sound.PlayOneShot(serveSound, .8f);
                Think(Day == 1 ? "배고프면 식탁도 씹는대. 손님 음식부터 챙기자." : "손님들이 오고 있어.", 4.2f);
                nearby = -1;
            }
            return;
        }
        if (IsRecipePrepStation(nearby) || UseCleanupStation())
            return;
        if (round.State == RestaurantRoundState.Closing)
        {
            UseClosingStation();
            return;
        }
        if (sceneCamera.IsOutside && nearby == 1)
        {
            EmptyDish();
            return;
        }
        int shelf = ShelfIndexForStation(nearby);
        if (shelf >= 0)
        {
            if (round.TryUseShelf(shelf))
                effects.Plate(false);
            return;
        }
        bool changed;
        if (nearby < pickupPoints.Length)
        {
            var food = (RestaurantFood)(nearby + 1);
            var carried = round.Held;
            if (hasKitchen)
            {
                if (carried == RestaurantFood.None)
                {
                    changed = kitchen.IsReady(nearby) && round.TryTake(food);
                    if (changed)
                        kitchen.Take(nearby);
                }
                else
                {
                    changed = !kitchen.IsReady((int)carried - 1) && round.ReturnHeld();
                    if (changed)
                        kitchen.PutBack((int)carried - 1);
                }
            }
            else
                changed = carried == RestaurantFood.None ? round.TryTake(food) : round.ReturnHeld();
        }
        else
        {
            int table = nearby - pickupPoints.Length;
            changed = round.CanTurnTables && round.HasDirtyDish(table) ?
                CollectDirtyPlate(table) : IsTableReady(table) && round.TryUseTable(table);
        }
        if (changed)
            effects.Plate(false);
    }

    private void UseClosingStation()
    {
        if (nearby == DoorSignStation)
        {
            if (sceneCamera.IsOutside && round.TryCloseSign())
            {
                SetShopSign(false);
                sound.PlayOneShot(pickupSound, .65f);
                ShowNotice("표지판을 닫았어요", 1.5f);
                if (round.ClearedCount == guests.Length)
                    Think("카운터에서 마감하자.", 2.6f);
            }
        }
        else if (nearby == 0)
        {
            if (round.TryClose())
                sound.PlayOneShot(serveSound, .8f);
            else if (round.ClearedCount == guests.Length && round.IsSignOpen)
                ShowNotice("문 밖 표지판을 닫아 주세요", 2f);
            else if (round.ClearedCount == guests.Length && round.CleanupPending)
                ShowNotice(round.Waste.BagsReady > 0 || round.Waste.HoldingBag ? "쓰레기봉투를 밖에 버려 주세요" :
                    round.LitterAppeared ? "남은 쓰레기를 버려 주세요" : "손님이 자리에서 일어나고 있어요", 2f);
        }
        else if (nearby == 1)
            EmptyDish();
        else
        {
            int table = nearby - pickupPoints.Length;
            if (CollectDirtyPlate(table))
                effects.Plate(false);
        }
    }

    private void EmptyDish()
    {
        if (!round.TryEmptyDish())
            return;

        effects.Plate(true);
        ShowNotice(HasKitchenCleanup ? "식기세척기에 접시를 넣었어요" : "그릇을 비웠어요", 1.5f);
        if (round.ClearedCount == guests.Length && !round.CleanupPending)
            Think(round.IsSignOpen ? "문 밖 표지판을 닫자." : "카운터에서 마감하자.", 2.6f);
    }

    private bool CollectDirtyPlate(int table)
    {
        if (!CanReachDirtyPlate(table) || !round.TryCollectDish(table))
            return false;

        // The departing guest keeps their exit route, while the table can be assigned to the next visitor.
        if (round.TurnTable(table))
        {
            occupants[table] = -1;
            spatDish[table] = RestaurantFood.None;
            wrongDishTime[table] = 0f;
        }
        return true;
    }

    private void SetShopSign(bool isOpen)
    {
        if (shopStatusSign == null)
            return;
        shopStatusSign.text = isOpen ? "OPEN" : "CLOSED";
        shopStatusSign.color = isOpen ? new Color32(165, 244, 184, 255) : new Color32(255, 219, 173, 255);
    }

    private void UpdateGuests()
    {
        int queuePosition = 0;
        float queueDuration = (queuePatienceSeconds > 0 ? queuePatienceSeconds : 18f) + 4f * PerkLevel(RestaurantPerk.WarmWelcome);
        float queueLoss = Time.deltaTime * round.Waste.PatienceMultiplier / queueDuration;
        float spacing = arrivalInterval > 0 ? arrivalInterval : guestArrivalSpacing;
        for (int index = 0; index < guests.Length; index++)
        {
            var guest = guests[index];
            guest.SetModelVisible(GuestVisible(guest));
            int seat = guestTables[index];
            if (index == raider || queueRaids[index] != null || index == bitingGuest && biteEnd > 0f || WaitForPlateChew(index))
                continue;
            if (guestServed[index])
            {
                if (Time.time < leaveAfter[index])
                    continue;
                guest.LeaveRestaurant(tables[seat].guestPoint, entranceInside, guestDeparturePath);
                if (HasKitchenCleanup && guest.HasLeftTable)
                    DropGuestLitter(index, seat);
                guestNotes[index] = Time.time < leaveAfter[index] + 2.4f ? Farewell(index) : "";
                continue;
            }
            if (round.State != RestaurantRoundState.Playing)
                continue;
            float queueDelay = Mathf.Max(0, index - tables.Length + 1) * 1.6f;
            bool arrivalDue = Time.time >= openingTime + guestArrivalDelay + index * spacing + queueDelay;
            var path = guestArrivalPaths[index % guestArrivalPaths.Length];
            if (seat < 0)
            {
                // 자리를 배정받기 전에는 실외 대기열 위치와 인내심만 갱신한다.
                Vector3 waitingPoint = entranceStart.position + new Vector3(1.08f + queuePosition * 1.04f, 0f, -.25f);
                guest.MoveToQueue(arrivalDue, path[0], entranceStart, entranceInside, waitingPoint);
                if (arrivalDue)
                    queuePosition++;
                if (guest.IsWaitingInLine)
                {
                    queuePatience[index] = Mathf.Max(0f, queuePatience[index] - queueLoss);
                    guestNotes[index] = queuePatience[index] > 0f ? "대기 중" : "아직 멀었나요?";
                    if (queuePatience[index] == 0f && RestaurantShiftRules.AllowsGuestRaids(Day))
                        TryStartQueueRaid(index);
                }
                else
                    guestNotes[index] = "";
                continue;
            }
            var table = tables[seat];
            if (!guest.IsSeated)
            {
                guest.MoveToSeat(arrivalDue, path, table.guestPoint);
                if (guest.IsSeated)
                {
                    // 이동과 착석 애니메이션을 마친 프레임부터 주문과 착석 타이머를 시작한다.
                    round.SeatGuest(seat);
                    chooseAt[index] = Time.time + 1.1f;
                    queuePatience[index] = 1f;
                    if (!hasKitchen || pendingFirst[index] != RestaurantFood.None)
                        round.AssignOrder(seat, hasKitchen ? pendingFirst[index] : guest.order, pendingSecond[index]);
                }
                guestNotes[index] = guest.IsSeated ? (hasKitchen ? "..." : OrderNote(seat)) : "";
                continue;
            }
            if (hasKitchen && round.FirstOrderAt(seat) == RestaurantFood.None)
            {
                if (Time.time < chooseAt[index])
                    continue;
                int recipes = pickupPoints.Length;
                // 첫 손님이 그날의 새 메뉴를 주문해 추가된 조리대를 자연스럽게 소개한다.
                var first = index == 0 && Day >= 4 && recipes >= 3 ? (RestaurantFood)recipes :
                    (RestaurantFood)UnityEngine.Random.Range(1, recipes + 1);
                bool twoCourses = RestaurantShiftRules.OrdersTwoCourses(Day, index);
                var second = twoCourses ? (RestaurantFood)(1 + ((int)first - 1 + UnityEngine.Random.Range(1, recipes)) % recipes) :
                    RestaurantFood.None;
                round.ChooseOrder(seat, first, second);
                pendingFirst[index] = first;
                pendingSecond[index] = second;
                ScheduleOrderChange(index);
            }
            UpdateOrderChange(index, seat);
            if (round.NeedsCoursePlate(seat))
            {
                WaitForCoursePlate(seat, index);
                continue;
            }
            if (!round.HasRequestedFood(seat))
            {
                guestNotes[index] = OrderNote(seat);
                eating[index] = 0;
                guest.ShowMealMotion(0f);
                UpdateWrongDish(seat, index);
                continue;
            }
            wrongDishTime[seat] = 0f;
            guestNotes[index] = "냠냠";
            float beforeBite = eating[index];
            if (beforeBite >= mealDuration - .25f && QueueRaidTargets(seat))
                continue;
            eating[index] += Time.deltaTime;
            float secondBite = mealDuration * .55f;
            var food = round.FoodAt(seat);
            if (effects != null && (beforeBite == 0f || beforeBite < secondBite && eating[index] >= secondBite))
                effects.Meal(table.dishPoint.position, food, beforeBite == 0f);
            guest.ShowMealMotion(eating[index]);
            if (eating[index] >= mealDuration && round.TryServe(food, seat))
            {
                eating[index] = 0f;
                guest.ShowMealMotion(0f);
                sound.PlayOneShot(serveSound, .8f);
                guestServed[index] = round.IsOrderComplete(seat);
                changeOrderAt[index] = 0f;
                pendingFirst[index] = round.FirstOrderAt(seat);
                pendingSecond[index] = round.SecondOrderAt(seat);
                if (guestServed[index])
                    leaveAfter[index] = Time.time + afterMealPause * (1f - .20f * PerkLevel(RestaurantPerk.QuickTurnover));
                guestNotes[index] = guestServed[index] ? Farewell(index) : OrderNote(seat);
                ShowNotice(FoodName(food) + " 서빙 완료", 2f);
                if (round.State == RestaurantRoundState.Closing)
                    Think(HasKitchenCleanup ? "접시와 바닥 쓰레기를 치우자." : "그릇부터 치우자.", 3f);
            }
        }
        if (round.State == RestaurantRoundState.Playing)
            SeatWaitingGuests();
    }

    private void AssignTable(int guestIndex, int seat)
    {
        // 양쪽 인덱스를 같이 갱신해 손님과 식탁 중 어느 쪽에서도 예약 상태를 찾을 수 있다.
        guestTables[guestIndex] = seat;
        occupants[seat] = guestIndex;
        var table = tables[seat];
        guests[guestIndex].AssignSeat(table.chair, table.seatPoint, table.dishPoint);
    }

    private void SeatWaitingGuests()
    {
        for (int seat = 0; seat < tables.Length; seat++)
        {
            if (occupants[seat] >= 0 || round.IsTableDestroyed(seat))
                continue;
            for (int index = 0; index < guests.Length; index++)
            {
                if (guestTables[index] >= 0 || index == raider || queueRaids[index] != null || !guests[index].IsWaitingInLine)
                    continue;
                AssignTable(index, seat);
                break;
            }
        }
    }

    private string OrderNote(int table)
    {
        int guest = occupants[table];
        string prefix = guest >= 0 && Time.time < changedOrderUntil[guest] ? "변경 · " : "주문 · ";
        string note = prefix + FoodName(round.FirstOrderAt(table));
        var second = round.SecondOrderAt(table);
        return second == RestaurantFood.None ? note : note + " + " + FoodName(second);
    }

    private static string Farewell(int guest)
    {
        switch (guest % 3)
        {
            case 0: return "♥  잘 먹었어요!";
            case 1: return "다음에 또 올게요!";
            default: return "접시까지 싹 비웠어요!";
        }
    }

    private void UpdateWrongDish(int table, int guest)
    {
        if (round.FoodAt(table) != RestaurantFood.None)
        {
            guestNotes[guest] = "다른 음식이에요 · " + OrderNote(table);
            wrongDishTime[table] += Time.deltaTime;
            if (hasKitchen && wrongDishTime[table] > .65f)
            {
                spatDish[table] = round.TryRejectFood(table);
                spitUntil[table] = Time.time + .72f;
                effects.Spit(tables[table].dishPoint.position);
                sound.PlayOneShot(pickupSound, .75f);
                wrongDishTime[table] = 0f;
                AddAnger(guest);
            }
        }
        else
            wrongDishTime[table] = 0f;
        if (Time.time < spitUntil[table])
            guestNotes[guest] = "퉤! · " + OrderNote(table);
    }

    private void UpdateTableAttack()
    {
        if (bitingGuest < 0)
        {
            for (int target = 0; target < tables.Length; target++)
            {
                if (!round.CanWarnAt(target))
                    continue;
                if (occupants[target] < 0 || !TableGuest(target).IsSeated)
                    continue;
                bitingGuest = occupants[target];
                bitingTable = target;
                biteDeadline = Time.time + BiteWarningSeconds + PerkLevel(RestaurantPerk.ExtraWarning);
                break;
            }
            return;
        }

        var guest = guests[bitingGuest];
        if (biteEnd > 0f)
        {
            if (Time.time >= biteEnd)
            {
                guest.ReturnToIdle();
                int attacker = bitingGuest;
                biteEnd = 0;
                bitingGuest = -1;
                if (followUpBite)
                {
                    followUpBite = false;
                    int target = FindRaidTarget(bitingTable, false);
                    if (target >= 0)
                        StartRaid(attacker, target, RaidReason.LostTable, "옆 식탁도 한입!");
                    else
                        guest.ReturnToQueue();
                }
            }
            return;
        }
        if (round.IsOrderComplete(bitingTable))
        {
            bitingGuest = -1;
            return;
        }
        if (round.HasRequestedFood(bitingTable))
        {
            // 맞는 음식을 놓으면 먹는 중에도 공격이 멈춘다. 음식을 치우면 남은 예고 시간이 다시 흐른다.
            biteDeadline += Time.deltaTime;
            return;
        }
        if (Time.time < biteDeadline)
            return;

        if (!BiteTable(bitingTable, bitingGuest, true, false))
        {
            bitingGuest = -1;
            return;
        }
        biteEnd = Time.time + .8f;
    }

    private void UpdateRaids()
    {
        if (raider < 0)
        {
            if (RestaurantShiftRules.AllowsGuestRaids(Day))
                TryStartAngerRaid();
            return;
        }

        var guest = guests[raider];
        if (raidReason == RaidReason.Anger && angerAttackAt > 0f)
        {
            int home = guestTables[raider];
            // The warning shows the full gauge and gives one last chance to put down the correct order.
            if (home < 0 || round.HasRequestedFood(home) || round.IsTableDestroyed(raidTarget))
            {
                anger[raider] = 0f;
                angerAttackAt = 0f;
                raider = -1;
                return;
            }
            if (Time.time < angerAttackAt)
                return;
            angerAttackAt = 0f;
            if (bitingGuest == raider)
                bitingGuest = -1;
            guest.LeaveSeat(tables[home].guestPoint);
            guestNotes[raider] = "옆 식탁으로 간다!";
        }
        if (raidBiteUntil > 0f)
        {
            if (Time.time >= raidBiteUntil)
                EndRaid();
            return;
        }
        if (Time.time >= raidTravelUntil || round.IsTableDestroyed(raidTarget))
        {
            EndRaid();
            return;
        }
        if (!guest.WalkInside(tables[raidTarget].guestPoint.position))
            return;

        guest.Face(tables[raidTarget].dishPoint.position);
        BiteTable(raidTarget, raider, false, false);
        raidBiteUntil = Time.time + .8f;
    }

    private void AddAnger(int guest)
    {
        if (RestaurantShiftRules.AllowsGuestRaids(Day) && !guestServed[guest])
            anger[guest] = Mathf.Min(1f, anger[guest] + RestaurantShiftRules.GrudgePerIncident *
                (1f - .15f * PerkLevel(RestaurantPerk.CalmGuests)));
    }

    private void TryStartAngerRaid()
    {
        for (int index = 0; index < guests.Length; index++)
        {
            int home = guestTables[index];
            if (anger[index] < 1f || guestServed[index] || home < 0 || !guests[index].IsSeated ||
                round.HasRequestedFood(home) || round.NeedsCoursePlate(home))
                continue;
            int target = FindRaidTarget(home, false);
            if (target < 0)
            {
                // With only the home table left, the normal hunger warning explains the next bite.
                anger[index] = 0f;
                round.ReducePatience(home, 1f);
                continue;
            }
            StartRaid(index, target, RaidReason.Anger, "화났다! 옆 식탁을 노린다");
            angerAttackAt = Time.time + RestaurantShiftRules.AngerWarningSeconds;
            ShowNotice((target + 1) + "번 식탁으로 달려들려고 해요!", 2.5f);
            return;
        }
    }

    private void TryStartQueueRaid(int index)
    {
        int target = FindRaidTarget(-1, true);
        if (target < 0)
            return;
        queueRaids[index] = new QueueRaid { Target = target, TravelUntil = Time.time + 10f };
        guestNotes[index] = "배고파! 한입만!";
    }

    private void UpdateQueueRaids()
    {
        // 줄을 선 손님은 각자 공격 상태를 가진다. 앞사람이 처리될 때까지 기다리지 않는다.
        for (int index = 0; index < queueRaids.Length && round.State == RestaurantRoundState.Playing; index++)
        {
            var raid = queueRaids[index];
            if (raid == null)
                continue;
            if (raid.BiteUntil > 0f)
            {
                if (Time.time >= raid.BiteUntil)
                    EndQueueRaid(index);
                continue;
            }
            if (round.IsTableDestroyed(raid.Target))
                raid.Target = FindRaidTarget(-1, true);
            if (raid.Target < 0 || Time.time >= raid.TravelUntil)
            {
                EndQueueRaid(index);
                continue;
            }

            var guest = guests[index];
            var table = tables[raid.Target];
            if (!guest.EnterForRaid(entranceStart, entranceInside) || !guest.WalkInside(table.guestPoint.position))
                continue;
            int victim = occupants[raid.Target];
            guest.Face(table.dishPoint.position);
            if (!BiteTable(raid.Target, index, false, false))
            {
                EndQueueRaid(index);
                continue;
            }
            raid.BiteUntil = Time.time + .8f;
            if (victim >= 0 && !guestServed[victim])
            {
                if (guestTables[victim] == raid.Target)
                    round.ReducePatience(raid.Target, .25f);
                AddAnger(victim);
            }
        }
    }

    private void EndQueueRaid(int index)
    {
        queuePatience[index] = .5f;
        queueRaids[index] = null;
        guests[index].ReturnToQueue();
    }

    private bool QueueRaidTargets(int target)
    {
        foreach (var raid in queueRaids)
            if (raid != null && raid.Target == target && raid.BiteUntil == 0f)
                return true;
        return false;
    }

    private void StartRaid(int index, int target, RaidReason reason, string note)
    {
        raider = index;
        raidTarget = target;
        raidReason = reason;
        raidBiteUntil = 0f;
        raidTravelUntil = Time.time + 10f;
        guestNotes[index] = note;
    }

    private int FindRaidTarget(int home, bool preferDining)
    {
        int best = -1;
        int bestScore = -1;
        for (int table = 0; table < tables.Length; table++)
        {
            if (table == home || round.IsTableDestroyed(table))
                continue;
            bool occupied = occupants[table] >= 0 && TableGuest(table).IsSeated;
            if (preferDining && !occupied)
                continue;
            int score = (occupied ? 3 : 0) + (preferDining && round.HasRequestedFood(table) ? 2 : 0) + 2 - round.DamageAt(table);
            if (score <= bestScore)
                continue;
            bestScore = score;
            best = table;
        }
        return best;
    }

    private void EndRaid()
    {
        var guest = guests[raider];
        if (raidReason == RaidReason.Anger)
        {
            anger[raider] = 0f;
            guest.ReturnToSeat();
        }
        else
        {
            queuePatience[raider] = 1f;
            guest.ReturnToQueue();
        }
        raider = -1;
    }

    private bool BiteTable(int target, int attacker, bool ownTable, bool destroy)
    {
        var first = round.FirstOrderAt(target);
        var second = round.SecondOrderAt(target);
        int previousDamage = round.DamageAt(target);
        if (!(ownTable ? round.TryBiteAt(target) : round.TryDamageFromVisitor(target, destroy)))
            return false;

        var table = tables[target];
        int damage = round.DamageAt(target);
        SetTableVisual(table, damage);
        guests[attacker].BiteTable();
        sound.PlayOneShot(breakSound, .85f);
        sound.PlayOneShot(biteSound, .8f);
        if (effects != null)
            effects.Wood(table.dishPoint.position);
        guestNotes[attacker] = damage == 3 ? "식탁을 다 먹었어!" : "식탁 한입!";
        string noticeText = damage == 3 ? "식탁이 통째로 사라졌어요" :
            damage == 2 ? "반대쪽 모서리가 사라졌어요" : "식탁 모서리가 사라졌어요";
        ShowNotice(noticeText + (previousDamage == 0 && !round.TablesDestroyed ? "  ·  -" + round.BitePenalty + "초" : ""), 2.4f);
        if (!round.IsTableDestroyed(target))
            return true;
        if (round.TablesDestroyed && UnityEngine.Random.value < chairBiteChance)
        {
            chairBiteGuest = attacker;
            chairBiteTable = target;
            chairBiteAt = Time.time + .60f;
            chairCrumbsAt = Time.time + 1.02f;
            chairBiteEnd = Time.time + 1.72f;
        }

        int displaced = occupants[target];
        occupants[target] = -1;
        spatDish[target] = RestaurantFood.None;
        if (displaced >= 0 && !guestServed[displaced] && !round.TablesDestroyed)
        {
            pendingFirst[displaced] = first;
            pendingSecond[displaced] = second;
            eating[displaced] = 0f;
            guestTables[displaced] = -1;
            queuePatience[displaced] = 1f;
            if (displaced == raider && raidReason == RaidReason.Anger)
            {
                anger[displaced] = 0f;
                angerAttackAt = 0f;
                raider = -1;
            }
            if (displaced == bitingGuest && !ownTable && biteEnd == 0f)
                bitingGuest = -1;
            var guest = guests[displaced];
            if (guest.IsSeated || guest.IsSittingDown)
                guest.LeaveSeat(table.guestPoint);
            bool followsUp = RestaurantShiftRules.AllowsGuestRaids(Day) && ownTable && attacker == displaced &&
                FindRaidTarget(target, false) >= 0;
            if (ownTable)
                followUpBite = followsUp;
            if (guest.HasEntered && !followsUp)
                guest.ReturnToQueue();
        }
        return true;
    }

    private void UpdateChairBite()
    {
        var guest = guests[chairBiteGuest];
        var table = tables[chairBiteTable];
        if (chairBiteAt > 0f && Time.time >= chairBiteAt)
        {
            chairBiteAt = 0f;
            if (guest.IsSeated || guest.IsSittingDown)
                guest.LeaveSeat(table.guestPoint);
            guest.SetModelVisible(true);
            guest.Face(table.chair.position);
            guest.BiteTable();
            ShowNotice("의자까지 한입!", 1.3f);
            guestNotes[chairBiteGuest] = "";
        }
        if (Time.time >= chairCrumbsAt && table.chair.gameObject.activeSelf)
        {
            effects.Wood(table.chair.position + Vector3.up * .32f);
            sound.PlayOneShot(breakSound, .65f);
            table.chair.gameObject.SetActive(false);
        }
        if (Time.time >= chairBiteEnd)
            chairBiteGuest = -1;
    }

    private static void SetTableVisual(Table table, int damage)
    {
        table.intact.SetActive(damage == 0);
        table.bitten.SetActive(damage == 1);
        table.twiceBitten.SetActive(damage == 2);
        if (table.floorCollider != null)
            table.floorCollider.enabled = damage < RestaurantRound.TableBiteLimit;
        if (table.floorObstacle != null)
            table.floorObstacle.enabled = damage < RestaurantRound.TableBiteLimit;
    }

    private static void PrepareTableVisual(Table table)
    {
        // 가구를 회전해도 온전한 모델과 파손 모델이 같은 좌표 기준을 사용하게 한다.
        Transform furniture = table.intact.transform.parent;
        string colliderName = table.intact.name + " collider";
        var colliderObject = furniture == null ? null : furniture.Find(colliderName);
        var fallback = colliderObject == null ? GameObject.Find(colliderName) : null;
        table.floorCollider = colliderObject != null ? colliderObject.GetComponent<Collider>() :
            fallback == null ? null : fallback.GetComponent<Collider>();
        if (furniture != null)
        {
            table.floorObstacle = furniture.GetComponent<UnityEngine.AI.NavMeshObstacle>();
            if (table.bitten.transform.parent != furniture)
                table.bitten.transform.SetParent(furniture, true);
        }
        var original = table.intact.GetComponentInChildren<MeshRenderer>(true);
        if (original != null)
            foreach (var renderer in table.bitten.GetComponentsInChildren<MeshRenderer>(true))
                renderer.sharedMaterial = original.sharedMaterial;
        table.twiceBitten = Instantiate(table.bitten, table.bitten.transform.parent, false);
        table.twiceBitten.name = table.intact.name + " — both corners eaten";
        var model = table.twiceBitten.transform;
        var left = model.Find("Remaining tabletop");
        var right = model.Find("Tabletop past the bite");
        if (left != null && right != null)
        {
            Bounds first = TabletopBounds(model, left);
            Bounds second = TabletopBounds(model, right);
            Bounds bounds = first;
            bounds.Encapsulate(second);
            int cutX = 0, cutZ = 0;
            for (int x = 0; x < 3; x += 2)
                for (int z = 0; z < 3; z += 2)
                {
                    var probe = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, x == 0 ? .08f : .92f),
                        bounds.center.y, Mathf.Lerp(bounds.min.z, bounds.max.z, z == 0 ? .08f : .92f));
                    if (!first.Contains(probe) && !second.Contains(probe))
                    {
                        cutX = x;
                        cutZ = z;
                    }
                }
            var mat = left.GetComponent<Renderer>().sharedMaterial;
            left.gameObject.SetActive(false);
            right.gameObject.SetActive(false);
            Vector3 cell = new Vector3(bounds.size.x / 3f, bounds.size.y, bounds.size.z / 3f);
            for (int x = 0; x < 3; x++)
                for (int z = 0; z < 3; z++)
                {
                    if (x == cutX && z == cutZ || x == 2 - cutX && z == 2 - cutZ)
                        continue;
                    var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    board.name = "Tabletop after the second bite";
                    board.transform.SetParent(model, false);
                    board.transform.localPosition = bounds.min + Vector3.Scale(cell, new Vector3(x + .5f, .5f, z + .5f));
                    board.transform.localScale = cell;
                    board.GetComponent<Renderer>().sharedMaterial = mat;
                    board.GetComponent<Collider>().enabled = false;
                }
        }
        table.twiceBitten.SetActive(false);
    }

    private static Bounds TabletopBounds(Transform model, Transform board)
    {
        Bounds mesh = board.GetComponent<MeshFilter>().sharedMesh.bounds;
        // 월드 축과 무관하게 상판 꼭짓점을 파손 모델의 로컬 좌표로 옮긴다.
        Matrix4x4 toModel = model.worldToLocalMatrix * board.localToWorldMatrix;
        var bounds = new Bounds(toModel.MultiplyPoint3x4(mesh.center), Vector3.zero);
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    bounds.Encapsulate(toModel.MultiplyPoint3x4(mesh.center +
                        Vector3.Scale(mesh.extents, new Vector3(x, y, z))));
        return bounds;
    }

    private void SyncDishes()
    {
        if (hasKitchen)
            SyncKitchenDishes();
        else for (int index = 0; index < dishes.Length; index++)
        {
            var food = (RestaurantFood)(index + 1);
            var model = dishes[index];
            model.SetActive(!round.WasServed(food));
            int table = round.FindTable(food);
            model.transform.position = round.Held == food ? heldPoint.position :
                table >= 0 ? tables[table].dishPoint.position : pickupPoints[index].position;
        }
        for (int table = 0; table < tables.Length; table++)
        {
            DisplayDish(tables[table].dirtyDish, round.HasDirtyDish(table), tables[table].dishPoint.position + Vector3.up * .025f);
            DisplayDish(carriedEmptyDishes[table], round.HeldDirtyTable == table, heldPoint.position);
        }
        SyncLitter();
    }

    private void CreateKitchenModels()
    {
        carriedModels = new GameObject[dishes.Length];
        shelfModels = new GameObject[ShelfCount, dishes.Length];
        platedModels = new GameObject[tables.Length, dishes.Length];
        spatModels = new GameObject[tables.Length, dishes.Length];
        var display = new GameObject("Kitchen Food Displays").transform;
        for (int food = 0; food < dishes.Length; food++)
        {
            carriedModels[food] = CopyDish(dishes[food], display);
            for (int shelf = 0; shelf < ShelfCount; shelf++)
                shelfModels[shelf, food] = CopyDish(dishes[food], display);
            for (int table = 0; table < tables.Length; table++)
            {
                platedModels[table, food] = CopyDish(dishes[food], display);
                spatModels[table, food] = CopyDish(dishes[food], display);
            }
        }
    }

    private static GameObject CopyDish(GameObject source, Transform display)
    {
        var copy = Instantiate(source);
        copy.transform.SetParent(display, true);
        foreach (var collider in copy.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        copy.SetActive(false);
        return copy;
    }

    private void SyncKitchenDishes()
    {
        for (int index = 0; index < dishes.Length; index++)
        {
            var food = (RestaurantFood)(index + 1);
            DisplayDish(dishes[index], kitchen.IsReady(index), pickupPoints[index].position);
            DisplayDish(carriedModels[index], round.Held == food, heldPoint.position);
            for (int shelf = 0; shelf < ShelfCount; shelf++)
            {
                var point = ShelfPoint(shelf);
                if (point != null)
                    DisplayDish(shelfModels[shelf, index], round.StoredAt(shelf) == food, point.position);
            }
            for (int table = 0; table < tables.Length; table++)
            {
                Vector3 spot = tables[table].dishPoint.position;
                DisplayDish(platedModels[table, index], round.FoodAt(table) == food, spot);
                float flight = 1f - Mathf.Clamp01((spitUntil[table] - Time.time) / .72f);
                Vector3 away = occupants[table] < 0 ? Vector3.back : (spot - TableGuest(table).transform.position).normalized;
                Vector3 toss = spot + away * (flight * .95f) + Vector3.up * (.52f * Mathf.Sin(flight * Mathf.PI));
                DisplayDish(spatModels[table, index], spatDish[table] == food && flight < 1f, toss);
            }
        }
    }

    private static void DisplayDish(GameObject dish, bool visible, Vector3 position)
    {
        dish.SetActive(visible);
        if (visible)
            dish.transform.position = position;
    }

    private static float FlatDistanceSquared(Vector3 first, Vector3 second)
    {
        float x = first.x - second.x;
        float z = first.z - second.z;
        return x * x + z * z;
    }

    internal static string FoodName(RestaurantFood food)
    {
        switch (food)
        {
            case RestaurantFood.Bread: return "빵";
            case RestaurantFood.Soup: return "수프";
            case RestaurantFood.Salad: return "샐러드";
            case RestaurantFood.MushroomSkewer: return "버섯 꼬치";
            default: return "없음";
        }
    }

    private bool IsTableReady(int table)
    {
        return occupants[table] >= 0 && TableGuest(table).IsSeated && !round.IsOrderComplete(table) && round.FirstOrderAt(table) != RestaurantFood.None;
    }

    private bool GuestHasLeft(int table) { return occupants[table] < 0 || TableGuest(table).HasLeftTable; }

    private RestaurantGuest TableGuest(int table)
    {
        return guests[occupants[table]];
    }

    private void ShowNotice(string text, float duration)
    {
        notice = text;
        noticeEnd = Time.time + duration;
    }

    private void Think(string text, float duration)
    {
        if (!tutorialDialogue)
            return;
        thought = text;
        thoughtUntil = Time.time + duration;
    }

    internal string PlayerThought()
    {
        return Time.time < thoughtUntil ? thought : null;
    }

    internal bool TryInteractionHint(out Vector3 target, out string label)
    {
        target = Vector3.zero;
        label = null;
        if (!HungryGuestsSettings.ShowInteractionHints || nearby < 0)
            return false;

        if (nearby == DoorSignStation)
        {
            target = shopStatusSign.transform.position + Vector3.up * .48f;
            label = round.State == RestaurantRoundState.Waiting ? "개점" : "폐점";
            return sceneCamera.IsOutside;
        }

        if (sceneCamera.IsOutside)
        {
            if (nearby == OutsideBagStation)
                return CleanupHint(out target, out label);
            if (nearby != 1 || round.HeldDirtyTable < 0)
                return false;
            target = trashPoint.position + Vector3.up * .7f;
            label = "비우기";
            return true;
        }

        if (IsRecipePrepStation(nearby))
            return RecipePrepHint(out target, out label);

        if (IsCleanupStation(nearby))
            return CleanupHint(out target, out label);

        int shelf = ShelfIndexForStation(nearby);
        if (shelf >= 0)
        {
            target = ShelfPoint(shelf).position;
            label = round.StoredAt(shelf) == RestaurantFood.None ? "보관" : "꺼내기";
            return true;
        }

        int table = nearby - pickupPoints.Length;
        if (round.State == RestaurantRoundState.Closing)
        {
            if (nearby == 0 && round.ClearedCount == guests.Length && !round.IsSignOpen && !round.CleanupPending)
            {
                target = closePoint.position + Vector3.up * 1.1f;
                label = "마감";
                return true;
            }
            else if (nearby == 1 && round.HeldDirtyTable >= 0)
                label = "비우기";
            else if (table >= 0 && round.HasFreeHands && round.HasDirtyDish(table) && CanReachDirtyPlate(table))
                label = "집기";
            else
                return false;
        }
        else if (table >= 0 && round.HasDirtyDish(table) && round.HasFreeHands && CanReachDirtyPlate(table))
            label = "집기";
        else if (table < 0)
        {
            if (round.HoldingCleanupItem)
                return false;
            RestaurantFood food = (RestaurantFood)(nearby + 1);
            bool emptyHands = round.Held == RestaurantFood.None;
            if (!hasKitchen && emptyHands && (round.WasServed(food) || round.FindTable(food) >= 0))
                return false;
            label = emptyHands ? "집기" : "반납";
            if (hasKitchen && emptyHands && !kitchen.IsReady(nearby))
            {
                int recipe;
                int step;
                TryGetCookingStep(nearby, out recipe, out step);
                label = CookingHint(recipe, step);
            }
        }
        else
        {
            bool emptyHands = round.Held == RestaurantFood.None;
            if (round.HoldingCleanupItem || round.HasDirtyDish(table) ||
                !IsTableReady(table) || emptyHands == (round.FoodAt(table) == RestaurantFood.None))
                return false;
            label = emptyHands ? "집기" : "놓기";
        }

        target = table >= 0 ? tables[table].dishPoint.position :
            round.State == RestaurantRoundState.Closing ? trashPoint.position + Vector3.up * .7f : StationPoint(nearby).position;
        return true;
    }

    internal string HudNotice()
    {
        if (round.State == RestaurantRoundState.Playing && bitingGuest >= 0 && biteEnd == 0f &&
            !round.HasRequestedFood(bitingTable))
        {
            float remaining = biteDeadline - Time.time;
            return guests[bitingGuest].GuestName + " 주의  ·  " +
                Mathf.Max(1, Mathf.CeilToInt(remaining)) + "초";
        }
        return Time.time < noticeEnd ? notice : null;
    }

}
