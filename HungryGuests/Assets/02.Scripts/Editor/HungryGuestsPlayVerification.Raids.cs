using UnityEngine;
using UnityEngine.UI;

internal static partial class HungryGuestsPlayVerification
{
    private static int dinnerTarget;
    private static int dinnerTargetDamage;
    private static RestaurantFood rejectedDinner;
    private static bool verifiedDinnerCancel;

    private static void CheckDinnerRaids(HungryGuestsGame game)
    {
        if (game == null)
            return;
        var round = (RestaurantRound)Field(game, "round").GetValue(game);
        if (stage == -1)
        {
            if (round.TimeLeft <= 0f)
                return;
            Require(game.serviceDay == 4 && game.tables.Length == 3, "the evening shift owns both raid mechanics");
            HungryGuestsJourney.StartJourney();
            game.arrivalInterval = 2f;
            game.queuePatienceSeconds = 90f;
            CheckBittenTableMaterials(game);
            verifiedDinnerCancel = false;
            Use(game, game.outdoorOpeningPoint.position, game.pickupPoints.Length + game.tables.Length);
            WalkThroughDoor(game, false);
            stage = 80;
            stageStart = Time.time;
            return;
        }
        Require(Time.time - stageStart < 19f, "the expected dinner raid state advances on time at step " + stage);
        var anger = (float[])Field(game, "anger").GetValue(game);
        var active = (int)Field(game, "raider").GetValue(game);
        var queue = (float[])Field(game, "queuePatience").GetValue(game);
        if (stage == 80)
        {
            if (round.FirstOrderAt(0) == RestaurantFood.None || round.FirstOrderAt(1) == RestaurantFood.None)
                return;
            for (int recipe = 1; recipe <= 3; recipe++)
            {
                var food = (RestaurantFood)recipe;
                if (food != round.FirstOrderAt(0) && food != round.SecondOrderAt(0))
                    rejectedDinner = food;
            }
            CookAndServeDish(game, round, rejectedDinner, 0);
            Next();
            return;
        }
        if (stage == 81)
        {
            if (round.FoodAt(0) != RestaurantFood.None)
                return;
            Require(Mathf.Approximately(anger[0], .5f) && active < 0, "a wrong plate fills half a meter without starting a raid");
            var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
            var ring = ui.guestLabels[0].transform.parent.Find("Anger/Fill").GetComponent<Image>();
            Require(ring.fillMethod == Image.FillMethod.Radial360 && ring.sprite != null, "anger uses a radial ring by the guest caption");
            CookAndServeDish(game, round, rejectedDinner, 0);
            Next();
            return;
        }
        if (stage == 82)
        {
            if (active < 0)
                return;
            dinnerTarget = (int)Field(game, "raidTarget").GetValue(game);
            dinnerTargetDamage = round.DamageAt(dinnerTarget);
            Require(active == 0 && dinnerTarget != 0 && anger[0] == 1f &&
                (float)Field(game, "angerAttackAt").GetValue(game) > Time.time,
                "the second mistake fills the ring and starts the warning against another table");
            var marker = Object.FindObjectOfType<HungryGuestsCanvas>().hud.Find("Anger Raid Target");
            if (!marker.gameObject.activeInHierarchy)
                return;
            if (!verifiedDinnerCancel)
            {
                CookAndServeDish(game, round, round.FirstOrderAt(0), 0);
                stage = 87;
                stageStart = Time.time;
                return;
            }
            Next();
            return;
        }
        if (stage == 87)
        {
            if (active >= 0)
                return;
            Require(round.DamageAt(dinnerTarget) == dinnerTargetDamage && anger[0] == 0f && game.guests[0].IsSeated,
                "correct food during the warning cancels the attack before the guest leaves the chair");
            var course = round.FoodAt(0);
            Require(course != RestaurantFood.None, "the cancelled raid leaves the correct course on the table");
            Use(game, game.tables[0].interactionPoint.position + Vector3.back * .74f, game.pickupPoints.Length);
            Use(game, KitchenApproach(game, (int)course - 1), (int)course - 1);
            CookAndServeDish(game, round, rejectedDinner, 0);
            verifiedDinnerCancel = true;
            stage = 81;
            stageStart = Time.time;
            return;
        }
        if (stage == 83)
        {
            if (active >= 0 || !game.guests[0].IsSeated)
                return;
            Require(round.DamageAt(dinnerTarget) == dinnerTargetDamage + 1 && anger[0] == 0f,
                "the angry guest takes one bite, clears anger and sits back down");
            CookAndServeDish(game, round, round.FirstOrderAt(0), 0);
            Next();
            return;
        }
        if (stage == 84)
        {
            if (!WaitingInLine(game.guests[3]) || !WaitingInLine(game.guests[4]))
                return;
            queue[3] = 1f;
            queue[4] = .000001f;
            Next();
            return;
        }
        var queueRaids = (System.Array)Field(game, "queueRaids").GetValue(game);
        var firstInLineRaid = queueRaids.GetValue(3);
        var laterGuestRaid = queueRaids.GetValue(4);
        if (stage == 85)
        {
            if (laterGuestRaid == null)
                return;
            Require(firstInLineRaid == null && queue[3] > 0f && WaitingInLine(game.guests[3]),
                "the later guest starts when their own patience runs out while the first guest is still waiting");
            queue[3] = .000001f;
            Next();
            return;
        }
        if (stage == 86)
        {
            if (firstInLineRaid == null)
                return;
            Require(laterGuestRaid != null,
                "the first guest can start while the later guest is already raiding");
            stage = 88;
            stageStart = Time.time;
            return;
        }
        if (stage == 88)
        {
            if (!QueueBitePlaying(laterGuestRaid))
                return;
            Next();
            return;
        }
        if (stage == 89)
        {
            if (laterGuestRaid != null || !WaitingInLine(game.guests[4]))
                return;
            Require(queue[4] > 0f && queue[4] <= .5f,
                "biting restores half of the guest's patience for the return to the queue");
            queue[4] = .000001f;
            Next();
            return;
        }
        if (stage == 90)
        {
            if (laterGuestRaid == null)
                return;
            Next();
            return;
        }
        if (!QueueBitePlaying(laterGuestRaid))
            return;
        Finish("PASS anger warnings, correct-food cancellation, return to seat, original table materials, independent queue raids, and a second bite after renewed patience runs out.");
    }

    private static bool WaitingInLine(RestaurantGuest guest)
    {
        return (bool)typeof(RestaurantGuest).GetProperty("IsWaitingInLine", PrivateInstance).GetValue(guest, null);
    }

    private static bool QueueBitePlaying(object raid)
    {
        return raid != null && (float)raid.GetType().GetField("BiteUntil").GetValue(raid) > 0f;
    }

    private static void CheckBittenTableMaterials(HungryGuestsGame game)
    {
        var twiceBitten = typeof(HungryGuestsGame.Table).GetField("twiceBitten", PrivateInstance);
        foreach (var table in game.tables)
        {
            var original = table.intact.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            foreach (var variant in new[] { table.bitten, (GameObject)twiceBitten.GetValue(table) })
                foreach (var renderer in variant.GetComponentsInChildren<MeshRenderer>(true))
                    Require(renderer.sharedMaterial == original, "each bitten table retains its original wood material");
        }
    }
}
