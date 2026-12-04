using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class HungryGuestsPlayVerification
{
    private const string Request = "Temp/HungryGuestsFlow.request";
    private const string Report = "Temp/HungryGuestsFlow.txt";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int stage;
    private static float stageStart;
    private static float skeletonStart;
    private static bool skeletonMoved;

    static HungryGuestsPlayVerification()
    {
        EditorApplication.update += Check;
    }

    [MenuItem("Tools/HungryGuests/Verify Play Flow")]
    private static void StartVerification()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        EditorSceneManager.OpenScene("Assets/01.Scene/HungryGuests.unity");
        File.WriteAllText(Request, "");
        EditorApplication.isPlaying = true;
    }

    private static void Check()
    {
        if (!EditorApplication.isPlaying || !File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        var game = UnityEngine.Object.FindObjectOfType<HungryGuestsGame>();
        if (game == null)
            return;

        try
        {
            var round = (RestaurantRound)Field(game, "round").GetValue(game);
            switch (stage)
            {
                case 0:
                    Call(game, "Begin");
                    Require(game.guests[0].agent.isOnNavMesh && game.guests[1].agent.isOnNavMesh, "both guests are on the baked NavMesh");
                    skeletonStart = game.guests[1].transform.position.x;
                    Use(game, game.pickupPoints[0].position + Vector3.back * .82f, 0);
                    Require(round.Held == RestaurantFood.Bread, "bread is carried");
                    Use(game, game.tables[0].interactionPoint.position + Vector3.back * .74f, 2);
                    Require(round.FoodAt(0) == RestaurantFood.Bread, "bread is on the left");
                    Next();
                    break;
                case 1:
                    skeletonMoved |= game.guests[1].transform.position.x > skeletonStart + .12f;
                    if (round.ServedCount == 1)
                    {
                        Require(skeletonMoved, "skeleton really moved away from bread");
                        Use(game, game.pickupPoints[1].position + Vector3.back * .82f, 1);
                        Use(game, game.tables[1].interactionPoint.position + Vector3.back * .74f, 3);
                        Next();
                    }
                    else
                        Require(Time.time - stageStart < 8f, "slime reached bread and ate it");
                    break;
                case 2:
                    if (round.State == RestaurantRoundState.Won)
                    {
                        Call(game, "Begin");
                        Require(round.ServedCount == 0 && round.Held == RestaurantFood.None, "restart resets orders and carry");
                        round.Advance(20.5f);
                        Next();
                    }
                    else
                        Require(Time.time - stageStart < 8f, "skeleton reached soup and both orders won");
                    break;
                case 3:
                    if (game.tables[0].bitten.activeSelf || game.tables[1].bitten.activeSelf)
                    {
                        Require(round.TimeLeft < 35f, "table bite costs time");
                        round.Advance(60f);
                        Require(round.State == RestaurantRoundState.Lost, "timeout loses the round");
                        Call(game, "Begin");
                        Require(!game.tables[0].bitten.activeSelf && !game.tables[1].bitten.activeSelf
                            && round.TimeLeft == 60f, "restart repairs both tables and resets the timer");
                        Finish("PASS NavMesh movement, bread attraction and avoidance, soup serving, win, bite, timeout and restart.");
                    }
                    else
                        Require(Time.time - stageStart < 6f, "waiting guest damages a visible table");
                    break;
            }
        }
        catch (Exception error)
        {
            Finish("FAIL " + error);
        }
    }

    private static void Use(HungryGuestsGame game, Vector3 position, int expectedStation)
    {
        position.y = 0;
        game.player.enabled = false;
        game.player.transform.position = position;
        game.player.enabled = true;
        int nearby = (int)Call(game, "FindNearbyStation");
        Require(nearby == expectedStation, "interaction targeted station " + expectedStation);
        Field(game, "nearby").SetValue(game, nearby);
        Call(game, "UseStation");
    }

    private static FieldInfo Field(HungryGuestsGame game, string name) { return game.GetType().GetField(name, PrivateInstance); }
    private static object Call(HungryGuestsGame game, string name) { return game.GetType().GetMethod(name, PrivateInstance).Invoke(game, null); }
    private static void Next() { stage++; stageStart = Time.time; }
    private static void Require(bool condition, string label) { if (!condition) throw new InvalidOperationException(label); }

    private static void Finish(string result)
    {
        File.WriteAllText(Report, result);
        File.Delete(Request);
        if (result.StartsWith("PASS", StringComparison.Ordinal))
            Debug.Log(result);
        else
            Debug.LogError(result);
        EditorApplication.isPlaying = false;
    }
}
