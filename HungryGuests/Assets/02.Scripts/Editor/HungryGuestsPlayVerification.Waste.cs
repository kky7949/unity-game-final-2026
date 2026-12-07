using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

internal static partial class HungryGuestsPlayVerification
{
    private static float courseWaitStarted;

    [MenuItem("Tools/HungryGuests/Verify Table Turnover and Waste")]
    private static void StartWasteVerification()
    {
        StartInScene(HungryGuestsBuildTools.SetMenusPath, "waste");
    }

    private static void CheckWasteAndTableTurnover(HungryGuestsGame game)
    {
        if (game == null)
            return;
        var round = (RestaurantRound)Field(game, "round").GetValue(game);
        int sign = game.pickupPoints.Length + game.tables.Length;
        if (stage == -1)
        {
            if (round.TimeLeft <= 0f)
                return;
            game.litterChance = 1f;
            game.arrivalInterval = 2f;
            Use(game, game.outdoorOpeningPoint.position, sign);
            WalkThroughDoor(game, false);
            stage = 100;
            stageStart = Time.time;
            return;
        }
        if (stage == 106)
        {
            if (Time.time - stageStart < .12f)
                return;
            CheckLitterBesideMovedTable(game, round, sign);
            Finish("PASS table turnover, course plate shards, collection and bag disposal, reset, and litter and bite meshes after moving and rotating a table.");
            return;
        }
        Require(round.State == RestaurantRoundState.Playing && Time.time - stageStart < 25f,
            "the waste and turnover scenario can advance at step " + stage);
        var pieces = (List<GameObject>)Field(game, "floorWaste").GetValue(game);
        var occupants = (int[])Field(game, "occupants").GetValue(game);
        switch (stage)
        {
            case 100:
                if (!game.guests[0].IsSeated || round.FirstOrderAt(0) == RestaurantFood.None)
                    return;
                CookAndServeDish(game, round, round.FirstOrderAt(0), 0);
                Next();
                return;
            case 101:
                if (!round.HasDirtyDish(0) || !game.guests[0].HasLeftTable || round.Waste.FloorCount == 0)
                    return;
                CollectDish(game, round, 0);
                Require(occupants[0] == -1 && !round.HasDirtyDish(0) && round.ClearedCount == 0 &&
                    round.Waste.FloorCount == 1, "picking up the plate frees the table without washing or collecting litter");
                Next();
                return;
            case 102:
                if (occupants[0] < 2 || !game.guests[occupants[0]].IsSeated)
                    return;
                Require(round.HeldDirtyTable == 0 && round.Waste.FloorCount == 1, "a new guest sits while the old plate is still carried");
                Use(game, game.dishwasherPoint.position + Vector3.right * .67f, sign + 2);
                Require(round.ClearedCount == 1 && occupants[0] >= 2, "washing the old plate credits the old visit without evicting the new guest");
                round.AssignOrder(0, RestaurantFood.Bread, RestaurantFood.Soup);
                CookAndServeDish(game, round, RestaurantFood.Bread, 0);
                courseWaitStarted = 0f;
                Next();
                return;
            case 103:
                if (!round.NeedsCoursePlate(0))
                    return;
                if (courseWaitStarted == 0f)
                    courseWaitStarted = Time.time;
                if (Time.time - courseWaitStarted < .4f)
                    return;
                Require(round.PatienceAt(0) < 1f, "course-plate waiting drains the guest's patience on live frames");
                round.ReducePatience(0, 1f);
                Next();
                return;
            case 104:
                if (round.NeedsCoursePlate(0))
                    return;
                Require(round.Waste.FloorCount == 2 && round.DamageAt(0) == 0 && round.PatienceAt(0) > .20f &&
                    round.FirstOrderAt(0) == RestaurantFood.Soup, "the guest breaks only the plate and gains patience for the remaining course");
                Require((bool)game.GetType().GetMethod("SpawnLitter", PrivateInstance).Invoke(game, new object[] { 0, RestaurantLitterKind.Scraps }),
                    "further waste can accumulate at the same table");
                Require(Vector3.Distance(pieces[0].transform.position, pieces[1].transform.position) > .32f &&
                    Vector3.Distance(pieces[1].transform.position, pieces[2].transform.position) > .32f &&
                    round.Waste.PatienceMultiplier > 1f, "pieces spread out and three pieces affect guest patience");
                PositionPlayer(game, pieces[1].transform.position);
                Require((float)Call(game, "WasteMovementMultiplier") < .80f, "floor litter slows the player nearby");
                PositionPlayer(game, KitchenApproach(game, 0));
                Require((float)Call(game, "WasteMovementMultiplier") == 1f, "the player regains normal speed away from litter");
                Next();
                return;
            case 105:
                BinThreePieces(game, round, pieces, sign);
                var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
                ui.StartService();
                Require(round.State == RestaurantRoundState.Waiting && round.Waste.FloorCount == 0 &&
                    round.Waste.BinFill == 0 && !round.Waste.HoldingBag && pieces.Count == 0, "restart clears floor pieces and bag state");
                CheckMovedTableBiteMeshes(game);
                WalkThroughDoor(game, false);
                Require(round.TryOpen(), "the moved table can be tested during service");
                Next();
                return;
        }
    }

    private static void CheckMovedTableBiteMeshes(HungryGuestsGame game)
    {
        var table = game.tables[0];
        var type = typeof(HungryGuestsGame.Table);
        var doubleBite = type.GetField("twiceBitten", PrivateInstance);
        var previous = (GameObject)doubleBite.GetValue(table);
        var expected = TabletopCells(previous);
        Require(expected.Count == 7, "two opposite corners have a missing board cell");

        var anchor = table.intact.transform.parent;
        var collider = (Collider)type.GetField("floorCollider", PrivateInstance).GetValue(table);
        var localCenter = anchor.InverseTransformPoint(collider.bounds.center);
        localCenter.y = 0f;
        anchor.rotation = Quaternion.Euler(0f, 90f, 0f);
        anchor.position = new Vector3(4.38f, 0f, -1.85f) - anchor.rotation * localCenter;
        const BindingFlags staticVisual = BindingFlags.Static | BindingFlags.NonPublic;
        var visual = typeof(HungryGuestsGame).GetMethod("PrepareTableVisual", staticVisual);
        visual.Invoke(null, new object[] { table });
        var rebuilt = (GameObject)doubleBite.GetValue(table);
        var actual = TabletopCells(rebuilt);
        Require(table.bitten.transform.parent == anchor && rebuilt.transform.parent == anchor && actual.Count == expected.Count,
            "intact and damaged tables share the moved furniture frame");
        for (int index = 0; index < actual.Count; index++)
            Require(Vector3.Distance(actual[index].localPosition, expected[index].localPosition) < .005f &&
                Vector3.Distance(actual[index].localScale, expected[index].localScale) < .005f &&
                Quaternion.Angle(actual[index].localRotation, expected[index].localRotation) < .1f,
                "a quarter turn keeps every board cell aligned in the table's local frame");
        Object.Destroy(previous);

        var selectVisual = typeof(HungryGuestsGame).GetMethod("SetTableVisual", staticVisual);
        selectVisual.Invoke(null, new object[] { table, 1 });
        Require(table.bitten.activeSelf && !table.intact.activeSelf && !rebuilt.activeSelf, "the first bite shows the aligned one-corner variant");
        selectVisual.Invoke(null, new object[] { table, 2 });
        Require(rebuilt.activeSelf && !table.bitten.activeSelf, "the second bite shows the aligned two-corner variant");
        selectVisual.Invoke(null, new object[] { table, 3 });
        var obstacle = (UnityEngine.AI.NavMeshObstacle)type.GetField("floorObstacle", PrivateInstance).GetValue(table);
        Require(!table.intact.activeSelf && !table.bitten.activeSelf && !rebuilt.activeSelf &&
            !collider.enabled && obstacle != null && !obstacle.enabled,
            "destroying the moved table removes all its variants, physical collider, and carving obstacle");
        Vector3 movedPosition = anchor.position;
        Call(game, "Begin");
        Require(table.intact.activeSelf && !rebuilt.activeSelf && !table.bitten.activeSelf &&
            collider.enabled && obstacle.enabled && Vector3.Distance(anchor.position, movedPosition) < .005f &&
            Quaternion.Angle(anchor.rotation, Quaternion.Euler(0f, 90f, 0f)) < .1f,
            "retry restores the intact table and its obstacles and keeps its moved pose");
    }

    private static List<Transform> TabletopCells(GameObject variant)
    {
        var cells = new List<Transform>();
        foreach (Transform child in variant.transform)
            if (child.name == "Tabletop after the second bite")
                cells.Add(child);
        return cells;
    }

    private static void CheckLitterBesideMovedTable(HungryGuestsGame game, RestaurantRound round, int sign)
    {
        var pieces = (List<GameObject>)Field(game, "floorWaste").GetValue(game);
        var spawn = typeof(HungryGuestsGame).GetMethod("SpawnLitter", PrivateInstance);
        var kinds = new[] { RestaurantLitterKind.Scraps, RestaurantLitterKind.Shards };
        for (int index = 0; index < kinds.Length; index++)
        {
            var kind = kinds[index];
            Require((bool)spawn.Invoke(game, new object[] { 0, kind }), "both litter types can fall beside the rotated wall-side table");
            var piece = pieces[index];
            Vector3 position = piece.transform.position;
            RaycastHit hit;
            Require(Physics.Raycast(position + Vector3.up * .4f, Vector3.down, out hit, .65f,
                ~0, QueryTriggerInteraction.Ignore) && System.Array.IndexOf(game.furnitureFloors, hit.collider) >= 0,
                "the piece falls above an indoor floor collider");
            MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>();
            Require(piece.activeInHierarchy && renderers.Length > 0, "each floor litter piece shows its mesh while indoors");
            foreach (var renderer in renderers)
                Require(renderer.enabled && renderer.bounds.min.y >= hit.point.y &&
                    renderer.sharedMaterial.color.a >= .99f && renderer.sharedMaterial.renderQueue < 3000,
                    "floor litter is lit, opaque and above the floor");
            Use(game, position, sign + 5 + index);
            Require(round.Waste.HeldLitter == kind, "the actual piece can be picked up indoors");
            Use(game, game.kitchenBinPoint.position + Vector3.right * .69f, sign + 3);
        }
    }

    private static void BinThreePieces(HungryGuestsGame game, RestaurantRound round, List<GameObject> pieces, int sign)
    {
        Vector3 bin = game.kitchenBinPoint.position + Vector3.right * .69f;
        for (int slot = 0; slot < 3; slot++)
        {
            Use(game, pieces[slot].transform.position, sign + 5 + slot);
            Require(round.Waste.HeldLitter == (slot == 1 ? RestaurantLitterKind.Shards : RestaurantLitterKind.Scraps),
                "the actual floor piece can be picked up as the correct material");
            Use(game, bin, sign + 3);
            Require(round.Waste.BagsReady == (slot == 2 ? 1 : 0), "a tied bag appears only when three pieces have been binned");
        }
        Call(game, "SyncDishes");
        var bag = (GameObject)Field(game, "readyGarbageBag").GetValue(game);
        Require(bag.activeInHierarchy && round.Waste.PatienceMultiplier == 1f, "the bag is visible beside the kitchen bin and the clean floor calms guests");
        Use(game, bin, sign + 3);
        Require(round.Waste.HoldingBag && (float)Call(game, "WasteMovementMultiplier") < 1f,
            "the player can carry the bag and walks a little slower");
        WalkThroughDoor(game, true);
        Use(game, game.trashPoint.position, sign + 4);
        Require(!round.Waste.HoldingBag && round.Waste.BagsReady == 0,
            "the bag is removed from the player's hands at the outside bin");
    }
}
