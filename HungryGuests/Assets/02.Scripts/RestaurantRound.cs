using System;

public enum RestaurantFood { None, Bread, Soup, Salad, MushroomSkewer }
public enum RestaurantRoundState { Waiting, Playing, Won, Lost, Closing }

/// <summary>씬 오브젝트 없이 주문, 영업 시간, 파손, 마감 규칙을 관리한다.</summary>
public sealed class RestaurantRound
{
    private readonly RestaurantFood[] tables;
    private readonly RestaurantFood[] firstOrder;
    private readonly RestaurantFood[] secondOrder;
    private readonly bool[] served;
    private readonly bool[] seated;
    private readonly float[] waitingSeconds;
    private readonly int[] damage;
    private readonly bool[] completedFood = new bool[(int)RestaurantFood.MushroomSkewer];
    private readonly bool[] finalPlate;
    private readonly bool[] coursePlate;
    private readonly RestaurantFood[] shelves;
    private bool heldPlateCompletesTicket;
    private int destroyedTables;
    private bool customOrders;
    private bool kitchenCleanup;
    private int ticketTarget;
    private float patienceSeconds;
    public const float FullPatienceSeconds = 20f;
    public const int TableBiteLimit = 3;
    public float BitePenalty { get; private set; }

    public RestaurantFood Held { get; private set; }
    public RestaurantFood Stored { get { return StoredAt(0); } }
    public RestaurantRoundState State { get; private set; }
    public float TimeLeft { get; private set; }
    public int ServedCount { get; private set; }
    public int HeldDirtyTable { get; private set; }
    public int ClearedCount { get; private set; }
    public bool IsSignOpen { get; private set; }
    public bool ServiceStarted { get; private set; }
    public float OpenSeconds { get; private set; }
    public RestaurantWaste Waste { get; private set; }
    public bool HoldingLitter { get { return Waste.HeldLitter != RestaurantLitterKind.None; } }
    public bool LitterAppeared { get { return Waste.HasAppeared; } }
    public bool CleanupPending { get { return kitchenCleanup && Waste.Pending; } }
    public bool HoldingCleanupItem { get { return HeldDirtyTable >= 0 || HoldingLitter || Waste.HoldingBag; } }
    public bool HasFreeHands { get { return Held == RestaurantFood.None && !HoldingCleanupItem; } }
    public bool CanPrepFood { get { return State == RestaurantRoundState.Playing || kitchenCleanup && State == RestaurantRoundState.Waiting; } }
    public bool TablesDestroyed { get { return destroyedTables == tables.Length; } }
    public bool CanTurnTables { get { return customOrders || destroyedTables > 0; } }

    public RestaurantRound(int tableCount = 2, int shelfCount = 1)
    {
        tables = new RestaurantFood[tableCount];
        firstOrder = new RestaurantFood[tableCount];
        secondOrder = new RestaurantFood[tableCount];
        served = new bool[tableCount];
        seated = new bool[tableCount];
        waitingSeconds = new float[tableCount];
        damage = new int[tableCount];
        finalPlate = new bool[tableCount];
        coursePlate = new bool[tableCount];
        shelves = new RestaurantFood[shelfCount];
        Waste = new RestaurantWaste();
    }

    public void Begin()
    {
        Prepare();
        TryOpen();
    }

    public void Prepare(bool chooseOrdersAtSeat = false, float duration = 60f, float bitePenalty = 5f, int ticketCount = 2,
        bool useKitchenCleanup = false, float seatedPatience = FullPatienceSeconds)
    {
        Array.Clear(tables, 0, tables.Length);
        Array.Clear(served, 0, served.Length);
        Array.Clear(seated, 0, seated.Length);
        Array.Clear(waitingSeconds, 0, waitingSeconds.Length);
        Array.Clear(damage, 0, damage.Length);
        Array.Clear(completedFood, 0, completedFood.Length);
        Array.Clear(finalPlate, 0, finalPlate.Length);
        Array.Clear(secondOrder, 0, secondOrder.Length);
        Array.Clear(coursePlate, 0, coursePlate.Length);
        Waste.Reset();
        customOrders = chooseOrdersAtSeat;
        kitchenCleanup = useKitchenCleanup;
        patienceSeconds = Math.Max(1f, seatedPatience);
        ticketTarget = chooseOrdersAtSeat ? Math.Max(tables.Length, ticketCount) : tables.Length;
        for (int table = 0; table < tables.Length; table++)
            firstOrder[table] = customOrders ? RestaurantFood.None : OrderFor(table);
        Held = RestaurantFood.None;
        Array.Clear(shelves, 0, shelves.Length);
        destroyedTables = 0;
        HeldDirtyTable = -1;
        heldPlateCompletesTicket = false;
        ServedCount = 0;
        ClearedCount = 0;
        TimeLeft = Math.Max(1f, duration);
        BitePenalty = Math.Max(0f, bitePenalty);
        IsSignOpen = false;
        ServiceStarted = false;
        OpenSeconds = 0f;
        State = RestaurantRoundState.Waiting;
    }

    public bool TryOpen()
    {
        if (State != RestaurantRoundState.Waiting || TimeLeft == 0f)
            return false;
        State = RestaurantRoundState.Playing;
        IsSignOpen = true;
        return true;
    }

    public void SeatGuest(RestaurantFood order)
    {
        if (order != RestaurantFood.None)
            SeatGuest(TableFor(order));
    }

    public void SeatGuest(int table)
    {
        if (State != RestaurantRoundState.Playing)
            return;
        seated[table] = true;
        ServiceStarted = true;
    }

    public void AssignOrder(int table, RestaurantFood first, RestaurantFood second)
    {
        firstOrder[table] = first;
        secondOrder[table] = second;
        waitingSeconds[table] = 0f;
    }

    public void ChooseOrder(int table, RestaurantFood first, RestaurantFood second)
    {
        if (!customOrders || !seated[table] || served[table] || firstOrder[table] != RestaurantFood.None || first == RestaurantFood.None)
            return;
        firstOrder[table] = first;
        secondOrder[table] = second;
    }

    public RestaurantFood FirstOrderAt(int table) { return firstOrder[table]; }
    public RestaurantFood SecondOrderAt(int table) { return secondOrder[table]; }

    public bool TryChangeOrder(int table, RestaurantFood replacement)
    {
        if (!customOrders || State != RestaurantRoundState.Playing || !seated[table] || served[table] ||
            firstOrder[table] == RestaurantFood.None || replacement == RestaurantFood.None ||
            replacement == firstOrder[table] || replacement == secondOrder[table] || tables[table] != RestaurantFood.None || coursePlate[table])
            return false;
        firstOrder[table] = replacement;
        return true;
    }
    public bool IsOrderComplete(int table) { return served[table]; }

    public bool HasRequestedFood(int table)
    {
        var food = tables[table];
        return food != RestaurantFood.None && (food == firstOrder[table] || food == secondOrder[table]);
    }

    public RestaurantFood FoodAt(int table) { return tables[table]; }
    public static RestaurantFood OrderFor(int table) { return (RestaurantFood)(table + 1); }
    public static int TableFor(RestaurantFood order) { return (int)order - 1; }
    public bool WasServed(RestaurantFood food) { return food != RestaurantFood.None && completedFood[TableFor(food)]; }
    public int FindTable(RestaurantFood food) { return Array.IndexOf(tables, food); }
    public int DamageAt(int table) { return damage[table]; }
    public bool IsTableBitten(int table) { return damage[table] > 0; }
    public bool IsTableDestroyed(int table) { return damage[table] == TableBiteLimit; }
    public float PatienceAt(int table) { return Math.Max(0f, 1f - waitingSeconds[table] / patienceSeconds); }
    public void ReducePatience(int table, float fraction)
    {
        waitingSeconds[table] = Math.Min(patienceSeconds, waitingSeconds[table] + fraction * patienceSeconds);
    }
    public bool HasDirtyDish(int table) { return coursePlate[table] || finalPlate[table]; }
    public bool NeedsCoursePlate(int table) { return coursePlate[table]; }
    public bool HasOrderAtTable(RestaurantFood order)
    {
        return order != RestaurantFood.None && tables[TableFor(order)] == order;
    }

    public bool TryTake(RestaurantFood food)
    {
        if (!CanPrepFood || !HasFreeHands ||
            food == RestaurantFood.None || !customOrders && (WasServed(food) || FindTable(food) >= 0))
            return false;
        Held = food;
        return true;
    }

    public bool ReturnHeld()
    {
        if (!CanPrepFood || Held == RestaurantFood.None)
            return false;
        Held = RestaurantFood.None;
        return true;
    }

    public bool TryDiscardFood()
    {
        if (!kitchenCleanup || Held == RestaurantFood.None || !CanPrepFood && State != RestaurantRoundState.Closing)
            return false;
        Held = RestaurantFood.None;
        return true;
    }

    public bool TryUseTable(int table)
    {
        if (State != RestaurantRoundState.Playing || HoldingCleanupItem || IsTableDestroyed(table) || HasDirtyDish(table))
            return false;
        var placed = tables[table];
        // 손과 식탁 중 한쪽만 비었을 때 음식을 옮긴다. 두 음식의 맞교환은 허용하지 않는다.
        if ((Held == RestaurantFood.None) == (placed == RestaurantFood.None))
            return false;
        tables[table] = Held;
        Held = placed;
        return true;
    }

    public RestaurantFood StoredAt(int shelf)
    {
        return shelf >= 0 && shelf < shelves.Length ? shelves[shelf] : RestaurantFood.None;
    }

    public bool TryUseShelf(int shelf = 0)
    {
        if (shelf < 0 || shelf >= shelves.Length || !CanPrepFood || HoldingCleanupItem)
            return false;
        var meal = shelves[shelf];
        if ((Held == RestaurantFood.None) == (meal == RestaurantFood.None))
            return false;
        shelves[shelf] = Held;
        Held = meal;
        return true;
    }

    public bool TryServe(RestaurantFood food, int table)
    {
        if (State != RestaurantRoundState.Playing || served[table] || coursePlate[table] || food != tables[table] || !HasRequestedFood(table))
            return false;
        tables[table] = RestaurantFood.None;
        // 어느 요리부터 먹든 남은 요리는 첫 주문 칸에 유지한다.
        if (firstOrder[table] == food)
            firstOrder[table] = secondOrder[table];
        secondOrder[table] = RestaurantFood.None;
        if (firstOrder[table] != RestaurantFood.None)
        {
            coursePlate[table] = kitchenCleanup;
            waitingSeconds[table] = 0f;
            return true;
        }
        served[table] = true;
        finalPlate[table] = true;
        if (!customOrders)
            completedFood[TableFor(food)] = true;
        ServedCount++;
        if (ServedCount == ticketTarget)
        {
            if (!kitchenCleanup)
                Held = RestaurantFood.None;
            State = RestaurantRoundState.Closing;
        }
        return true;
    }

    public RestaurantFood TryRejectFood(int table)
    {
        if (!customOrders || firstOrder[table] == RestaurantFood.None || HasRequestedFood(table))
            return RestaurantFood.None;
        var food = tables[table];
        tables[table] = RestaurantFood.None;
        return food;
    }

    public bool TryCollectDish(int table)
    {
        if (!CanClean || !HasFreeHands || !HasDirtyDish(table))
            return false;
        // 마지막 접시인지 손에 든 상태에 기록한다. 씻을 때는 같은 식탁에 새 손님이 앉아 있을 수 있다.
        HeldDirtyTable = table;
        heldPlateCompletesTicket = finalPlate[table];
        finalPlate[table] = false;
        coursePlate[table] = false;
        return true;
    }

    public bool TryEmptyDish()
    {
        if (!CanClean || HeldDirtyTable < 0)
            return false;
        if (heldPlateCompletesTicket)
            ClearedCount++;
        heldPlateCompletesTicket = false;
        HeldDirtyTable = -1;
        return true;
    }

    public int TryDropLitter(RestaurantLitterKind kind)
    {
        return kitchenCleanup && CanClean ? Waste.Add(kind) : -1;
    }

    public bool TryCollectLitter(int slot)
    {
        return CanClean && HasFreeHands && Waste.TryPickUp(slot);
    }

    public bool TryDiscardLitter()
    {
        return CanClean && Waste.TryFillBin();
    }

    public bool TryTakeTrashBag() { return CanClean && HasFreeHands && Waste.TryTakeBag(); }
    public bool TryDiscardTrashBag() { return CanClean && Waste.TryEmptyOutside(); }

    private bool CanClean { get { return State == RestaurantRoundState.Closing || CanTurnTables && State == RestaurantRoundState.Playing; } }

    public bool TurnTable(int table)
    {
        if (!CanTurnTables || State != RestaurantRoundState.Playing || IsTableDestroyed(table) || !served[table] || finalPlate[table])
            return false;
        served[table] = false;
        seated[table] = false;
        waitingSeconds[table] = 0f;
        return true;
    }

    public bool TryClose()
    {
        if (State != RestaurantRoundState.Closing || IsSignOpen || ClearedCount != ticketTarget || CleanupPending)
            return false;
        State = RestaurantRoundState.Won;
        return true;
    }

    public bool TryCloseSign()
    {
        if (State != RestaurantRoundState.Closing || !IsSignOpen)
            return false;
        IsSignOpen = false;
        return true;
    }

    public void Advance(float seconds)
    {
        if (State != RestaurantRoundState.Playing)
            return;
        float step = Math.Max(0f, seconds);
        // 조작 안내는 개점부터 시간을 세고, 영업 제한 시간은 첫 손님이 앉은 뒤부터 줄어든다.
        OpenSeconds += step;
        if (!ServiceStarted)
            return;
        float elapsed = Math.Min(TimeLeft, step);
        Waste.Advance(elapsed);
        float roomPatience = Waste.PatienceMultiplier;
        for (int table = 0; table < waitingSeconds.Length; table++)
            if (seated[table] && firstOrder[table] != RestaurantFood.None && !HasRequestedFood(table))
                waitingSeconds[table] += elapsed * roomPatience * (1f + .5f * damage[table]);
        SpendTime(elapsed);
    }

    private void SpendTime(float seconds)
    {
        TimeLeft = Math.Max(0f, TimeLeft - seconds);
        if (TimeLeft == 0)
        {
            State = RestaurantRoundState.Lost;
            IsSignOpen = false;
        }
    }

    public bool CanWarnAboutBite(RestaurantFood order)
    {
        return order != RestaurantFood.None && CanWarnAt(TableFor(order));
    }

    public bool CanWarnAt(int table)
    {
        return State == RestaurantRoundState.Playing && seated[table] && firstOrder[table] != RestaurantFood.None &&
            !IsTableDestroyed(table) && !HasRequestedFood(table) && !coursePlate[table] && waitingSeconds[table] >= patienceSeconds;
    }

    public bool TryBreakCoursePlate(int table, float extraPatience = 0f)
    {
        if (State != RestaurantRoundState.Playing || !seated[table] || !coursePlate[table] || waitingSeconds[table] < patienceSeconds)
            return false;
        coursePlate[table] = false;
        // 저장하는 값은 기다린 시간이다. 남은 인내심을 회복하려면 이 값을 줄인다.
        waitingSeconds[table] = patienceSeconds * Math.Max(0f, .70f - extraPatience);
        return true;
    }

    public bool TryBiteTable(RestaurantFood order, int table)
    {
        return order != RestaurantFood.None && table == TableFor(order) && TryBiteAt(table);
    }

    public bool TryBiteAt(int table)
    {
        if (!CanWarnAt(table))
            return false;
        waitingSeconds[table] = patienceSeconds * .5f;
        DamageTable(table, 1);
        return true;
    }

    public bool TryDamageFromVisitor(int table, bool destroy)
    {
        if (State != RestaurantRoundState.Playing || IsTableDestroyed(table))
            return false;
        DamageTable(table, destroy ? TableBiteLimit : 1);
        return true;
    }

    private void DamageTable(int table, int bites)
    {
        bool firstBite = !IsTableBitten(table);
        damage[table] = Math.Min(TableBiteLimit, damage[table] + bites);
        if (IsTableDestroyed(table))
        {
            destroyedTables++;
            tables[table] = RestaurantFood.None;
            firstOrder[table] = secondOrder[table] = RestaurantFood.None;
            seated[table] = false;
            coursePlate[table] = false;
            if (finalPlate[table])
            {
                finalPlate[table] = false;
                ClearedCount++;
            }
            if (TablesDestroyed)
            {
                IsSignOpen = false;
                State = RestaurantRoundState.Lost;
                return;
            }
        }
        // 시간 페널티는 식탁마다 첫 파손에 한 번 적용한다.
        if (firstBite)
            SpendTime(BitePenalty);
    }
}
