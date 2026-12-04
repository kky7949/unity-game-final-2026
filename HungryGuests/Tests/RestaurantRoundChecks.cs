using System;

internal static class RestaurantRoundChecks
{
    private static void Main()
    {
        var round = new RestaurantRound();
        Assert(!round.TryTake(RestaurantFood.Bread), "Food is unavailable before starting");
        round.Begin();
        Assert(round.TimeLeft == 60f, "A new round starts with 60 seconds");
        Assert(round.TryTake(RestaurantFood.Bread), "Bread can be collected");
        Assert(!round.TryTake(RestaurantFood.Soup), "Only one dish can be carried");
        Assert(round.TryUseTable(0), "Bread can be placed");
        Assert(round.TryTake(RestaurantFood.Soup), "Soup can be collected");
        Assert(!round.TryUseTable(0), "An occupied table rejects the carried dish");
        Assert(round.TryUseTable(1), "Soup can be placed on the other table");
        Assert(!round.TryServe(RestaurantFood.Bread, 1), "The wrong dish cannot fulfil an order");
        Assert(round.TryServe(RestaurantFood.Bread, 0), "Bread order is fulfilled");
        Assert(!round.TryTake(RestaurantFood.Bread), "A completed order remains completed");
        round.Advance(20f);
        Assert(round.TryBiteTable(), "Waiting guest bites at 20 seconds");
        Assert(round.TimeLeft == 35f, "The bite costs five seconds");
        Assert(!round.TryBiteTable(), "A round has one table bite");
        Assert(round.TryServe(RestaurantFood.Soup, 1), "Soup order is fulfilled");
        Assert(round.State == RestaurantRoundState.Won, "Both orders win the round");
        round.Begin();
        Assert(round.TimeLeft == 60f && round.ServedCount == 0 && round.FoodAt(1) == RestaurantFood.None,
            "Restart completely resets the round");
        round.Advance(60f);
        Assert(round.State == RestaurantRoundState.Lost && !round.TryTake(RestaurantFood.Bread),
            "Time expiration ends the round");
        Console.WriteLine("Restaurant round checks passed.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
