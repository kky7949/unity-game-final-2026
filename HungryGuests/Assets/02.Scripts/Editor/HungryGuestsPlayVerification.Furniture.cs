using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static partial class HungryGuestsPlayVerification
{
    private sealed class FurnitureTestPose
    {
        public Vector3 Position;
        public Quaternion Rotation;

        public FurnitureTestPose(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        public bool Matches(Transform target)
        {
            return Vector3.Distance(target.position, Position) < .02f && Quaternion.Angle(target.rotation, Rotation) < .2f;
        }
    }

    private static readonly Vector3[] FurnitureOffsets =
    {
        Vector3.forward * .28f, Vector3.right * .28f, Vector3.left * .28f, Vector3.back * .28f,
        Vector3.right * .60f, Vector3.left * .60f, Vector3.forward * .60f, Vector3.back * .60f,
        new Vector3(.50f, 0f, .50f), new Vector3(-.50f, 0f, .50f),
        new Vector3(.50f, 0f, -.50f), new Vector3(-.50f, 0f, -.50f),
        Vector3.right, Vector3.left, Vector3.forward, Vector3.back,
        Vector3.right * 1.4f, Vector3.left * 1.4f, Vector3.forward * 1.4f, Vector3.back * 1.4f
    };
    private static HungryGuestsGame.Furniture[] furnitureTargets;
    private static readonly Dictionary<string, FurnitureTestPose> movedFurniture = new Dictionary<string, FurnitureTestPose>();
    private static readonly Dictionary<string, FurnitureTestPose> originalFurniture = new Dictionary<string, FurnitureTestPose>();
    private static int furnitureIndex;
    private static int furnitureAttempt;
    private static FurnitureTestPose furnitureMoveTarget;
    private static Vector3 furnitureGuestApproach;
    private static string blockedFurnitureId;
    private static FurnitureTestPose blockedFurnitureDefault;

    [MenuItem("Tools/HungryGuests/Verify Furniture Across Days")]
    private static void StartFurnitureVerification()
    {
        StartInScene(HungryGuestsBuildTools.ExpandedKitchenPath, "furniture");
    }

    private static void CheckFurniturePlacement(HungryGuestsGame game)
    {
        if (game == null)
            return;
        var round = (RestaurantRound)Field(game, "round").GetValue(game);
        if (round.TimeLeft <= 0f)
            return;
        if (stage == -1)
        {
            Require(round.State == RestaurantRoundState.Waiting && game.serviceDay == 5 &&
                game.extraFoodShelves.Length == 1, "Day 5 loads its furniture before opening");
            WalkThroughDoor(game, false);
            PositionPlayer(game, new Vector3(0f, 0f, 1.8f));
            furnitureTargets = new[]
            {
                FurnitureWith(game, game.tables[0].interactionPoint),
                FurnitureWith(game, game.pickupPoints[0]),
                FurnitureWith(game, game.foodShelf),
                FurnitureWith(game, game.dishwasherPoint),
                FurnitureWith(game, game.kitchenBinPoint)
            };
            furnitureGuestApproach = game.tables[0].guestPoint.position;
            movedFurniture.Clear();
            originalFurniture.Clear();
            furnitureIndex = furnitureAttempt = 0;
            stage = 0;
            stageStart = Time.time;
            return;
        }
        if (stage == 0)
        {
            if (furnitureIndex == furnitureTargets.Length)
            {
                var blocked = FurnitureWith(game, game.extraFoodShelves[0]);
                blockedFurnitureId = blocked.id;
                blockedFurnitureDefault = new FurnitureTestPose(blocked.root.position, blocked.root.rotation);
                var layoutField = game.GetType().GetField("furnitureLayout",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                var saved = (IDictionary)layoutField.GetValue(null);
                // Represents a saved coordinate that the new map no longer supports.
                saved[blocked.id] = Activator.CreateInstance(layoutField.FieldType.GetGenericArguments()[1],
                    game.entranceStart.position, QuarterTurn(blocked.root.rotation));
                stage = 2;
                stageStart = Time.time;
                SceneManager.LoadScene(HungryGuestsJourney.SceneForDay(6));
                return;
            }
            var piece = furnitureTargets[furnitureIndex];
            Vector3 origin = piece.root.position;
            bool rotate = furnitureIndex == 0 || piece.id == "dishwasher" || piece.id == "kitchen-bin";
            var rotation = rotate ? QuarterTurn(piece.root.rotation) : piece.root.rotation;
            if (furnitureAttempt == 0)
            {
                originalFurniture[piece.id] = new FurnitureTestPose(origin, piece.root.rotation);
                if (IsBatchRun())
                    Debug.Log("Furniture candidate " + piece.id + " origin " + origin + ", footprint " + piece.footprint);
                Require(!CanFitFurniture(game, piece, game.entranceStart.position, rotation), "the curb is not valid furniture floor");
                var obstacle = furnitureTargets[(furnitureIndex + 1) % furnitureTargets.Length];
                Require(!CanFitFurniture(game, piece, obstacle.root.position, rotation), "an occupied furniture footprint is rejected even after a turn");
            }
            // Try turning the table in place first so a yaw-only arrangement is carried to the next day.
            while (furnitureAttempt < FurnitureOffsets.Length + (rotate ? 1 : 0))
            {
                int offsetIndex = furnitureAttempt++ - (rotate ? 1 : 0);
                var destination = offsetIndex < 0 ? origin : origin + FurnitureOffsets[offsetIndex];
                furnitureMoveTarget = new FurnitureTestPose(destination, rotation);
                if (!CanFitFurniture(game, piece, destination, rotation))
                    continue;
                if (IsBatchRun())
                    Debug.Log("Furniture " + piece.id + " fits at " + destination + " facing " + rotation.eulerAngles.y + "; checking routes");
                Require((bool)game.GetType().GetMethod("TryPlaceFurniture", PrivateInstance)
                    .Invoke(game, new object[] { piece, destination, rotation }),
                    "valid indoor placement starts the route check");
                stage = 1;
                stageStart = Time.time;
                return;
            }
            Require(false, "open floor near " + piece.id + " accepts at least one placement");
        }
        else if (stage == 1)
        {
            if (Field(game, "furnitureCheck").GetValue(game) != null)
            {
                Require(Time.time - stageStart < 4f, "furniture carving settles");
                return;
            }
            var piece = furnitureTargets[furnitureIndex];
            if (furnitureMoveTarget.Matches(piece.root))
            {
                if (furnitureIndex == 0)
                {
                    var origin = originalFurniture[piece.id];
                    var offset = furnitureGuestApproach - origin.Position;
                    var expectedApproach = piece.root.position + QuarterTurn(Quaternion.identity) * offset;
                    Require(Mathf.Abs(Quaternion.Angle(origin.Rotation, piece.root.rotation) - 90f) < .2f &&
                        Vector3.Distance(game.tables[0].guestPoint.position, expectedApproach) < .02f,
                        "the table and its guest approach turn exactly one quarter turn");
                }
                movedFurniture[piece.id] = furnitureMoveTarget;
                furnitureIndex++;
                furnitureAttempt = 0;
            }
            else
                Require(originalFurniture[piece.id].Matches(piece.root), "a rejected route rolls back both position and rotation");
            stage = 0;
        }
        else if (stage == 2)
        {
            if (game.serviceDay == 6 && Time.time - stageStart > 1.2f &&
                FurnitureMatches(game, movedFurniture))
            {
                var blocked = Array.Find(game.movableFurniture, candidate => candidate.id == blockedFurnitureId);
                Require(blocked != null && blockedFurnitureDefault.Matches(blocked.root),
                    "a blocked saved location falls back without dropping the other valid placements");
                HungryGuestsJourney.StartJourney();
                HungryGuestsGame.ClearFurnitureLayout();
                stage = 3;
                stageStart = Time.time;
                SceneManager.LoadScene(HungryGuestsJourney.SceneForDay(5));
                return;
            }
            if (Time.time - stageStart >= 10f)
            {
                foreach (var position in movedFurniture)
                {
                    var piece = Array.Find(game.movableFurniture, candidate => candidate.id == position.Key);
                    Debug.Log("Day 6 furniture " + position.Key + " expected " + position.Value.Position.ToString("F3") +
                        " facing " + position.Value.Rotation.eulerAngles.y +
                        ", actual " + (piece == null ? "missing" : piece.root.position.ToString("F3")));
                }
                Require(false, "the table, oven, shelf, dishwasher and bin keep their positions and turns on Day 6");
            }
        }
        else if (game.serviceDay == 5 && Time.time - stageStart > 1f)
        {
            Require(FurnitureMatches(game, originalFurniture), "a new journey restores the default furniture");
            Finish("PASS furniture overlap rejection, table/dishwasher/bin rotation, next-day poses, blocked-location fallback, and fresh-layout reset.");
        }
    }

    private static Quaternion QuarterTurn(Quaternion rotation)
    {
        return Quaternion.AngleAxis(90f, Vector3.up) * rotation;
    }

    private static bool CanFitFurniture(HungryGuestsGame game, HungryGuestsGame.Furniture piece, Vector3 position, Quaternion rotation)
    {
        return (bool)game.GetType().GetMethod("FurnitureFits", PrivateInstance).Invoke(game, new object[] { piece, position, rotation });
    }

    private static HungryGuestsGame.Furniture FurnitureWith(HungryGuestsGame game, Transform point)
    {
        var piece = Array.Find(game.movableFurniture, candidate => point.IsChildOf(candidate.root));
        Require(piece != null, "the scene has movable geometry for " + point.name);
        return piece;
    }

    private static bool FurnitureMatches(HungryGuestsGame game, Dictionary<string, FurnitureTestPose> positions)
    {
        foreach (var position in positions)
        {
            var piece = Array.Find(game.movableFurniture, candidate => candidate.id == position.Key);
            if (piece == null || !position.Value.Matches(piece.root))
                return false;
        }
        return true;
    }

}
