// 카드 종류는 발견 기록의 비트 위치로도 쓰인다. 새 카드는 목록 끝에 추가한다.
public enum RestaurantPerk
{
    None, QuickStep, FastCooking, TableBracing, ExtraWarning, WarmWelcome, Overtime,
    SeatedPatience, LightLoad, CalmGuests, SureFooted, QuickTurnover, SecondHelping, LongReach, SpareApron
}

/// <summary>일차가 바뀌어도 유지할 카드, 목숨, 마감 기록을 관리한다.</summary>
public static class HungryGuestsJourney
{
    public const int TotalDays = 7;
    public const int PlayableDays = 7;
    public const int StartingLives = 2;
    public const int OfferCount = 3;
    public const int MaxCards = 7;
    public const int FirstLateRewardDay = 4;
    public const int LongReachCentimetersPerLevel = 20;
    private const int SecondUpgradeChance = 30;
    private const int LateQuickStepChance = 35;
    private const int DisabledRoll = 100;
    // 시작 난수의 범위를 후보 수와 보유 카드 수의 배수로 맞춰 특정 시작 위치에 치우치지 않게 한다.
    private const int LateRewardStartRange = 840;
    private static int lives = StartingLives;
    public static int Lives { get { return lives; } }
    public static int MaxLives { get { return StartingLives + PerkLevel(RestaurantPerk.SpareApron); } }
    public static int CompletedDays { get; private set; }
    private static readonly RestaurantPerk[] offers = new RestaurantPerk[OfferCount];
    private static readonly RestaurantPerk[] collected = new RestaurantPerk[MaxCards];
    private static int rewardDay;
    public static RestaurantPerk CollectedPerk { get { return collected[0]; } }
    public static int SelectionCount { get; private set; }
    public static bool AwaitingReward { get; private set; }
    private static readonly RestaurantPerk[] OpeningPerks =
    {
        RestaurantPerk.QuickStep, RestaurantPerk.ExtraWarning, RestaurantPerk.TableBracing,
        RestaurantPerk.WarmWelcome, RestaurantPerk.Overtime
    };
    private static readonly RestaurantPerk[] LatePerks =
    {
        RestaurantPerk.SeatedPatience, RestaurantPerk.LightLoad, RestaurantPerk.CalmGuests,
        RestaurantPerk.SureFooted, RestaurantPerk.QuickTurnover, RestaurantPerk.SecondHelping,
        RestaurantPerk.LongReach, RestaurantPerk.SpareApron
    };
    public static int OpeningPoolSize { get { return OpeningPerks.Length; } }

    public static int RewardStartRange(int day)
    {
        return day >= FirstLateRewardDay ? LateRewardStartRange : OpeningPoolSize;
    }

    public static void StartJourney()
    {
        CompletedDays = 0;
        lives = StartingLives;
        rewardDay = 0;
        SelectionCount = 0;
        AwaitingReward = false;
        System.Array.Clear(collected, 0, collected.Length);
        System.Array.Clear(offers, 0, offers.Length);
    }

    public static void LoseLife() { lives = System.Math.Max(0, lives - 1); }

    public static void Complete(int day, int randomStart, int randomOffset, int upgradeRoll = DisabledRoll, int speedRoll = DisabledRoll)
    {
        CompletedDays = System.Math.Max(CompletedDays, day);
        // 같은 일차의 보상 화면을 다시 열어도 이전 후보와 선택 상태를 유지한다.
        if (!HasReward(day) || day <= rewardDay || AwaitingReward)
            return;
        rewardDay = day;
        AwaitingReward = true;
        System.Array.Clear(offers, 0, offers.Length);
        if (day >= FirstLateRewardDay)
        {
            DealLatePerks(randomStart, randomOffset, upgradeRoll, speedRoll);
            return;
        }
        int dealt = 0;
        for (int index = 0; index < OpeningPerks.Length && dealt < OfferCount; index++)
        {
            var perk = OpeningPerks[(randomStart + randomOffset * index) % OpeningPerks.Length];
            if (day == 3 && perk == RestaurantPerk.Overtime)
                perk = RestaurantPerk.FastCooking;
            if (!HasPerk(perk))
                offers[dealt++] = perk;
        }
    }

    private static void DealLatePerks(int randomStart, int randomOffset, int upgradeRoll, int speedRoll)
    {
        int dealt = 0;
        // 강화할 수 있는 카드를 최대 두 장 먼저 넣어 새 카드가 들어갈 자리를 한 칸 남긴다.
        int upgradeSlots = upgradeRoll < SecondUpgradeChance ? 2 : 1;
        for (int index = 0; index < SelectionCount && dealt < upgradeSlots; index++)
        {
            var perk = collected[(randomStart + index) % SelectionCount];
            if (CanUpgrade(perk) && System.Array.IndexOf(offers, perk) < 0)
                offers[dealt++] = perk;
        }
        // 이동 카드 미보유자는 새 카드 자리에만 빠른 걸음을 받을 수 있다.
        if (speedRoll < LateQuickStepChance && !HasPerk(RestaurantPerk.QuickStep))
            offers[dealt++] = RestaurantPerk.QuickStep;
        // 배열을 정방향이나 역방향으로 한 바퀴 돌아 아직 보유하지 않은 카드로 채운다.
        int step = randomOffset % 2 == 0 ? LatePerks.Length - 1 : 1;
        dealt = DealUnownedPerks(LatePerks, dealt, randomStart, step);
        if (dealt < OfferCount && !HasPerk(RestaurantPerk.FastCooking))
            offers[dealt++] = RestaurantPerk.FastCooking;
        DealUnownedPerks(OpeningPerks, dealt, randomStart, randomOffset);
    }

    private static int DealUnownedPerks(RestaurantPerk[] pool, int dealt, int randomStart, int stride)
    {
        for (int index = 0; index < pool.Length && dealt < OfferCount; index++)
        {
            var perk = pool[(randomStart + stride * index) % pool.Length];
            if (!HasPerk(perk) && System.Array.IndexOf(offers, perk) < 0)
                offers[dealt++] = perk;
        }
        return dealt;
    }

    private static bool CanUpgrade(RestaurantPerk perk)
    {
        if (perk == RestaurantPerk.TableBracing)
            return PerkLevel(perk) < 3;
        if (perk == RestaurantPerk.LightLoad || perk == RestaurantPerk.SureFooted ||
            perk == RestaurantPerk.QuickTurnover || perk == RestaurantPerk.SecondHelping ||
            perk == RestaurantPerk.LongReach || perk == RestaurantPerk.SpareApron)
            return PerkLevel(perk) < 2;
        return true;
    }

    public static bool HasReward(int day) { return day == 1 || day >= 3 && day <= 6; }
    public static int RewardPickCount(int day)
    {
        if (!HasReward(day))
            return 0;
        return day == 4 || day == 6 ? 2 : 1;
    }
    public static int AvailableDay { get { return System.Math.Min(PlayableDays, CompletedDays + 1); } }

    public static RestaurantPerk Offer(int index) { return offers[index]; }
    public static RestaurantPerk CardAt(int index) { return collected[index]; }
    public static bool HasPerk(RestaurantPerk perk) { return PerkLevel(perk) > 0; }

    public static int PerkLevel(RestaurantPerk perk)
    {
        if (perk == RestaurantPerk.None)
            return 0;
        int level = 0;
        for (int index = 0; index < SelectionCount; index++)
            if (collected[index] == perk)
                level++;
        return level;
    }

    public static bool Select(int index)
    {
        if (!AwaitingReward || RewardPickCount(rewardDay) != 1 || !CanCollect(index) || SelectionCount >= collected.Length)
            return false;
        Collect(index);
        AwaitingReward = false;
        return true;
    }

    public static bool SelectPair(int first, int second)
    {
        if (!AwaitingReward || RewardPickCount(rewardDay) != 2 || first == second ||
            !CanCollect(first) || !CanCollect(second) || SelectionCount > collected.Length - 2)
            return false;
        // 두 선택을 모두 검사한 뒤에만 지급한다. 한 장이 잘못된 경우 다른 장의 능력도 바뀌지 않는다.
        Collect(first);
        Collect(second);
        AwaitingReward = false;
        return true;
    }

    private static bool CanCollect(int index)
    {
        return index >= 0 && index < offers.Length && offers[index] != RestaurantPerk.None;
    }

    private static void Collect(int index)
    {
        var perk = offers[index];
        collected[SelectionCount++] = perk;
        // 카드가 최대 목숨도 늘리므로 새로 열린 칸 하나를 채워 준다.
        if (perk == RestaurantPerk.SpareApron)
            lives++;
    }

    public static string SceneForDay(int day)
    {
        switch (day)
        {
            case 1: return "HungryGuests";
            case 2: return "Stage2Kitchen";
            case 3: return "Stage3SetMenus";
            case 4: return "Stage4DinnerRush";
            case 5: return "Stage5ExpandedKitchen";
            case 6: return "Stage6GrandDining";
            case 7: return "Stage7FinalService";
            default: return null;
        }
    }
}
