using System;

public enum RestaurantFood { None, Bread, Soup }
public enum RestaurantRoundState { Waiting, Playing, Won, Lost }

public sealed class RestaurantRound
{
    private readonly RestaurantFood[] tables = new RestaurantFood[2];
    private readonly bool[] served = new bool[3];
    private bool tableBitten;

    public RestaurantFood Held { get; private set; }
    public RestaurantRoundState State { get; private set; }
    public float TimeLeft { get; private set; }
    public int ServedCount { get; private set; }

    public void Begin()
    {
        Array.Clear(tables, 0, tables.Length);
        Array.Clear(served, 0, served.Length);
        tableBitten = false;
        Held = RestaurantFood.None;
        ServedCount = 0;
        TimeLeft = 60f;
        State = RestaurantRoundState.Playing;
    }

    public RestaurantFood FoodAt(int table) { return tables[table]; }
    public bool WasServed(RestaurantFood food) { return served[(int)food]; }
    public int FindTable(RestaurantFood food) { return Array.IndexOf(tables, food); }

    public bool TryTake(RestaurantFood food)
    {
        if (State != RestaurantRoundState.Playing || Held != RestaurantFood.None ||
            food == RestaurantFood.None || WasServed(food) || FindTable(food) >= 0)
            return false;
        Held = food;
        return true;
    }

    public bool ReturnHeld()
    {
        if (State != RestaurantRoundState.Playing || Held == RestaurantFood.None)
            return false;
        Held = RestaurantFood.None;
        return true;
    }

    public bool TryUseTable(int table)
    {
        if (State != RestaurantRoundState.Playing)
            return false;
        var placed = tables[table];
        if ((Held == RestaurantFood.None) == (placed == RestaurantFood.None))
            return false;
        tables[table] = Held;
        Held = placed;
        return true;
    }

    public bool TryServe(RestaurantFood food, int table)
    {
        if (State != RestaurantRoundState.Playing || food == RestaurantFood.None ||
            tables[table] != food || WasServed(food))
            return false;
        tables[table] = RestaurantFood.None;
        served[(int)food] = true;
        ServedCount++;
        if (ServedCount == 2)
            State = RestaurantRoundState.Won;
        return true;
    }

    public void Advance(float seconds)
    {
        if (State != RestaurantRoundState.Playing)
            return;
        TimeLeft = Math.Max(0, TimeLeft - Math.Max(0, seconds));
        if (TimeLeft == 0)
            State = RestaurantRoundState.Lost;
    }

    public bool TryBiteTable()
    {
        if (State != RestaurantRoundState.Playing || tableBitten || TimeLeft > 40f)
            return false;
        tableBitten = true;
        Advance(5f);
        return true;
    }
}
