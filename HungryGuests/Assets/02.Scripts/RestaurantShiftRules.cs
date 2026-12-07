/// <summary>Introduces one group of service rules each day. Guest indexes are zero based.</summary>
public static class RestaurantShiftRules
{
    public static int GuestCount(int day)
    {
        switch (day)
        {
            case 1: return 2;
            case 2: return 4;
            case 3: return 6;
            case 4: return 8;
            case 5: return 10;
            case 6: return 12;
            default: return 14;
        }
    }

    public static bool OrdersTwoCourses(int day, int guest)
    {
        if (day <= 2)
            return false;
        if (day == 3)
            return guest == 2 || guest == 4;
        return guest % 2 == 0;
    }

    public static float SeatedPatienceSeconds(int day)
    {
        switch (day)
        {
            case 1: return 24f;
            case 2: return 32f;
            case 3: return 36f;
            case 4: return 40f;
            case 5: return 44f;
            case 6: return 48f;
            default: return 52f;
        }
    }

    public static bool AllowsGuestRaids(int day) { return day >= 4; }

    public const float GrudgePerIncident = .5f;
    public const float AngerWarningSeconds = 1.4f;
}
