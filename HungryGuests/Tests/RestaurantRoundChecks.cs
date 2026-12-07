using System;

internal static class RestaurantRoundChecks
{
    private static void Main()
    {
        var round = new RestaurantRound();
        Assert(!round.TryTake(RestaurantFood.Bread), "Food is unavailable before starting");
        round.Prepare();
        round.Advance(30f);
        Assert(round.State == RestaurantRoundState.Waiting && round.TimeLeft == 60f &&
            !round.TryTake(RestaurantFood.Bread) && !round.CanWarnAboutBite(RestaurantFood.Bread),
            "Preparation leaves the clock, guests and service interactions waiting");
        Assert(round.TryOpen() && round.State == RestaurantRoundState.Playing && !round.TryOpen(),
            "The counter opens exactly once per shift");
        Assert(round.IsSignOpen && !round.TryCloseSign(), "The sign stays open during service");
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
        Assert(round.TryServe(RestaurantFood.Soup, 1), "Soup order is fulfilled");
        Assert(round.State == RestaurantRoundState.Closing, "Both orders open closing before the win");
        CheckClosing(round);
        OpenWithBothGuests(round);
        Assert(round.TimeLeft == 60f && round.ServedCount == 0 && round.FoodAt(1) == RestaurantFood.None &&
            round.HeldDirtyTable == -1 && round.ClearedCount == 0,
            "Restart completely resets the round");
        round.Advance(60f);
        Assert(round.State == RestaurantRoundState.Lost && !round.TryTake(RestaurantFood.Bread),
            "Time expiration ends the round");
        CheckTableAttacks();
        CheckTableDestruction();
        CheckServiceWithOneTable();
        CheckExpandedKitchen();
        CheckLives();
        CheckAssignedTables();
        CheckSeatTiming();
        CheckKitchenMenu();
        CheckKitchenTurnover();
        CheckExtraShelves();
        CheckJourney();
        CheckQuickStepOffers();
        CheckDoubleRewardsAndUpgradeOdds();
        CheckLateQuickStepAndPlayerStats();
        CheckVariedJourneyRewards();
        CheckDifficultyRamp();
        Console.WriteLine("Restaurant round checks passed.");
    }

    private static void CheckExtraShelves()
    {
        var round = new RestaurantRound(4, 3);
        round.Prepare(true, 300f, 5f, 12, true);
        Assert(round.TryTake(RestaurantFood.Bread) && round.TryUseShelf(0) &&
            round.TryTake(RestaurantFood.Soup) && round.TryUseShelf(1) &&
            round.TryTake(RestaurantFood.MushroomSkewer) && round.TryUseShelf(2),
            "three shelves can store different finished dishes before opening");
        Assert(round.StoredAt(0) == RestaurantFood.Bread && round.StoredAt(2) == RestaurantFood.MushroomSkewer &&
            round.TryUseShelf(1) && round.Held == RestaurantFood.Soup &&
            round.StoredAt(1) == RestaurantFood.None && !round.TryUseShelf(2) && !round.TryUseShelf(3),
            "a shelf only changes when its own dish is placed or picked up");
        round.Prepare(true, 300f, 5f, 12, true);
        Assert(round.StoredAt(0) == RestaurantFood.None && round.StoredAt(2) == RestaurantFood.None,
            "retry clears all prepared food without removing the shelves");
    }

    private static void CheckDifficultyRamp()
    {
        var expected = new[] { 0, 0, 2, 4, 5, 6, 7 };
        for (int day = 1; day <= 7; day++)
        {
            int count = 0;
            for (int guest = 0; guest < RestaurantShiftRules.GuestCount(day); guest++)
                if (RestaurantShiftRules.OrdersTwoCourses(day, guest))
                    count++;
            Assert(RestaurantShiftRules.GuestCount(day) == day * 2 && count == expected[day - 1],
                "guest count and course complexity increase by day");
            Assert(RestaurantShiftRules.AllowsGuestRaids(day) == (day >= 4), "anger attacks continue in the expanded restaurant");
        }
        var round = new RestaurantRound();
        round.Prepare(true, 180f, 5f, 4, true, RestaurantShiftRules.SeatedPatienceSeconds(2));
        round.TryOpen();
        round.SeatGuest(0);
        round.ChooseOrder(0, RestaurantFood.Bread, RestaurantFood.None);
        round.Advance(24f);
        Assert(!round.CanWarnAt(0) && round.PatienceAt(0) == .25f, "Day 2 gives a quarter of its patience margin at 24 seconds");
        round.Advance(8f);
        Assert(round.CanWarnAt(0), "the first cooking day warns only after 32 seconds");

        var expanded = new RestaurantRound(5);
        expanded.Prepare(true, 520f, 5f, 14, true, RestaurantShiftRules.SeatedPatienceSeconds(7));
        expanded.TryOpen();
        expanded.SeatGuest(4);
        expanded.ChooseOrder(4, RestaurantFood.MushroomSkewer, RestaurantFood.Salad);
        Assert(expanded.TryTake(RestaurantFood.MushroomSkewer) && expanded.TryUseTable(4) &&
            expanded.TryServe(RestaurantFood.MushroomSkewer, 4) && expanded.FirstOrderAt(4) == RestaurantFood.Salad &&
            expanded.NeedsCoursePlate(4), "the new dish is served at the fifth table and still requires plate turnover");
    }

    private static void CheckClosing(RestaurantRound round)
    {
        float remaining = round.TimeLeft;
        round.Advance(90f);
        Assert(round.TimeLeft == remaining, "Service time stays fixed during closing");
        Assert(round.HasDirtyDish(0) && round.HasDirtyDish(1), "Both guests leave dishes");
        Assert(!round.TryClose(), "The counter cannot close with dirty tables");
        Assert(round.TryCollectDish(0) && !round.TryCollectDish(1), "Only one dirty dish may be held");
        Assert(round.TryEmptyDish() && !round.HasDirtyDish(0), "The bin clears the carried dish");
        Assert(round.TryCollectDish(1) && round.TryEmptyDish(), "The second dish can be cleared");
        Assert(!round.TryClose(), "Clean tables alone cannot finish the shift with an open sign");
        Assert(round.TryCloseSign() && !round.IsSignOpen && !round.TryCloseSign(), "The sign can be closed once during cleanup");
        Assert(round.TryClose() && round.State == RestaurantRoundState.Won, "The counter closes after cleanup and the sign is closed");
    }

    private static void CheckAssignedTables()
    {
        var round = new RestaurantRound();
        OpenWithBothGuests(round);
        round.Advance(20f);
        Assert(round.TryTake(RestaurantFood.Bread) && round.TryUseTable(1), "Wrong food can be placed and recovered");
        Assert(!round.TryServe(RestaurantFood.Bread, 1), "Slime cannot eat food on the skeleton's table");
        Assert(round.TryUseTable(1) && round.TryUseTable(0), "The player can move bread to the slime's table");
        Assert(!round.TryBiteTable(RestaurantFood.Bread, 0) && round.TimeLeft == 40f,
            "Correct placement prevents a bite before the guest has finished eating");
        Assert(round.TryUseTable(0), "Bread can be removed before eating");
        Assert(round.CanWarnAboutBite(RestaurantFood.Bread), "Removing correct food preserves the guest's elapsed wait");
        Assert(!round.TryBiteTable(RestaurantFood.Bread, 1), "The guest can only attack its assigned table");
    }

    private static void CheckTableAttacks()
    {
        var round = new RestaurantRound();
        OpenWithBothGuests(round);
        round.Advance(19f);
        Assert(!round.CanWarnAboutBite(RestaurantFood.Bread), "No warning before 20 seconds");
        Assert(round.TryTake(RestaurantFood.Bread) && round.TryUseTable(0) && round.TryUseTable(0),
            "Temporarily placing bread still leaves the order waiting");
        round.Advance(1f);
        Assert(round.CanWarnAboutBite(RestaurantFood.Bread) && round.TimeLeft == 40f,
            "Warning uses elapsed waiting time and costs no time");
        Assert(round.TryUseTable(0) && round.TryServe(RestaurantFood.Bread, 0), "The warned guest can eat");
        Assert(!round.CanWarnAboutBite(RestaurantFood.Bread) && !round.TryBiteTable(RestaurantFood.Bread, 0),
            "Serving the warned guest prevents the attack");
        Assert(!round.IsTableBitten(0) && round.TimeLeft == 40f, "Cancelled attack leaves the table and timer alone");
        Assert(round.CanWarnAboutBite(RestaurantFood.Soup), "Serving one guest preserves the other guest's waiting time");
        Assert(round.TryBiteTable(RestaurantFood.Soup, 1) && round.IsTableBitten(1) && round.TimeLeft == 35f,
            "Actual attack damages its table and costs five seconds");
        Assert(!round.TryBiteTable(RestaurantFood.Soup, 0), "A guest can bite only once in stage one");
        Assert(round.TryTake(RestaurantFood.Soup) && round.TryUseTable(1) && round.TryServe(RestaurantFood.Soup, 1),
            "The bitten table remains usable");

        OpenWithBothGuests(round);
        Assert(!round.IsTableBitten(1) && !round.CanWarnAboutBite(RestaurantFood.Soup), "Restart clears damage and waiting");
        round.Advance(20f);
        Assert(round.TryBiteTable(RestaurantFood.Bread, 0), "First guest bites the first table");
        Assert(!round.TryBiteTable(RestaurantFood.Soup, 0) && round.TimeLeft == 35f,
            "Another guest cannot damage the same table again");
        Assert(round.TryBiteTable(RestaurantFood.Soup, 1), "The second table can still take its first bite");
    }

    private static void CheckSeatTiming()
    {
        var round = new RestaurantRound();
        round.Begin();
        round.Advance(30f);
        Assert(round.TimeLeft == 60f && !round.ServiceStarted, "Walking to the restaurant does not consume service time");
        round.SeatGuest(RestaurantFood.Bread);
        round.Advance(20f);
        Assert(round.ServiceStarted && round.TimeLeft == 40f && round.CanWarnAboutBite(RestaurantFood.Bread) &&
            !round.CanWarnAboutBite(RestaurantFood.Soup), "The first seat starts service while the later guest accrues no wait");
        round.SeatGuest(RestaurantFood.Soup);
        round.Advance(19f);
        Assert(!round.CanWarnAboutBite(RestaurantFood.Soup), "The second guest gets a full patience interval");
        round.Advance(1f);
        Assert(round.CanWarnAboutBite(RestaurantFood.Soup), "The second guest's own patience can expire");
    }

    private static void CheckTableDestruction()
    {
        var round = new RestaurantRound();
        round.Prepare(true, 150f, 5f, 5);
        round.TryOpen();
        round.SeatGuest(0);
        round.ChooseOrder(0, RestaurantFood.Bread, RestaurantFood.Soup);
        round.Advance(20f);
        Assert(round.TryBiteAt(0) && round.DamageAt(0) == 1 && round.PatienceAt(0) == .5f, "the first corner restores half the guest's patience");
        round.Advance(7f);
        Assert(round.TryBiteAt(0) && round.DamageAt(0) == 2 && round.PatienceAt(0) == .5f, "the opposite corner is eaten sooner");
        round.Advance(5f);
        Assert(round.TryBiteAt(0) && round.IsTableDestroyed(0) && round.State == RestaurantRoundState.Playing, "the third attack destroys one table");
        Assert(round.TryTake(RestaurantFood.Bread) && !round.TryUseTable(0) && round.ReturnHeld(), "a destroyed table cannot be used");
        round.SeatGuest(1);
        round.ChooseOrder(1, RestaurantFood.Soup, RestaurantFood.None);
        round.ReducePatience(1, .25f);
        Assert(round.PatienceAt(1) == .75f, "a bite by a visitor reduces the seated customer's patience");
        Assert(round.TryDamageFromVisitor(1, true) && round.State == RestaurantRoundState.Lost && round.TablesDestroyed,
            "destroying the second table ends the shift even with time remaining");
    }

    private static void CheckLives()
    {
        HungryGuestsJourney.StartJourney();
        Assert(HungryGuestsJourney.Lives == 2, "a new journey starts with two lives");
        HungryGuestsJourney.LoseLife();
        Assert(HungryGuestsJourney.Lives == 1, "the first failure leaves one life");
        HungryGuestsJourney.LoseLife();
        HungryGuestsJourney.LoseLife();
        Assert(HungryGuestsJourney.Lives == 0, "life never falls below zero");
    }

    private static void CheckServiceWithOneTable()
    {
        var round = new RestaurantRound();
        round.Begin();
        Assert(round.TryDamageFromVisitor(0, true), "one table can disappear while the other stays open");
        round.SeatGuest(1);
        Assert(round.TryTake(RestaurantFood.Soup) && round.TryUseTable(1) && round.TryServe(RestaurantFood.Soup, 1) &&
            round.TryCollectDish(1) && round.TryEmptyDish() && round.TurnTable(1), "the surviving Day 1 table can be cleared and reused");
        round.SeatGuest(1);
        round.AssignOrder(1, RestaurantFood.Bread, RestaurantFood.None);
        Assert(round.PatienceAt(1) == 1f && round.TryTake(RestaurantFood.Bread) && round.TryUseTable(1) &&
            round.TryServe(RestaurantFood.Bread, 1) && round.State == RestaurantRoundState.Closing,
            "the displaced guest can finish the original order at the surviving table");
        Assert(round.TryCollectDish(1) && round.TryEmptyDish() && round.TryCloseSign() && round.TryClose(),
            "the surviving table can complete the normal shift");
    }

    private static void OpenWithBothGuests(RestaurantRound round)
    {
        round.Begin();
        round.SeatGuest(RestaurantFood.Bread);
        round.SeatGuest(RestaurantFood.Soup);
    }

    private static void CheckKitchenMenu()
    {
        var kitchen = new RestaurantKitchen();
        Assert(!kitchen.IsReady(0) && !kitchen.Hold(0, true, true, 1f) && kitchen.ProgressAt(0) == .5f,
            "Food starts unprepared and a hold has measurable progress");
        kitchen.Hold(-1, false, false, 0f);
        Assert(kitchen.ProgressAt(0) == 0f && !kitchen.Hold(0, false, true, 3f), "Release or leaving cancels the hold");
        Assert(kitchen.Hold(0, true, true, 2f) && kitchen.IsReady(0), "A full hold prepares the recipe");
        kitchen.Take(0);
        Assert(!kitchen.IsReady(0), "Picking up removes the prepared dish from the kitchen");

        var round = new RestaurantRound();
        round.Prepare(true, 75f);
        round.TryOpen();
        round.SeatGuest(0);
        round.SeatGuest(1);
        round.ChooseOrder(0, RestaurantFood.Soup, RestaurantFood.None);
        round.ChooseOrder(1, RestaurantFood.Soup, RestaurantFood.Bread);
        Assert(round.TimeLeft == 75f && round.TryTake(RestaurantFood.Bread) && round.TryUseTable(0) &&
            round.TryRejectFood(0) == RestaurantFood.Bread && round.FirstOrderAt(0) == RestaurantFood.Soup,
            "A wrong dish is rejected while the customer's ticket stays open");
        Assert(round.TryTake(RestaurantFood.Bread) && round.TryUseTable(1) && round.TryServe(RestaurantFood.Bread, 1) &&
            round.ServedCount == 0 && round.FirstOrderAt(1) == RestaurantFood.Soup,
            "Serving either course removes only that course and keeps the table active");
        for (int table = 0; table < 2; table++)
            Assert(round.TryTake(RestaurantFood.Soup) && round.TryUseTable(table) && round.TryServe(RestaurantFood.Soup, table),
                "Either table can independently order the same recipe");
        Assert(round.State == RestaurantRoundState.Closing && round.ServedCount == 2, "All completed tickets begin closing");
    }

    private static void CheckKitchenTurnover()
    {
        var round = new RestaurantRound();
        round.Prepare(true, 150f, 5f, 5);
        Assert(round.TryOpen(), "Day 2 opens");
        for (int guest = 0; guest < 5; guest++)
        {
            int table = guest % 2;
            round.SeatGuest(table);
            round.ChooseOrder(table, RestaurantRound.OrderFor(table), RestaurantFood.None);
            var food = round.FirstOrderAt(table);
            Assert(round.TryTake(food) && round.TryUseTable(table) && round.TryServe(food, table), "each visitor can be served at a reused table");
            if (guest >= 3)
                continue;
            Assert(round.State == RestaurantRoundState.Playing && round.TryCollectDish(table), "a used table can be cleared during service");
            Assert(!round.TryTake(RestaurantFood.Soup), "a dirty dish occupies the player's hands");
            Assert(round.TryEmptyDish() && round.TurnTable(table), "disposing of the dirty dish makes the table available");
        }
        Assert(round.State == RestaurantRoundState.Closing && round.ServedCount == 5 && round.ClearedCount == 3,
            "five customers complete service and the two final tables are still dirty");
        Assert(round.TryCloseSign() && !round.TryClose(), "the last tables must be cleaned before closing");
        for (int table = 0; table < 2; table++)
            Assert(round.TryCollectDish(table) && round.TryEmptyDish(), "the final dishes can be cleared");
        Assert(round.TryClose() && round.ClearedCount == 5, "five visits are served and cleared");
    }

    private static void CheckJourney()
    {
        HungryGuestsJourney.StartJourney();
        Assert(HungryGuestsJourney.TotalDays == 7 && HungryGuestsJourney.PlayableDays == 7 && HungryGuestsJourney.AvailableDay == 1,
            "all seven displayed days are playable");
        HungryGuestsJourney.Complete(1, 0, 1);
        var distinct = new System.Collections.Generic.HashSet<RestaurantPerk>();
        for (int index = 0; index < HungryGuestsJourney.OfferCount; index++)
        {
            var perk = HungryGuestsJourney.Offer(index);
            Assert(perk != RestaurantPerk.FastCooking && distinct.Add(perk), "opening cards are distinct and exclude fast cooking");
        }
        Assert(HungryGuestsJourney.AvailableDay == 2 && distinct.Count == 3, "Day 1 opens three offers");
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Select(1);
        HungryGuestsJourney.Select(2);
        HungryGuestsJourney.Select(0);
        Assert(HungryGuestsJourney.SelectionCount == 1 && HungryGuestsJourney.CollectedPerk == HungryGuestsJourney.Offer(0) &&
            !HungryGuestsJourney.HasPerk(HungryGuestsJourney.Offer(1)), "the first card is collected and locked for this journey");
        HungryGuestsJourney.StartJourney();
        Assert(HungryGuestsJourney.SelectionCount == 0, "a new journey clears all equipped abilities");
        HungryGuestsJourney.Complete(1, 1, 1);
        HungryGuestsJourney.Select(0);
        var openingCard = HungryGuestsJourney.CardAt(0);
        HungryGuestsJourney.Complete(2, 0, 2);
        Assert(HungryGuestsJourney.CompletedDays == 2 && HungryGuestsJourney.AvailableDay == 3 &&
            HungryGuestsJourney.SceneForDay(3) == "Stage3SetMenus", "the track unlocks the third shift");
        HungryGuestsJourney.Complete(3, 0, 2);
        Assert(HungryGuestsJourney.AwaitingReward && HungryGuestsJourney.Offer(0) != RestaurantPerk.None &&
            HungryGuestsJourney.Offer(0) != openingCard && HungryGuestsJourney.Offer(1) != openingCard &&
            HungryGuestsJourney.Offer(2) != openingCard,
            "Day 3 offers a second reward");
        HungryGuestsJourney.Select(0);
        Assert(HungryGuestsJourney.SelectionCount == 2 && HungryGuestsJourney.HasPerk(openingCard) &&
            HungryGuestsJourney.HasPerk(HungryGuestsJourney.Offer(0)) && !HungryGuestsJourney.AwaitingReward,
            "the checkpoint adds one card while retaining the first one");
        Assert(HungryGuestsJourney.AvailableDay == 4 && HungryGuestsJourney.SceneForDay(4) == "Stage4DinnerRush",
            "the third shift opens the dinner rush");
        HungryGuestsJourney.Complete(4, 0, 2);
        Assert(HungryGuestsJourney.CompletedDays == 4 && HungryGuestsJourney.AvailableDay == 5 &&
            HungryGuestsJourney.SceneForDay(5) == "Stage5ExpandedKitchen" && HungryGuestsJourney.AwaitingReward,
            "closing the fourth shift deals another reward before Day 5");
        var upgraded = HungryGuestsJourney.Offer(0);
        Assert(upgraded == openingCard && HungryGuestsJourney.Offer(1) != HungryGuestsJourney.Offer(2) &&
            HungryGuestsJourney.Offer(1) >= RestaurantPerk.SeatedPatience &&
            HungryGuestsJourney.Offer(2) >= RestaurantPerk.SeatedPatience,
            "the third deal offers an owned card and two different new abilities");
        HungryGuestsJourney.SelectPair(0, 1);
        HungryGuestsJourney.Complete(4, 1, 1);
        HungryGuestsJourney.SelectPair(0, 1);
        Assert(HungryGuestsJourney.SelectionCount == 4 && HungryGuestsJourney.CardAt(2) == openingCard &&
            HungryGuestsJourney.PerkLevel(openingCard) == 2 && !HungryGuestsJourney.AwaitingReward,
            "a repeat copy raises the ability level and the same shift cannot award twice");
        HungryGuestsJourney.Complete(5, 0, 1);
        Assert(HungryGuestsJourney.AwaitingReward && HungryGuestsJourney.AvailableDay == 6 &&
            HungryGuestsJourney.SceneForDay(6) == "Stage6GrandDining", "closing Day 5 deals a reward before Day 6");
        HungryGuestsJourney.Select(0);
        Assert(HungryGuestsJourney.SelectionCount == 5 && HungryGuestsJourney.PerkLevel(openingCard) == 3 &&
            !HungryGuestsJourney.AwaitingReward, "the Day 5 reward can raise the same ability to level three");
        HungryGuestsJourney.Complete(6, 0, 1);
        Assert(HungryGuestsJourney.AwaitingReward && HungryGuestsJourney.AvailableDay == 7 &&
            HungryGuestsJourney.CompletedDays == 6 && HungryGuestsJourney.SceneForDay(7) == "Stage7FinalService",
            "closing the sixth shift deals the final reward before Day 7");
        HungryGuestsJourney.SelectPair(0, 1);
        Assert(HungryGuestsJourney.SelectionCount == 7 && HungryGuestsJourney.PerkLevel(openingCard) == 4 &&
            !HungryGuestsJourney.AwaitingReward, "a perk that keeps improving can reach level four");
        HungryGuestsJourney.Complete(7, 0, 1);
        Assert(!HungryGuestsJourney.AwaitingReward && HungryGuestsJourney.AvailableDay == 7 &&
            HungryGuestsJourney.CompletedDays == 7 && HungryGuestsJourney.SceneForDay(8) == null,
            "Day 7 concludes the campaign without a route or another reward");
        HungryGuestsJourney.StartJourney();
        Assert(HungryGuestsJourney.SelectionCount == 0 && HungryGuestsJourney.PerkLevel(upgraded) == 0,
            "starting a fresh journey clears ability levels along with the cards");

        HungryGuestsJourney.Complete(1, 0, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(3, 0, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(4, 0, 1);
        HungryGuestsJourney.SelectPair(1, 2);
        HungryGuestsJourney.Complete(5, 0, 1);
        HungryGuestsJourney.Select(1);
        HungryGuestsJourney.Complete(6, 0, 1);
        distinct.Clear();
        for (int index = 0; index < HungryGuestsJourney.OfferCount; index++)
        {
            var perk = HungryGuestsJourney.Offer(index);
            Assert(perk != RestaurantPerk.None && distinct.Add(perk), "the final deal still has three distinct offers");
            Assert(HungryGuestsJourney.HasPerk(perk) == (index == 0),
                "the final deal still has two new offers after taking new abilities on Days 4 and 5");
        }
        HungryGuestsJourney.SelectPair(1, 2);
        distinct.Clear();
        for (int index = 0; index < HungryGuestsJourney.SelectionCount; index++)
            distinct.Add(HungryGuestsJourney.CardAt(index));
        Assert(distinct.Count == 7, "the album can hold seven different abilities");

        CheckAugmentCaps();
    }

    private static void CheckAugmentCaps()
    {
        HungryGuestsJourney.StartJourney();
        HungryGuestsJourney.Complete(1, 2, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(3, 0, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(4, 0, 1);
        HungryGuestsJourney.SelectPair(0, 1);
        HungryGuestsJourney.Complete(5, 0, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(6, 0, 1);
        Assert(HungryGuestsJourney.PerkLevel(RestaurantPerk.TableBracing) == 3 &&
            HungryGuestsJourney.Offer(0) == RestaurantPerk.QuickStep,
            "the final deal upgrades another card once table bracing removes all time loss");

        HungryGuestsJourney.StartJourney();
        HungryGuestsJourney.Complete(1, 0, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(3, 0, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(4, 1, 1);
        HungryGuestsJourney.SelectPair(1, 2);
        HungryGuestsJourney.Complete(5, 2, 1);
        Assert(HungryGuestsJourney.Offer(0) == RestaurantPerk.LightLoad && HungryGuestsJourney.Select(0),
            "the owned Light Load can be upgraded a second time");
        HungryGuestsJourney.Complete(6, 0, 1);
        Assert(HungryGuestsJourney.PerkLevel(RestaurantPerk.LightLoad) == 2 &&
            HungryGuestsJourney.Offer(0) == RestaurantPerk.QuickStep,
            "the final deal upgrades another card once light load removes all bag slowdown");
    }

    private static void CheckQuickStepOffers()
    {
        HungryGuestsJourney.StartJourney();
        HungryGuestsJourney.Complete(1, 1, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(3, 0, 1);
        Assert(HungryGuestsJourney.Offer(0) == RestaurantPerk.QuickStep && !HungryGuestsJourney.HasPerk(RestaurantPerk.QuickStep),
            "Day 3 can introduce Quick Step after it was absent from the opening deal");
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(4, 1, 1);
        Assert(HungryGuestsJourney.Offer(0) == RestaurantPerk.QuickStep && HungryGuestsJourney.PerkLevel(RestaurantPerk.QuickStep) == 1,
            "the late deal can offer an owned Quick Step as an upgrade");
        HungryGuestsJourney.SelectPair(0, 1);
        Assert(HungryGuestsJourney.PerkLevel(RestaurantPerk.QuickStep) == 2,
            "selecting Quick Step again raises its level for the next shift");
    }

    private static void CheckDoubleRewardsAndUpgradeOdds()
    {
        var seen = new System.Collections.Generic.HashSet<RestaurantPerk>();
        int offersWithTwoUpgrades = 0;
        for (int roll = 0; roll < 100; roll++)
        {
            HungryGuestsJourney.StartJourney();
            HungryGuestsJourney.Complete(1, 0, 1);
            HungryGuestsJourney.Select(0);
            HungryGuestsJourney.Complete(3, 0, 1);
            HungryGuestsJourney.Select(0);
            HungryGuestsJourney.Complete(4, roll % 6, 1, roll);
            int upgradeOffers = 0;
            for (int index = 0; index < HungryGuestsJourney.OfferCount; index++)
            {
                var offer = HungryGuestsJourney.Offer(index);
                if (HungryGuestsJourney.HasPerk(offer))
                    upgradeOffers++;
                else
                    seen.Add(offer);
            }
            if (upgradeOffers == 2)
                offersWithTwoUpgrades++;
            Assert(!HungryGuestsJourney.Select(0) && !HungryGuestsJourney.SelectPair(0, 0) &&
                !HungryGuestsJourney.SelectPair(0, -1) && HungryGuestsJourney.SelectionCount == 2 &&
                HungryGuestsJourney.AwaitingReward, "Day 4 commits neither card until a valid pair is chosen");
            Assert(HungryGuestsJourney.SelectPair(0, 2) && !HungryGuestsJourney.SelectPair(1, 2) &&
                HungryGuestsJourney.SelectionCount == 4 && !HungryGuestsJourney.AwaitingReward,
                "Day 4 awards both cards only once");
            HungryGuestsJourney.Complete(5, 0, 1);
            Assert(!HungryGuestsJourney.SelectPair(0, 1) && HungryGuestsJourney.Select(0),
                "Day 5 awards one card");
            HungryGuestsJourney.Complete(6, 0, 1);
            Assert(HungryGuestsJourney.SelectPair(0, 1) && HungryGuestsJourney.SelectionCount == 7 &&
                !HungryGuestsJourney.AwaitingReward, "Day 6 awards two cards and the album stores seven");
        }
        Assert(offersWithTwoUpgrades == 30, "a second upgrade takes a slot on 30 of 100 deals with two eligible abilities");
        Assert(seen.Contains(RestaurantPerk.SureFooted) && seen.Contains(RestaurantPerk.QuickTurnover) &&
            seen.Contains(RestaurantPerk.SecondHelping), "all three additional abilities can be dealt");
    }

    private static void CheckLateQuickStepAndPlayerStats()
    {
        for (int day = 4; day <= 6; day++)
        {
            int speedOffers = 0;
            for (int roll = 0; roll < 100; roll++)
            {
                StartWithoutQuickStep();
                if (day > 4)
                {
                    HungryGuestsJourney.Complete(4, 0, 1);
                    HungryGuestsJourney.SelectPair(0, 1);
                }
                if (day > 5)
                {
                    HungryGuestsJourney.Complete(5, 0, 1);
                    HungryGuestsJourney.Select(0);
                }
                HungryGuestsJourney.Complete(day, roll, 1, roll, roll);
                var distinct = new System.Collections.Generic.HashSet<RestaurantPerk>();
                for (int index = 0; index < HungryGuestsJourney.OfferCount; index++)
                {
                    var perk = HungryGuestsJourney.Offer(index);
                    Assert(perk != RestaurantPerk.None && distinct.Add(perk), "every late deal contains three distinct cards");
                }
                if (!distinct.Contains(RestaurantPerk.QuickStep))
                    continue;
                speedOffers++;
                int speedIndex = FindOffer(RestaurantPerk.QuickStep);
                bool selected = day == 5 ? HungryGuestsJourney.Select(speedIndex) : HungryGuestsJourney.SelectPair(0, speedIndex);
                Assert(selected && HungryGuestsJourney.PerkLevel(RestaurantPerk.QuickStep) == 1,
                    "Quick Step is obtainable as a first copy after either early chance was missed");
            }
            Assert(speedOffers == 35, "each late reward offers unowned Quick Step in 35 of 100 rolls");
        }

        StartWithoutQuickStep();
        HungryGuestsJourney.Complete(4, 6, 1, 100, 100);
        int reach = FindOffer(RestaurantPerk.LongReach);
        int apron = FindOffer(RestaurantPerk.SpareApron);
        Assert(reach >= 0 && apron >= 0 && HungryGuestsJourney.Lives == 2 && HungryGuestsJourney.MaxLives == 2,
            "both player stat cards can appear, with no stat changed by merely seeing them");
        Assert(HungryGuestsJourney.SelectPair(reach, apron) && HungryGuestsJourney.Lives == 3 &&
            HungryGuestsJourney.MaxLives == 3 && HungryGuestsJourney.PerkLevel(RestaurantPerk.LongReach) == 1,
            "collecting both raises reach and grants one filled life slot");
        HungryGuestsJourney.LoseLife();
        HungryGuestsJourney.Complete(5, 3, 1);
        Assert(HungryGuestsJourney.Select(FindOffer(RestaurantPerk.SpareApron)) &&
            HungryGuestsJourney.Lives == 3 && HungryGuestsJourney.MaxLives == 4,
            "adding an apron restores one life without filling the already lost slot");
        HungryGuestsJourney.StartJourney();
        Assert(HungryGuestsJourney.Lives == 2 && HungryGuestsJourney.MaxLives == 2 &&
            HungryGuestsJourney.PerkLevel(RestaurantPerk.LongReach) == 0, "both stat changes reset on a new game");
    }

    private static void StartWithoutQuickStep()
    {
        HungryGuestsJourney.StartJourney();
        HungryGuestsJourney.Complete(1, 1, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(3, 2, 1);
        HungryGuestsJourney.Select(0);
    }

    private static int FindOffer(RestaurantPerk perk)
    {
        for (int index = 0; index < HungryGuestsJourney.OfferCount; index++)
            if (HungryGuestsJourney.Offer(index) == perk)
                return index;
        return -1;
    }

    private static void CheckVariedJourneyRewards()
    {
        var random = new Random(20261207);
        for (int run = 0; run < 400; run++)
        {
            HungryGuestsJourney.StartJourney();
            for (int day = 1; day <= 7; day++)
            {
                int startRange = HungryGuestsJourney.RewardStartRange(day);
                int start = random.Next(startRange);
                int offset = random.Next(1, HungryGuestsJourney.OpeningPoolSize);
                HungryGuestsJourney.Complete(day, start, offset, random.Next(100), random.Next(100));
                int picks = HungryGuestsJourney.RewardPickCount(day);
                if (picks == 0)
                {
                    Assert(!HungryGuestsJourney.AwaitingReward, "no reward on a regular transition");
                    continue;
                }
                var seen = new System.Collections.Generic.HashSet<RestaurantPerk>();
                for (int slot = 0; slot < HungryGuestsJourney.OfferCount; slot++)
                {
                    var perk = HungryGuestsJourney.Offer(slot);
                    Assert(perk != RestaurantPerk.None && seen.Add(perk), "random deals have no blanks or duplicate offers");
                    if (perk == RestaurantPerk.LongReach || perk == RestaurantPerk.SpareApron)
                        Assert(day >= 4 && HungryGuestsJourney.PerkLevel(perk) < 2, "late stat cards respect the level cap");
                }
                int offers = HungryGuestsJourney.OfferCount;
                int first = random.Next(offers);
                int second = (first + random.Next(1, offers)) % offers;
                Assert(picks == 2 ? HungryGuestsJourney.SelectPair(first, second) : HungryGuestsJourney.Select(first),
                    "every valid randomized selection commits");
                if (HungryGuestsJourney.Lives > 1 && random.Next(3) == 0)
                    HungryGuestsJourney.LoseLife();
                Assert(HungryGuestsJourney.Lives <= HungryGuestsJourney.MaxLives && !HungryGuestsJourney.AwaitingReward,
                    "life counts stay within the cap and the next shift can open");
            }
            Assert(HungryGuestsJourney.SelectionCount == 7 && HungryGuestsJourney.CompletedDays == 7,
                "a full randomized campaign keeps seven selected cards");
        }
    }

    private static void CheckExpandedKitchen()
    {
        CheckKitchenCleanup();
        var round = new RestaurantRound(3);
        round.Prepare(true, 195f, 5f, 7);
        round.TryOpen();
        Assert(round.TryTake(RestaurantFood.Salad) && round.TryUseShelf() && round.Stored == RestaurantFood.Salad &&
            round.Held == RestaurantFood.None, "a cooked dish fits on the shelf");
        Assert(round.TryTake(RestaurantFood.Soup) && !round.TryUseShelf() && round.ReturnHeld() &&
            round.TryUseShelf() && round.Stored == RestaurantFood.None && round.Held == RestaurantFood.Salad,
            "the occupied shelf keeps its dish until picked up with free hands");
        round.SeatGuest(2);
        round.ChooseOrder(2, RestaurantFood.Salad, RestaurantFood.None);
        Assert(round.TryUseTable(2) && round.TryServe(RestaurantFood.Salad, 2), "the third table accepts salad");
        Assert(round.TryDamageFromVisitor(0, true) && round.TryDamageFromVisitor(1, true) &&
            round.State == RestaurantRoundState.Playing && !round.TablesDestroyed, "two broken tables still leave the third usable");
        Assert(round.TryDamageFromVisitor(2, true) && round.TablesDestroyed && round.State == RestaurantRoundState.Lost,
            "all three tables have to disappear before losing");
        round.Prepare(true, 195f, 5f, 7);
        Assert(!round.TablesDestroyed && round.Stored == RestaurantFood.None, "retry resets all tables and the shelf");
    }

    private static void CheckKitchenCleanup()
    {
        var round = new RestaurantRound();
        round.Prepare(true, 200f, 5f, 2, true);
        Assert(round.TryTake(RestaurantFood.Salad) && round.TryUseShelf() &&
            round.TryUseShelf() && round.TryDiscardFood() && round.Held == RestaurantFood.None &&
            !round.TryUseTable(0) && round.TimeLeft == 200f,
            "prepared meals can be handled and discarded before opening");
        round.TryOpen();
        round.SeatGuest(0);
        round.ChooseOrder(0, RestaurantFood.Bread, RestaurantFood.Salad);
        Assert(!round.TryChangeOrder(0, RestaurantFood.Salad) && round.TryChangeOrder(0, RestaurantFood.Soup),
            "an order can change to a dish that is not already on the ticket");
        Assert(round.TryTake(RestaurantFood.Soup) && round.TryUseTable(0) && !round.TryChangeOrder(0, RestaurantFood.Bread) &&
            round.TryServe(RestaurantFood.Soup, 0) && round.NeedsCoursePlate(0), "the first course leaves a plate");
        Assert(round.TryTake(RestaurantFood.Salad) && !round.TryUseTable(0) && round.TryDiscardFood() &&
            round.TryCollectDish(0) && !round.NeedsCoursePlate(0) && !round.HasDirtyDish(0) &&
            round.TryEmptyDish() && round.ClearedCount == 0,
            "picking up a course plate clears the surface without counting a finished visit");
        int first = round.TryDropLitter(RestaurantLitterKind.Scraps);
        int second = round.TryDropLitter(RestaurantLitterKind.Scraps);
        int third = round.TryDropLitter(RestaurantLitterKind.Shards);
        Assert(first >= 0 && second > first && third > second && round.Waste.PatienceMultiplier > 1f,
            "three independent pieces can accumulate and disturb guests");
        Assert(round.TryTake(RestaurantFood.Salad) && round.TryUseTable(0) && round.TryServe(RestaurantFood.Salad, 0) &&
            round.TryCollectDish(0) && round.TurnTable(0) && !round.HasDirtyDish(0) && !round.TryCollectLitter(first),
            "the table can be reused while the plate is held and litter is still on the floor");
        round.SeatGuest(0);
        round.ChooseOrder(0, RestaurantFood.Bread, RestaurantFood.Salad);
        Assert(round.TryEmptyDish() && round.ClearedCount == 1, "washing credits the previous visitor after the table is reassigned");
        Assert(round.TryCollectLitter(first) && round.TryDiscardLitter() &&
            round.TryCollectLitter(second) && round.TryDiscardLitter() && round.Waste.BagsReady == 0,
            "two scraps go into the kitchen bin without creating a bag");
        round.Advance(18.1f);
        Assert(round.Waste.PatienceMultiplier > 1f, "a single old piece affects guests even without a pile");
        Assert(round.TryCollectLitter(third) && round.TryDiscardLitter() && round.Waste.BagsReady == 1 &&
            round.Waste.PatienceMultiplier == 1f, "the third scrap creates a bag and removing litter calms the room");
        Assert(round.TryTakeTrashBag() && round.Waste.HoldingBag && !round.TryTake(RestaurantFood.Bread) &&
            round.TryDiscardTrashBag(), "the bag occupies the player's hands until disposed");
        Assert(round.TryTake(RestaurantFood.Bread) && round.TryUseTable(0) && round.TryServe(RestaurantFood.Bread, 0),
            "the first dish leaves a plate for the second visitor");
        round.Advance(19f);
        Assert(round.PatienceAt(0) < .06f && !round.TryBreakCoursePlate(0), "waiting with a plate drains patience before a break");
        round.Advance(1f);
        Assert(round.TryBreakCoursePlate(0) && Math.Abs(round.PatienceAt(0) - .30f) < .001f &&
            round.DamageAt(0) == 0 && !round.NeedsCoursePlate(0), "eating a plate restores some patience and leaves the furniture intact");
        Assert(round.TryTake(RestaurantFood.Salad) && round.TryUseTable(0) && round.TryServe(RestaurantFood.Salad, 0) &&
            round.TryCollectDish(0) && round.TryEmptyDish() && round.TryCloseSign() && round.TryClose(),
            "clearing the last dish and waste lets the shop close");

        round.Prepare(true, 120f, 5f, 2, true);
        Assert(round.TryOpen(), "the next cleanup run can open");
        for (int table = 0; table < 2; table++)
        {
            round.SeatGuest(table);
            round.ChooseOrder(table, RestaurantFood.Bread, RestaurantFood.None);
            Assert(round.TryTake(RestaurantFood.Bread) && round.TryUseTable(table) && round.TryServe(RestaurantFood.Bread, table) &&
                round.TryCollectDish(table) && round.TryEmptyDish(), "both visits finish with their plates washed");
        }
        for (int item = 0; item < RestaurantWaste.BagCapacity; item++)
        {
            int litter = round.TryDropLitter(RestaurantLitterKind.Scraps);
            Assert(round.TryCollectLitter(litter) && round.TryDiscardLitter(), "each closing-time scrap enters the kitchen bin");
        }
        Assert(round.TryCloseSign() && !round.TryClose() && round.TryTakeTrashBag() && !round.TryClose() &&
            round.TryDiscardTrashBag() && round.TryClose(), "a full bag blocks closing until it is removed");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            Console.Error.WriteLine(message);
            Environment.Exit(1);
        }
    }
}
