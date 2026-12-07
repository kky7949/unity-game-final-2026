using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
internal static partial class HungryGuestsPlayVerification
{
    private const string Request = "Temp/HungryGuestsFlow.request";
    private const string Report = "Temp/HungryGuestsFlow.txt";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int stage = -1;
    private static float stageStart;
    private static int firstBittenTable;
    private static Transform canvas;
    private static readonly bool[] sawWalking = new bool[2];
    private static readonly bool[] sawSitting = new bool[2];
    private static readonly bool[] sawChairPull = new bool[2];
    private static readonly Vector3[] chairRest = new Vector3[2];
    private static bool recordedChairs;
    private static float closingTime = -1f;
    private static float closingStartedAt;
    private static int closingStep;
    private static Vector3 indoorCameraPosition;
    private static Quaternion indoorCameraRotation;
    private static bool sawWorkArrival;
    private static bool walkedStreet;
    private static bool biteTimerPrimed;
    private static float warningClockWhenPlated;
    private static bool sawSeparateEntry;
    private static bool sawClockBeforeSecondSeat;
    private static bool sawMealCrumbs;
    private static bool sawDoorSound;
    private static float enteredAt = -1f;
    private static bool openedAtDoor;
    private static bool returnedAfterOutdoorArrival;
    private static readonly bool[] sawStreetGuest = new bool[2];
    private static readonly bool[] sawEastDeparture = new bool[2];
    private static bool sawOpeningDelay;
    private const string HintPreference = "HungryGuests.InteractionHints";
    private static bool hadHintPreference;
    private static bool originalHintValue;
    private static bool restoreHintPreference;
    private static int singleOrderTable;
    private static RestaurantFood expectedSingleOrder;
    private static int rewardStep;
    private static float travelerStart;
    private static bool sawTravelerMove;
    private static bool sawRoute;
    private static bool sawStoredCard;
    private static float cardPreviewAt;
    private const string SeenPerksPreference = "HungryGuests.SeenPerks";
    private static int originalSeenPerks = -1;

    static HungryGuestsPlayVerification()
    {
        EditorApplication.update += Check;
    }

    [MenuItem("Tools/HungryGuests/Verify Play Flow")]
    public static void StartVerification()
    {
        StartInScene("Assets/01.Scene/Title.unity", "");
    }

    [MenuItem("Tools/HungryGuests/Verify Anger and Queue Raids")]
    private static void StartRaidVerification()
    {
        StartInScene(HungryGuestsBuildTools.DinnerRushPath, "raid");
    }

    [MenuItem("Tools/HungryGuests/Verify Closing Cinematic")]
    private static void StartClosingVerification()
    {
        StartInScene("Assets/01.Scene/HungryGuests.unity", "closing");
    }

    [MenuItem("Tools/HungryGuests/Verify Day 7 Recipes and Audio")]
    private static void StartFinalRecipeVerification()
    {
        StartInScene(HungryGuestsBuildTools.FinalServicePath, "recipes");
    }

    private static void StartInScene(string scene, string scenario)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            (!IsBatchRun() && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()))
            return;
        if (!File.Exists(scene))
        {
            Finish("FAIL Missing verification scene " + scene);
            return;
        }
        EditorSceneManager.OpenScene(scene);
        if (File.Exists(Report))
            File.Delete(Report);
        File.WriteAllText(Request, scenario);
        EditorApplication.isPlaying = true;
    }

    private static void Check()
    {
        if (!EditorApplication.isPlaying || !File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        if (stage == -1 && IsBatchRun())
            AudioListener.volume = 0f;
        var game = UnityEngine.Object.FindObjectOfType<HungryGuestsGame>();
        try
        {
            if (File.ReadAllText(Request) == "context-hud")
            {
                CheckContextHud(game);
                return;
            }
            if (File.ReadAllText(Request) == "guides")
            {
                CheckPreOpeningGuides(game);
                return;
            }
            if (File.ReadAllText(Request) == "furniture")
            {
                CheckFurniturePlacement(game);
                return;
            }
            if (File.ReadAllText(Request) == "recipes")
            {
                CheckFinalRecipes(game);
                return;
            }
            if (File.ReadAllText(Request) == "art")
            {
                CheckTitleAndOpening(game);
                return;
            }
            if (File.ReadAllText(Request) == "waste")
            {
                CheckWasteAndTableTurnover(game);
                return;
            }
            if (File.ReadAllText(Request) == "campaign")
            {
                CheckCampaign(game);
                return;
            }
            if (stage == -1 && File.ReadAllText(Request) == "closing")
            {
                if (game == null || ((RestaurantRound)Field(game, "round").GetValue(game)).TimeLeft <= 0f)
                    return;
                HungryGuestsJourney.StartJourney();
                stage = 10;
                stageStart = Time.time;
                return;
            }
            if (File.ReadAllText(Request) == "raid")
            {
                CheckDinnerRaids(game);
                return;
            }
            if ((stage == -1 || stage == 9) && SceneManager.GetActiveScene().name == "Title")
            {
                Require(game == null, "the title scene contains no restaurant controller");
                var menu = GameObject.Find("Title UI");
                Require(menu != null && menu.GetComponent<Canvas>() != null, "the title scene has its own Canvas");
                canvas = menu.transform;
                if (stage == -1)
                    CheckTitleOptions(menu.GetComponent<HungryGuestsTitle>().options);
                Click("Title/Panel/Start Service");
                Next();
                return;
            }
            if (stage == 9 || game == null)
            {
                Require(Time.time - stageStart < 10f, "the requested scene opened");
                return;
            }
            if (game.GetComponent<HungryGuestsOpeningIntro>() != null &&
                (bool)typeof(HungryGuestsOpeningIntro).GetProperty("IsPlaying", PrivateInstance)
                    .GetValue(game.GetComponent<HungryGuestsOpeningIntro>(), null))
                return;
            var round = (RestaurantRound)Field(game, "round").GetValue(game);
            if (stage >= 10)
            {
                CheckKitchen(game, round);
                return;
            }
            switch (stage)
            {
                case 0:
                    var root = GameObject.Find("Restaurant UI");
                    Require(root != null && root.GetComponent<Canvas>() != null, "the scene has a Restaurant UI Canvas");
                    canvas = root.transform;
                    Require(UnityEngine.Object.FindObjectOfType<EventSystem>() != null, "the Canvas can receive clicks");
                    Require(canvas.Find("Title") == null, "the title UI is separate from the playing scene");
                    CheckScreen("HUD");
                    Require(game.entranceStart != null && game.entranceInside != null, "the entrance is wired in the scene");
                    var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
                    if (!sawWorkArrival)
                    {
                        Require(round.State == RestaurantRoundState.Waiting, "the restaurant starts closed");
                        Require(!canvas.Find("HUD/Service Status").gameObject.activeSelf &&
                            !canvas.Find("HUD/Interaction Bar").gameObject.activeSelf &&
                            !canvas.Find("HUD/Tutorial Interaction").gameObject.activeSelf,
                            "the commute hides service status, the bottom bar, and interaction prompts");
                        var look = game.playerModel.GetComponent<HungryGuestsPlayerLook>();
                        Require(look != null && look.body.Find("Apron Front") != null && look.leftLeg != null && look.rightArm != null,
                            "the player's face, apron, arms and legs are wired");
                        Require(camera != null && camera.IsOutside && GameObject.Find("Storefront") != null,
                            "the player starts outside with the storefront visible");
                        Require(round.TimeLeft == 60f && !game.guests[0].HasEntered && !game.guests[1].HasEntered,
                            "service and the guests wait for work arrival");
                        var sign = GameObject.Find("Shop Sign").transform;
                        if (!walkedStreet)
                        {
                            Require(camera.StorefrontReveal == 0f && game.gameCamera.WorldToViewportPoint(sign.position).x > 1f,
                                "the shop sign starts outside the first shot");
                            float courtyard = camera.revealTo.position.x + .40f;
                            game.player.Move(Vector3.right * (courtyard - game.player.transform.position.x));
                            Require(game.player.transform.position.x > camera.revealTo.position.x,
                                "the player can walk from the street through the west opening");
                            walkedStreet = true;
                            break;
                        }
                        if (Vector3.Distance(game.gameCamera.transform.position, camera.workView.position) > .25f)
                        {
                            Require(Time.time - stageStart < 5f, "the street camera blends into the storefront shot");
                            break;
                        }
                        float framing = game.gameCamera.WorldToViewportPoint(sign.position).x;
                        Require(framing > .20f && framing < .80f, "the shop sign has entered the frame");
                        game.player.Move(Vector3.right * -game.player.transform.position.x);
                        game.player.Move(Vector3.forward * (camera.doorway.position.z - game.player.transform.position.z + .60f));
                        Require(!camera.IsOutside, "the player can turn from the street into the restaurant");
                        sawWorkArrival = true;
                        break;
                    }
                    Require(camera.doorSound != null && camera.doorSound.clip != null && !camera.doorSound.playOnAwake,
                        "the door has an opening clip enabled only by proximity");
                    sawDoorSound |= camera.doorSound.isPlaying;
                    if (!openedAtDoor)
                    {
                        if (enteredAt < 0f)
                            enteredAt = Time.time;
                        Require(round.State == RestaurantRoundState.Waiting && round.TimeLeft == 60f &&
                            !game.guests[0].HasEntered && !game.guests[1].HasEntered && game.shopStatusSign.text == "CLOSED",
                            "walking into the restaurant leaves the sign, timer and guest arrival waiting");
                        if (Time.time - enteredAt < 3.5f)
                            break;

                        if (!camera.IsOutside)
                        {
                            Require(GameObject.Find("Storefront") == null && GameObject.Find("Entrance Label") == null &&
                                !game.shopStatusSign.gameObject.activeInHierarchy,
                                "interior framing hides the facade and both entrance signs");
                            Require(camera.outdoorRenderers.Length > 0 && AllOutdoorRenderers(camera, false),
                                "the inside camera hides pavement, street and outdoor bin renderers");
                            Require(!canvas.Find("HUD/Service Status").gameObject.activeSelf, "preparation keeps the service HUD hidden");
                            WalkThroughDoor(game, true);
                            break;
                        }
                        if (!game.shopStatusSign.gameObject.activeInHierarchy)
                            break;
                        var keycap = canvas.Find("HUD/Tutorial Interaction/Keycap").GetComponent<Image>();
                        var verb = canvas.Find("HUD/Tutorial Interaction/Action").GetComponent<Image>();
                        Require(keycap.sprite != null && keycap.sprite.name == "Rounded Keycap" && verb.sprite == null,
                            "the keycap has rounded corners while the action label stays rectangular");
                        Vector3 approach = game.outdoorOpeningPoint.position - game.player.transform.position;
                        approach.y = 0f;
                        game.player.Move(approach);
                        int station = (int)Call(game, "FindNearbyStation");
                        Require(station == game.pickupPoints.Length + game.tables.Length, "the player can walk from the entry to the outdoor sign");
                        Field(game, "nearby").SetValue(game, station);
                        var hint = new object[] { Vector3.zero, null };
                        Require((bool)game.GetType().GetMethod("TryInteractionHint", PrivateInstance).Invoke(game, hint) &&
                            (string)hint[1] == "개점" && ((Vector3)hint[0]).y > game.shopStatusSign.transform.position.y,
                            "the opening cue sits above the exterior sign without obscuring it");
                        Call(game, "UseStation");
                        Require(round.State == RestaurantRoundState.Playing && game.shopStatusSign.text == "OPEN" &&
                            round.TimeLeft == 60f, "using the sign opens a full shift");
                        openedAtDoor = true;
                        stageStart = Time.time;
                        break;
                    }
                    if (!returnedAfterOutdoorArrival)
                    {
                        if (Time.time - stageStart < 2.35f)
                        {
                            sawOpeningDelay = true;
                            Require(!game.guests[0].HasEntered && !game.guests[1].HasEntered, "the guests wait after the sign flips OPEN");
                        }
                        sawSeparateEntry |= game.guests[0].HasEntered && !game.guests[1].HasEntered;
                        for (int index = 0; index < game.guests.Length; index++)
                        {
                            var guest = game.guests[index];
                            var start = index == 0 ? game.workStart : game.eastStreetStart;
                            float fromStart = (guest.transform.position.x - start.position.x) * (index == 0 ? 1f : -1f);
                            sawStreetGuest[index] |= guest.HasEntered && fromStart > .4f && fromStart < 3f &&
                                Mathf.Abs(guest.transform.position.z - start.position.z) < .15f;
                        }
                        Require(round.TimeLeft == 60f && Time.time - stageStart < 12f, "guests walk in from both streets before the clock runs");
                        if (!sawStreetGuest[0] || !sawStreetGuest[1])
                            break;
                        Require(sawOpeningDelay && game.gameCamera.orthographicSize > 4f, "the outdoor camera widens after the opening delay");
                        WalkThroughDoor(game, false);
                        returnedAfterOutdoorArrival = true;
                        break;
                    }
                    Require(GameObject.Find("bread plate") == null && GameObject.Find("bowl-soup plate") == null,
                        "there are no decorative plates on the empty tables");
                    Require(game.dishes[0].transform.Find("Serving Plate") != null, "bread travels on its own serving plate");
                    for (int index = 0; index < game.tables.Length; index++)
                    {
                        var table = game.tables[index];
                        Require(table.chair != null && table.seatPoint.parent == table.chair, "seat is attached to its chair");
                        if (!recordedChairs)
                            chairRest[index] = table.chair.position;
                        sawChairPull[index] |= Vector3.Dot(table.chair.position - chairRest[index], table.seatPoint.forward) < -.20f;
                    }
                    recordedChairs = true;
                    if (!GuestsAreAtTables(game))
                    {
                        sawSeparateEntry |= game.guests[0].HasEntered && !game.guests[1].HasEntered;
                        for (int index = 0; index < game.guests.Length; index++)
                        {
                            var guest = game.guests[index];
                            sawWalking[index] |= guest.agent.enabled && guest.agent.isOnNavMesh;
                            sawSitting[index] |= guest.IsSittingDown;
                        }
                        if (!round.ServiceStarted)
                            Require(round.TimeLeft == 60f, "the service timer waits for the first guest to sit");
                        sawClockBeforeSecondSeat |= round.TimeLeft < 60f && game.guests[0].IsSeated && !game.guests[1].IsSeated;
                        Require(Time.time - stageStart < 24f, "both guests enter and sit at their own tables");
                        break;
                    }
                    Require(sawSeparateEntry && sawWalking[0] && sawWalking[1] && sawSitting[0] && sawSitting[1],
                        "both guests enter on separate cues, walk and animate into their seats");
                    Require(sawClockBeforeSecondSeat, "the first guest can start service before the second is seated");
                    Require(sawDoorSound, "the opening clip actually plays while the camera switches indoors");
                    Require(GameObject.Find("Storefront") == null, "the storefront is out of the way during indoor service");
                    indoorCameraPosition = game.gameCamera.transform.position;
                    indoorCameraRotation = game.gameCamera.transform.rotation;
                    Require(sawChairPull[0] && sawChairPull[1] &&
                        Vector3.Distance(game.tables[0].chair.position, chairRest[0]) < .01f &&
                        Vector3.Distance(game.tables[1].chair.position, chairRest[1]) < .01f, "both chairs pull back and return");
                    CheckSeatedPose(game);
                    Require(canvas.Find("HUD/Service Status").gameObject.activeSelf &&
                        !canvas.Find("HUD/Service Status/Stage").gameObject.activeSelf, "service shows a compact counter without a stage header");
                    Require(canvas.Find("HUD/Slime Status/Status").GetComponent<Text>().text == "주문 · 빵" &&
                        canvas.Find("HUD/Skeleton Status/Status").GetComponent<Text>().text == "주문 · 수프",
                        "orders are shown after the guests sit");
                    CheckTutorial(game);
                    PlaceBread(game, 1);
                    Require(round.FoodAt(1) == RestaurantFood.Bread, "bread can be misplaced on the skeleton's table");
                    Next();
                    break;
                case 1:
                    if (Time.time - stageStart < 1f)
                        break;
                    Require(round.ServedCount == 0 && GuestsAreAtTables(game), "guests stay assigned and wrong food is ignored");
                    Use(game, game.tables[1].interactionPoint.position + Vector3.back * .74f, 3);
                    Use(game, game.tables[0].interactionPoint.position + Vector3.back * .74f, 2);
                    Require(round.FoodAt(0) == RestaurantFood.Bread, "the player can correct a misplaced dish");
                    Next();
                    break;
                case 2:
                    sawMealCrumbs |= game.effects.crumbs.particleCount > 0;
                    if (round.ServedCount == 1)
                    {
                        Require(sawMealCrumbs && game.effects.eatingSound != null && Time.time - stageStart >= 2f &&
                            game.guests[0].IsSeated, "a meal takes longer and the guest remains seated after it finishes");
                        Use(game, game.pickupPoints[1].position + Vector3.back * .82f, 1);
                        Use(game, game.tables[1].interactionPoint.position + Vector3.back * .74f, 3);
                        Next();
                    }
                    else
                        Require(Time.time - stageStart < 8f, "slime reached bread and ate it");
                    break;
                case 3:
                    for (int index = 0; index < game.guests.Length; index++)
                    {
                        var guest = game.guests[index];
                        sawEastDeparture[index] |= guest.HasEntered && guest.transform.position.x > 3f &&
                            Mathf.Abs(guest.transform.position.z - game.eastStreetStart.position.z) < .15f;
                    }
                    if (round.State == RestaurantRoundState.Closing)
                    {
                        CheckScreen("HUD");
                        if (closingTime < 0f)
                        {
                            closingTime = round.TimeLeft;
                            closingStartedAt = Time.time;
                            Use(game, game.closePoint.position, 0);
                            Require(round.State == RestaurantRoundState.Closing, "cannot close before clearing the tables");
                        }
                        Require(round.TimeLeft == closingTime, "the timer is paused throughout cleanup");
                        if (Time.time - closingStartedAt < .85f)
                            Require(game.guests[1].IsSeated, "the final guest pauses before standing up");
                        if (!game.guests[0].HasDeparted || !game.guests[1].HasDeparted)
                        {
                            Require(Time.time - stageStart < 17f, "both guests leave by the longer east lane");
                            break;
                        }
                        if (closingStep == 0)
                        {
                            Require(sawEastDeparture[0] && sawEastDeparture[1], "both guests visibly walk along the east lane before disappearing");
                            Require(game.tables[0].dirtyDish.activeSelf && game.tables[1].dirtyDish.activeSelf,
                                "both emptied dishes are visible on the tables");
                            CollectDish(game, round, 0);
                            WalkThroughDoor(game, true);
                            closingStep++;
                        }
                        else if (closingStep == 1 && CourtyardShotReady(game))
                        {
                            Require(round.HeldDirtyTable == 0, "carrying a dish outside preserves the held dish");
                            Use(game, game.trashPoint.position, 1);
                            Require(round.HeldDirtyTable < 0 && !round.HasDirtyDish(0), "the outdoor bin clears the dish");
                            WalkThroughDoor(game, false);
                            closingStep++;
                        }
                        else if (closingStep == 2 && InsideShotReady(game))
                        {
                            CollectDish(game, round, 1);
                            WalkThroughDoor(game, true);
                            closingStep++;
                        }
                        else if (closingStep == 3 && CourtyardShotReady(game))
                        {
                            Use(game, game.trashPoint.position, 1);
                            Require(round.HeldDirtyTable < 0 && !round.HasDirtyDish(1), "the second outdoor disposal clears the other table");
                            WalkThroughDoor(game, false);
                            closingStep++;
                        }
                        else if (closingStep == 4 && InsideShotReady(game))
                        {
                            Use(game, game.closePoint.position, 0);
                            Require(round.State == RestaurantRoundState.Closing && round.IsSignOpen,
                                "the counter refuses to end a clean shift while the sign is OPEN");
                            WalkThroughDoor(game, true);
                            closingStep++;
                        }
                        else if (closingStep == 5 && CourtyardShotReady(game))
                        {
                            Use(game, game.outdoorOpeningPoint.position, game.pickupPoints.Length + game.tables.Length);
                            Require(round.State == RestaurantRoundState.Closing && !round.IsSignOpen && game.shopStatusSign.text == "CLOSED",
                                "turning the sign closes the door to service without prematurely finishing the shift");
                            WalkThroughDoor(game, false);
                            closingStep++;
                        }
                        else if (closingStep == 6 && InsideShotReady(game))
                        {
                            Use(game, game.closePoint.position, 0);
                            Require(round.State == RestaurantRoundState.Won && game.shopStatusSign.text == "CLOSED",
                                "clean tables and a CLOSED sign let the counter finish the shift");
                        }
                        Require(Time.time - stageStart < 30f, "the exterior camera follows the player and returns indoors");
                        break;
                    }
                    if (round.State == RestaurantRoundState.Won)
                    {
                        CheckScreen("Results");
                        Require(canvas.Find("Results/Panel/Result Title").GetComponent<Text>().text == "1일차 마감 완료",
                            "the result Canvas displays the win");
                        Click("Settings Gear");
                        Click("Game Settings/Panel/Retry");
                        Require(round.ServedCount == 0 && round.Held == RestaurantFood.None, "restart resets orders and carry");
                        Next();
                    }
                    else
                        Require(Time.time - stageStart < 8f, "the skeleton reached soup and both orders were served");
                    break;
                case 4:
                    if (!OpenAfterRestart(game, round))
                        break;
                    if (GuestsAreAtTables(game) && round.TimeLeft > 40f)
                        round.Advance(round.TimeLeft - 40f);
                    if ((int)Field(game, "bitingGuest").GetValue(game) == 0)
                    {
                        Require(canvas.Find("HUD/Notice").gameObject.activeSelf &&
                            canvas.Find("HUD/Notice/Message").GetComponent<Text>().text.Contains("주의"),
                            "the HUD shows the attack warning");
                        float remaining = (float)Field(game, "biteDeadline").GetValue(game) - Time.time;
                        float expectedClock = 60f - RestaurantShiftRules.SeatedPatienceSeconds(1) - (3f - remaining);
                        Require(Mathf.Abs(round.TimeLeft - expectedClock) < .7f &&
                            !round.IsTableBitten(0) && !round.IsTableBitten(1),
                            "the warning spends only elapsed time and does not damage a table");
                        Require(remaining > 0f && remaining <= 3f, "the warning lasts three seconds");
                        if (remaining > .30f)
                            break;
                        int target = (int)Field(game, "bitingTable").GetValue(game);
                        Require(target == 0, "slime targets its assigned table");
                        warningClockWhenPlated = round.TimeLeft;
                        PlaceBread(game, target);
                        Require(!round.WasServed(RestaurantFood.Bread), "bread is plated before it is eaten");
                        Next();
                    }
                    else
                        Require(Time.time - stageStart < 28f, "the slime warns after its first-day patience time");
                    break;
                case 5:
                    if (round.WasServed(RestaurantFood.Bread) && (int)Field(game, "bitingGuest").GetValue(game) != 0)
                    {
                        Require(!round.IsTableBitten(0) && !round.IsTableBitten(1) &&
                            warningClockWhenPlated - round.TimeLeft < 4f,
                            "last-second plating protects the table through the eating animation without a penalty");
                        Call(game, "Begin");
                        Next();
                    }
                    else
                        Require(Time.time - stageStart < 5f, "the warned slime can reach and eat bread");
                    break;
                case 6:
                    if (!OpenAfterRestart(game, round))
                        break;
                    if (!biteTimerPrimed)
                    {
                        Require(Time.time - stageStart < 24f, "after restarting the two guests finish their arrival");
                        if (!GuestsAreAtTables(game))
                            break;
                        round.Advance(Mathf.Max(0f, round.TimeLeft - 40f));
                        stageStart = Time.time;
                        biteTimerPrimed = true;
                    }
                    if (game.tables[0].bitten.activeSelf || game.tables[1].bitten.activeSelf)
                    {
                        Require(game.effects.crumbs.particleCount > 0, "biting a table emits wood crumbs");
                        firstBittenTable = game.tables[0].bitten.activeSelf ? 0 : 1;
                        float expectedAfterBite = 60f - RestaurantShiftRules.SeatedPatienceSeconds(1) - 3f - round.BitePenalty;
                        Require(round.IsTableBitten(firstBittenTable) && !game.tables[firstBittenTable].intact.activeSelf &&
                            firstBittenTable == 0 && Mathf.Abs(round.TimeLeft - expectedAfterBite) < .7f,
                            "missing the window causes a bite and deducts five seconds from the slime's table");
                        PlaceBread(game, firstBittenTable);
                        Next();
                    }
                    else
                        Require(Time.time - stageStart < 10f, "after seating, the warning leads to a visible table bite");
                    break;
                case 7:
                    if (round.WasServed(RestaurantFood.Bread) && round.IsTableBitten(1 - firstBittenTable))
                    {
                        Require(game.tables[firstBittenTable].bitten.activeSelf && game.tables[1 - firstBittenTable].bitten.activeSelf,
                            "the bitten table stays usable and the second guest can bite the other table");
                        round.Advance(60f);
                        Require(round.State == RestaurantRoundState.Lost, "timeout loses the round");
                        Call(game, "Begin");
                        Require(!game.tables[0].bitten.activeSelf && !game.tables[1].bitten.activeSelf
                            && round.TimeLeft == 60f && round.State == RestaurantRoundState.Waiting &&
                            game.shopStatusSign.text == "CLOSED", "restart repairs both tables and returns to closed preparation");
                        Next();
                    }
                    else
                        Require(Time.time - stageStart < 12f, "the bitten table can serve bread and the remaining guest bites the other table");
                    break;
                case 8:
                    if (!OpenAfterRestart(game, round))
                        break;
                    if (round.State == RestaurantRoundState.Playing)
                    {
                        round.SeatGuest(RestaurantFood.Bread);
                        round.Advance(60f);
                        break;
                    }
                    CheckScreen("Results");
                    Require(canvas.Find("Results/Panel/Result Title").GetComponent<Text>().text == "영업 시간이 끝났어요",
                        "the result Canvas displays the timeout");
                    Click("Settings Gear");
                    Click("Game Settings/Panel/Back to Title");
                    Next();
                    break;
            }
        }
        catch (Exception error)
        {
            Finish("FAIL " + error);
        }
    }

    private static void CheckKitchen(HungryGuestsGame game, RestaurantRound round)
    {
        if (stage == 10)
        {
            Require(!game.hasKitchen, "a new game begins at stage 1");
            round.TryOpen();
            for (int table = 0; table < game.tables.Length; table++)
            {
                var food = RestaurantRound.OrderFor(table);
                Require(round.TryTake(food) && round.TryUseTable(table) && round.TryServe(food, table), "stage 1 generates a completion result");
            }
            for (int table = 0; table < game.tables.Length; table++)
                Require(round.TryCollectDish(table) && round.TryEmptyDish(), "stage 1 completes cleanup");
            Require(round.TryCloseSign() && round.TryClose(), "stage 1 completes closing");
            canvas = GameObject.Find("Restaurant UI").transform;
            Next();
            return;
        }
        if (stage == 11)
        {
            var ui = canvas.GetComponent<HungryGuestsCanvas>();
            if (Array.Exists(ui.rewardButtons, button => !button.interactable))
                return;
            if (rewardStep == 0)
            {
                Require(ui.rewardPanel.activeInHierarchy && !ui.journeyRoute.gameObject.activeInHierarchy &&
                    ui.rewardButtons.Length == 3 && !ui.resultCount.gameObject.activeInHierarchy &&
                    ui.rewardPanel.transform.Find("Closing Title").GetComponent<Text>().text == "1일차 마감 완료",
                    "closing automatically deals three cards with the completion heading");
                originalSeenPerks = PlayerPrefs.GetInt(SeenPerksPreference, -2);
                PlayerPrefs.SetInt(SeenPerksPreference, 0);
                for (int index = 0; index < ui.rewardButtons.Length; index++)
                {
                    Require(HungryGuestsJourney.Offer(index) != RestaurantPerk.FastCooking &&
                        ui.rewardButtons[index].transform.Find("Detail").GetComponent<Text>().text == "뒤집기",
                        "each opening card starts face down and excludes cooking speed");
                    Click("Results/Reward Cards/Choose Reward " + index);
                }
                rewardStep++;
                return;
            }
            Require(Array.TrueForAll(ui.rewardButtons, button => button.transform.Find("New").gameObject.activeInHierarchy) &&
                HungryGuestsJourney.SelectionCount == 0, "all three cards can be revealed before choosing");
            if (File.ReadAllText(Request) == "closing" && !IsBatchRun())
            {
                if (cardPreviewAt == 0f)
                {
                    Application.CaptureScreenshot("Temp/ClosingCardsPreview.png");
                    cardPreviewAt = Time.realtimeSinceStartup;
                }
                if (Time.realtimeSinceStartup - cardPreviewAt < .3f)
                    return;
            }
            Click("Results/Reward Cards/Choose Reward 1");
            Require(HungryGuestsJourney.SelectionCount == 1 && HungryGuestsJourney.CollectedPerk == HungryGuestsJourney.Offer(1),
                "only the chosen card enters the collection");
            Next();
            return;
        }

        if (stage == 12 && !game.hasKitchen)
        {
            var ui = canvas.GetComponent<HungryGuestsCanvas>();
            sawStoredCard |= !string.IsNullOrEmpty(ui.dockLabel.text);
            if (ui.journeyRoute.gameObject.activeInHierarchy)
            {
                if (!sawRoute)
                    travelerStart = ui.dayTraveler.anchoredPosition.x;
                sawRoute = true;
                sawTravelerMove |= ui.dayTraveler.anchoredPosition.x > travelerStart + 8f;
            }
            Require(Time.time - stageStart < 8f, "the game loads Day 2 automatically after the card enters the album and the route animates");
            return;
        }
        Require(game.hasKitchen && SceneManager.GetActiveScene().name == "Stage2Kitchen", "the main flow is now in the stage 2 scene");
        int sign = game.pickupPoints.Length + game.tables.Length;
        if (stage == 12)
        {
            bool commuting = (bool)game.GetType().GetProperty("ArrivingForWork", PrivateInstance).GetValue(game, null);
            float startingTime = HungryGuestsJourney.HasPerk(RestaurantPerk.Overtime) ? 195f : 180f;
            Require(sawStoredCard && sawRoute && sawTravelerMove && commuting && Vector3.Distance(game.player.transform.position, game.workStart.position) < .2f &&
                round.State == RestaurantRoundState.Waiting && round.TimeLeft == startingTime && game.guests.Length == 4 &&
                game.guests[0].alternativeModel != null && GameObject.Find("Stage 2 Kitchen") != null,
                "the icon travels before Day 2 begins on the commute with four guests and the correct service time");
            Require(round.BitePenalty == (HungryGuestsJourney.HasPerk(RestaurantPerk.TableBracing) ? 3f : 5f),
                "a selected table reinforcement carries to Day 2");
            Require(game.effects.breadBite.name == "meal_toast_bite" && game.effects.breadChew.name == "meal_toast_chew" &&
                game.effects.soupSip.name == "meal_soup_sip", "the new bite, chew and sip recordings are bound in the kitchen scene");
            var album = UnityEngine.Object.FindObjectOfType<HungryGuestsCanvas>();
            album.OpenAlbum();
            Require(album.albumOverlay.activeInHierarchy && !string.IsNullOrEmpty(album.albumName.text) &&
                !string.IsNullOrEmpty(album.albumDescription.text), "Day 2 can inspect the collected ability in the album");
            album.CloseOverlay();
            Require(game.effects.platePickup.name == "plate_pickup" && game.effects.plateDiscard.name == "plate_bin" &&
                game.gameCamera.GetComponent<HungryGuestsCamera>().doorSound.clip.name == "door_bell",
                "the plate sounds and the bell are wired");
            if (File.ReadAllText(Request) == "closing")
            {
                var music = (bool)typeof(HungryGuestsSoundscape).GetProperty("PlayingMusic",
                    BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null);
                Require(music && album.settingsButton.transform.Find("Gear Core") != null,
                    "both music players are running and the gear is drawn without a font glyph");
                album.OpenGameSettings();
                Require(album.settingsOverlay.activeInHierarchy && album.settingsRetry.gameObject.activeInHierarchy,
                    "the gear opens settings with restart and title navigation");
                album.CloseOverlay();
                WalkThroughDoor(game, false);
                Next();
                return;
            }
            Use(game, game.outdoorOpeningPoint.position, sign);
            WalkThroughDoor(game, false);
            Vector3 corridor = new Vector3(0f, game.player.transform.position.y, 4.5f);
            game.player.Move(corridor - game.player.transform.position);
            Require(game.player.transform.position.z > 4f, "the kitchen is reachable on foot through the central passage");
            Use(game, KitchenApproach(game, 0), 0);
            Require(round.Held == RestaurantFood.None && !game.dishes[0].activeSelf, "an uncooked dish cannot be picked up");
            var kitchen = (RestaurantKitchen)Field(game, "kitchen").GetValue(game);
            Cook(game, true, true, .75f);
            Require(kitchen.ProgressAt(0) > 0f && !kitchen.IsReady(0) && game.effects.cookingSource.isPlaying &&
                game.effects.cookingSource.clip == game.effects.cookingSounds[0] &&
                game.effects.cookingSource.clip.name == "kitchen_oven_recording" &&
                UnityEngine.Object.FindObjectOfType<HungryGuestsCanvas>().cookingOutline != null,
                "the runtime starts a timed cooking hold with the rounded outline and oven loop");
            Cook(game, false, false, .1f);
            Require(kitchen.ProgressAt(0) == 0f && !kitchen.IsReady(0) && !game.effects.cookingSource.isPlaying,
                "release cancels unfinished cooking and stops its sound");
            PositionPlayer(game, KitchenApproach(game, 1));
            Field(game, "nearby").SetValue(game, (int)Call(game, "FindNearbyStation"));
            Cook(game, true, true, .5f);
            Require(game.effects.cookingSource.isPlaying && game.effects.cookingSource.clip == game.effects.cookingSounds[1] &&
                game.effects.cookingSource.clip.name == "kitchen_pot_recording", "the soup station plays the stockpot recording");
            Cook(game, false, false, .1f);
            Next();
            return;
        }
        if (stage == 13)
        {
            if (File.ReadAllText(Request) == "closing")
            {
                var soundscape = UnityEngine.Object.FindObjectOfType<HungryGuestsSoundscape>();
                var street = (AudioSource)typeof(HungryGuestsSoundscape).GetField("street", PrivateInstance).GetValue(soundscape);
                var dining = (AudioSource)typeof(HungryGuestsSoundscape).GetField("dining", PrivateInstance).GetValue(soundscape);
                float musicGain = HungryGuestsSettings.MusicVolume;
                if (dining.volume < .18f * musicGain || street.volume > .04f * musicGain)
                {
                    Require(Time.time - stageStart < 3f, "entering the restaurant fades up the dining track and lowers the street track");
                    return;
                }
                Finish("PASS automatic closing deal, three reveals and one stored ability, route and fade, Day 2 album, settings gear and outside-to-inside music crossfade.");
                return;
            }
            if (round.FirstOrderAt(0) == RestaurantFood.None || round.FirstOrderAt(1) == RestaurantFood.None)
            {
                Require(Time.time - stageStart < 26f, "both guests walk, sit and choose orders in stage 2");
                return;
            }
            singleOrderTable = 0;
            Require(round.SecondOrderAt(0) == RestaurantFood.None && round.SecondOrderAt(1) == RestaurantFood.None,
                "both guests request a single dish on Day 2");
            expectedSingleOrder = round.FirstOrderAt(singleOrderTable);
            var wrong = expectedSingleOrder == RestaurantFood.Bread ? RestaurantFood.Soup : RestaurantFood.Bread;
            CookAndServeDish(game, round, wrong, singleOrderTable);
            Next();
            return;
        }
        if (stage == 14)
        {
            if (round.FoodAt(singleOrderTable) != RestaurantFood.None)
            {
                Require(Time.time - stageStart < 3f, "wrong service is rejected promptly");
                return;
            }
            var spat = (RestaurantFood[])Field(game, "spatDish").GetValue(game);
            Require(spat[singleOrderTable] != RestaurantFood.None && round.FirstOrderAt(singleOrderTable) == expectedSingleOrder,
                "the wrong dish flies off the table while the guest keeps the same order");
            CookAndServeDish(game, round, expectedSingleOrder, singleOrderTable);
            Next();
            return;
        }
        if (stage == 15 || stage == 16)
        {
            int otherTable = 1 - singleOrderTable;
            int lastTable = stage == 15 ? singleOrderTable : otherTable;
            if (round.FoodAt(lastTable) != RestaurantFood.None)
            {
                Require(Time.time - stageStart < 8f, "the served dish is eaten");
                return;
            }
            if (stage == 15)
            {
                Require(round.ServedCount == 1, "the single-dish ticket completes");
                CookAndServeDish(game, round, round.FirstOrderAt(otherTable), otherTable);
                Next();
            }
            else
            {
                Require(round.State == RestaurantRoundState.Playing && round.ServedCount == 2, "the first two tickets leave Day 2 open for later guests");
                stage = 18;
                stageStart = Time.time;
            }
            return;
        }
        if (stage == 18)
        {
            Require(Time.time - stageStart < 90f, "two more visitors arrive and order at the cleared tables");
            if (round.State == RestaurantRoundState.Closing)
            {
                Require(round.ServedCount == 4 && round.ClearedCount >= 2,
                    "all four visits complete, including second sittings at cleared tables");
                Next();
                return;
            }
            if (round.Waste.FloorCount >= 3)
                ClearLitter(game, round);
            var occupants = (int[])Field(game, "occupants").GetValue(game);
            for (int table = 0; table < game.tables.Length; table++)
            {
                if (round.HasDirtyDish(table) && occupants[table] >= 0 &&
                    (round.NeedsCoursePlate(table) || game.guests[occupants[table]].HasLeftTable))
                {
                    ClearKitchenTable(game, round, table);
                    continue;
                }
                if (round.FirstOrderAt(table) != RestaurantFood.None && round.FoodAt(table) == RestaurantFood.None)
                    CookAndServeDish(game, round, round.FirstOrderAt(table), table);
            }
            return;
        }
        if (stage == 19)
        {
            if (Array.Exists(game.guests, guest => !guest.HasDeparted))
            {
                Require(Time.time - stageStart < 18f, "all four Day 2 visitors can reach the east exit");
                return;
            }
            for (int table = 0; table < game.tables.Length; table++)
            {
                if (round.HasDirtyDish(table))
                    ClearKitchenTable(game, round, table);
            }
            ClearLitter(game, round);
            WalkThroughDoor(game, true);
            Use(game, game.outdoorOpeningPoint.position, sign);
            WalkThroughDoor(game, false);
            Use(game, game.closePoint.position, 0);
            Require(round.State == RestaurantRoundState.Won, "stage 2 can be completed through the normal cleanup and closing actions");
            Next();
            return;
        }
        Finish("PASS first commute, Day 1 service, card reward, second-day prep and all four single-item orders.");
    }

    private static void ClearKitchenTable(HungryGuestsGame game, RestaurantRound round, int table)
    {
        CollectDish(game, round, table);
        if (game.dishwasherPoint != null)
        {
            Use(game, game.dishwasherPoint.position + Vector3.right * .67f, game.pickupPoints.Length + game.tables.Length + 2);
            Require(round.HeldDirtyTable < 0, "the plate goes into the kitchen dishwasher");
            return;
        }
        WalkThroughDoor(game, true);
        Use(game, game.trashPoint.position, 1);
        WalkThroughDoor(game, false);
    }

    private static Vector3 KitchenApproach(HungryGuestsGame game, int station)
    {
        return game.pickupPoints[station].position + Vector3.back * .92f;
    }

    private static void Cook(HungryGuestsGame game, bool pressed, bool held, float seconds)
    {
        game.GetType().GetMethod("UpdateCooking", PrivateInstance).Invoke(game, new object[] { pressed, held, seconds });
    }

    private static void PrepareRecipe(HungryGuestsGame game, int station, bool verifyChopping = false, string[] expectedSounds = null)
    {
        var kitchen = (RestaurantKitchen)Field(game, "kitchen").GetValue(game);
        if (kitchen.IsReady(station))
            return;

        for (int step = kitchen.NextStep(station); step <= kitchen.FinalStep; step++)
        {
            Transform[] points = step == 0 ? game.ingredientPoints : game.recipeFinishingPoints;
            Transform point = step < kitchen.FinalStep && points != null && station < points.Length ? points[station] : null;
            Vector3 approach = point == null ? KitchenApproach(game, station) : point.position + point.forward * .56f;
            PositionPlayer(game, approach);
            Field(game, "nearby").SetValue(game, (int)Call(game, "FindNearbyStation"));
            Cook(game, true, true, .45f);
            if (verifyChopping && step == kitchen.FinalStep - 1)
                Require(game.effects.cookingSource.isPlaying && game.effects.cookingSource.clip.name == "salad_chopping",
                    "tomato cutting plays its cutting-board sound during the hold");
            if (expectedSounds != null)
                Require(game.effects.cookingSource.isPlaying && game.effects.cookingSource.clip.name == expectedSounds[step],
                    "recipe " + station + ", step " + step + " plays " + expectedSounds[step]);
            Cook(game, false, true, 3f);
            if (step < kitchen.FinalStep)
                Require(kitchen.NextStep(station) == step + 1 && !kitchen.IsReady(station),
                    "the ingredient step advances only the selected recipe");
        }
        Require(kitchen.IsReady(station), "the staged dish completes at its final station");
    }

    private static void CheckFinalRecipes(HungryGuestsGame game)
    {
        if (game == null)
            return;
        var round = (RestaurantRound)Field(game, "round").GetValue(game);
        if (round.TimeLeft <= 0f)
            return;
        Require(game.serviceDay == 7 && game.tables.Length == 5 && game.guests.Length == 14,
            "the final shop has five tables and fourteen visitors");
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        Require(camera.storefront.transform.Find("Title Storefront Details/Swinging Shop Sign") != null &&
            System.Array.TrueForAll(camera.indoorStationLabels, label => !label.enabled),
            "the final facade shows the title sign and keeps prep labels inside");
        WalkThroughDoor(game, false);
        PositionPlayer(game, new Vector3(4.16f, 0f, 5.66f));
        game.player.Move(Vector3.right * 2.35f);
        Require(game.player.transform.position.x > 6f, "the kitchen entrance reaches the lounge");
        PositionPlayer(game, new Vector3(12.15f, 0f, 2.90f));
        game.player.Move(Vector3.forward * 1.55f);
        Require(game.player.transform.position.z > 4f, "the dining hall entrance reaches the lounge");
        var recipes = new[]
        {
            new[] { "dough_knead", "dough_shape", "kitchen_oven_recording" },
            new[] { "stock_pour", "soup_season", "kitchen_pot_recording" },
            new[] { "tomato_rinse", "salad_chopping", "salad_plate" },
            new[] { "salad_chopping", "skewer_thread", "skewer_grill" }
        };
        for (int recipe = 0; recipe < recipes.Length; recipe++)
            PrepareRecipe(game, recipe, false, recipes[recipe]);
        Require(round.State == RestaurantRoundState.Waiting && !game.effects.cookingSource.isPlaying,
            "pre-opening cooking stops the hold sound when a recipe finishes");
        Finish("PASS Day 7 storefront, both lounge entrances, four three-step recipes, and all twelve action sounds.");
    }

    private static void CookAndServeDish(HungryGuestsGame game, RestaurantRound round, RestaurantFood food, int table)
    {
        int station = (int)food - 1;
        Require(station >= 0, "a recipe exists for the requested course");
        PrepareRecipe(game, station);
        Require(round.Held == RestaurantFood.None, "cooking finishes separately from pickup");
        Use(game, KitchenApproach(game, station), station);
        Require(round.Held == food, "the finished dish can be collected with a new press");
        Use(game, game.tables[table].interactionPoint.position + Vector3.back * .74f, table + game.pickupPoints.Length);
        Require(round.FoodAt(table) == food, "the cooked dish reaches its table");
    }

    private static void CollectDish(HungryGuestsGame game, RestaurantRound round, int table)
    {
        Use(game, game.tables[table].interactionPoint.position + Vector3.back * .48f, table + game.pickupPoints.Length);
        Require(round.HeldDirtyTable == table, "the empty dish can be picked up from its assigned table");
    }

    private static bool OpenAfterRestart(HungryGuestsGame game, RestaurantRound round)
    {
        if (round.State != RestaurantRoundState.Waiting)
            return true;
        Use(game, game.outdoorOpeningPoint.position, game.pickupPoints.Length + game.tables.Length);
        WalkThroughDoor(game, false);
        return false;
    }

    private static bool CourtyardShotReady(HungryGuestsGame game)
    {
        var view = game.gameCamera;
        var camera = view.GetComponent<HungryGuestsCamera>();
        if (!camera.IsOutside || Quaternion.Angle(view.transform.rotation, camera.exitView.rotation) > 2f)
            return false;
        var bin = view.WorldToViewportPoint(game.trashPoint.position);
        Require(GameObject.Find("Storefront") != null && AllOutdoorRenderers(camera, true) && bin.z > 0f &&
            bin.x > .05f && bin.x < .95f && bin.y > .05f && bin.y < .95f,
            "the courtyard camera restores exterior scenery and frames the bin");
        return true;
    }

    private static bool InsideShotReady(HungryGuestsGame game)
    {
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        if (camera.IsOutside || Vector3.Distance(game.gameCamera.transform.position, indoorCameraPosition) > .25f ||
            Quaternion.Angle(game.gameCamera.transform.rotation, indoorCameraRotation) > 2f)
            return false;
        Require(AllOutdoorRenderers(camera, false), "returning indoors restores the interior-only view");
        return true;
    }

    private static bool AllOutdoorRenderers(HungryGuestsCamera camera, bool visible)
    {
        foreach (var renderer in camera.outdoorRenderers)
            if (renderer.enabled != visible)
                return false;
        return true;
    }

    private static void WalkThroughDoor(HungryGuestsGame game, bool outside)
    {
        Vector3 direction = outside ? Vector3.back : Vector3.forward;
        Vector3 threshold = new Vector3(0f, 0f, -3.46f);
        PositionPlayer(game, threshold - direction * .65f);
        game.player.Move(direction * 1.30f);
        Require(Vector3.Dot(game.player.transform.position - threshold, direction) > .40f,
            "the CharacterController can cross the doorway");
    }

    private static void CheckSeatedPose(HungryGuestsGame game)
    {
        var head = game.guests[0].animator.transform.Find("Armature/Root/Body/Neck/Head");
        Vector3 eyes = (head.Find("LeftEye").position + head.Find("RightEye").position) * .5f;
        Vector3 facing = eyes - head.position;
        facing.y = 0f;
        Require(Vector3.Dot(facing.normalized, game.tables[0].seatPoint.forward) > .65f, "slime's eyes face its own table");

        var hips = game.guests[1].animator.transform.Find("SkeletonArmature/Hips");
        var thigh = hips.Find("L.UpperLeg");
        var shin = thigh.GetChild(0);
        Vector3 expectedHips = game.tables[1].seatPoint.position + Vector3.up * .06f;
        Require(Vector3.Distance(hips.position, expectedHips) < .04f &&
            Vector3.Dot((shin.position - thigh.position).normalized, game.tables[1].seatPoint.forward) > .85f,
            "skeleton hips are on the seat and the knee bends toward the table");
        var skeleton = game.guests[1];
        var skull = (Transform)skeleton.GetType().GetField("skeletonHead", PrivateInstance).GetValue(skeleton);
        var faceAxis = (Vector3)skeleton.GetType().GetField("headForward", PrivateInstance).GetValue(skeleton);
        Require(skull != null, "the skeleton head joint is wired");
        Vector3 skullFacing = skull.TransformDirection(faceAxis);
        skullFacing.y = 0f;
        Require(Vector3.Dot(skullFacing.normalized, game.tables[1].seatPoint.forward) > .9f &&
            Vector3.Dot(skeleton.animator.transform.forward, game.tables[1].seatPoint.forward) > .9f,
            "both the skeleton skull and body face its table when seated");
    }

    private static bool GuestsAreAtTables(HungryGuestsGame game)
    {
        foreach (var guest in game.guests)
            if (!guest.IsSeated || !guest.IsNear(game.tables[RestaurantRound.TableFor(guest.order)].seatPoint.position))
                return false;
        return true;
    }

    private static void CheckScreen(string visible)
    {
        foreach (var name in new[] { "HUD", "Results" })
            Require(canvas.Find(name).gameObject.activeSelf == (name == visible), "only " + visible + " is visible");
    }

    private static void CheckTitleOptions(HungryGuestsOptionsMenu options)
    {
        Require(options != null, "the title has an options component");
        Click("Title/Panel/Controls Button");
        Require(options.controlsPanel.activeInHierarchy && options.controlsText.text.Contains(HungryGuestsSettings.KeyName(RestaurantAction.Interact)),
            "the controls screen displays the active bindings");
        Click("Controls Overlay/Panel/Back");
        Click("Title/Panel/Settings");
        Require(options.settingsPanel.activeInHierarchy && options.keyLabels.Length == 6 &&
            Mathf.Abs(options.volumeSlider.value - HungryGuestsSettings.EffectsVolume) < .01f &&
            Mathf.Abs(options.musicVolumeSlider.value - HungryGuestsSettings.MusicVolume) < .01f, "title settings show saved keys and both volume levels");
        float originalEffects = HungryGuestsSettings.EffectsVolume;
        SaveCampaignVolumes();
        try
        {
            float musicBefore = options.musicVolumeSlider.value;
            float changedEffects = originalEffects > .5f ? .25f : .75f;
            options.volumeSlider.value = changedEffects;
            Require(Mathf.Abs(HungryGuestsSettings.EffectsVolume - changedEffects) < .01f &&
                Mathf.Abs(HungryGuestsSettings.MusicVolume - musicBefore) < .01f, "changing effects leaves music unchanged");
        }
        finally
        {
            options.volumeSlider.value = originalEffects;
            RestoreCampaignVolumes();
        }
        Click("Settings Overlay/Panel/Key 4");
        Require(options.keyLabels[4].text == "…", "clicking a binding waits for a new key");
        hadHintPreference = PlayerPrefs.HasKey(HintPreference);
        originalHintValue = HungryGuestsSettings.ShowInteractionHints;
        restoreHintPreference = true;
        Click("Settings Overlay/Panel/Interaction Hints");
        Require(HungryGuestsSettings.ShowInteractionHints != originalHintValue &&
            PlayerPrefs.GetInt(HintPreference) == (originalHintValue ? 0 : 1) &&
            options.interactionHintsValue.text == (originalHintValue ? "꺼짐" : "켜짐"),
            "the settings control saves the hint preference and shows its state");
        HungryGuestsSettings.SetInteractionHints(true);
        Click("Settings Overlay/Panel/Back");
        Require(!options.IsOpen, "back returns to the title");
    }

    private static void CheckTutorial(HungryGuestsGame game)
    {
        var hint = game.GetType().GetMethod("TryInteractionHint", PrivateInstance);
        var parameters = new object[] { Vector3.zero, null };
        Field(game, "nearby").SetValue(game, 0);
        Require((bool)hint.Invoke(game, parameters) && (string)parameters[1] == "집기" &&
            Vector3.Distance((Vector3)parameters[0], game.pickupPoints[0].position) < .01f, "the first pickup hint is on the source object");
        Use(game, game.pickupPoints[0].position + Vector3.back * .82f, 0);
        Require((bool)hint.Invoke(game, parameters) && (string)parameters[1] == "반납", "the hint describes returning a held dish");
        Use(game, game.pickupPoints[0].position + Vector3.back * .82f, 0);
        Require((bool)hint.Invoke(game, parameters) && (string)parameters[1] == "집기", "a completed pickup can show its hint again");
        HungryGuestsSettings.SetInteractionHints(false);
        try
        {
            Require(!(bool)hint.Invoke(game, parameters), "disabling interaction hints hides an otherwise valid prompt");
        }
        finally { HungryGuestsSettings.SetInteractionHints(true); }
        var ui = canvas.GetComponent<HungryGuestsCanvas>();
        Require(ui.hintGlow.sprite != null && ui.hintGlow.transform.parent == ui.hud,
            "the authored glow is displayed directly on the HUD beside its world target");
    }

    private static void Click(string path)
    {
        var button = canvas.Find(path).GetComponent<Button>();
        Require(button.isActiveAndEnabled && button.interactable, "the button " + path + " is available");
        button.onClick.Invoke();
    }

    private static void PlaceBread(HungryGuestsGame game, int table)
    {
        Use(game, game.pickupPoints[0].position + Vector3.back * .82f, 0);
        Use(game, game.tables[table].interactionPoint.position + Vector3.back * .74f, table + game.pickupPoints.Length);
    }

    private static void Use(HungryGuestsGame game, Vector3 position, int expectedStation)
    {
        PositionPlayer(game, position);
        int nearby = (int)Call(game, "FindNearbyStation");
        Require(nearby == expectedStation, "interaction targeted station " + expectedStation);
        Field(game, "nearby").SetValue(game, nearby);
        Call(game, "UseStation");
    }

    private static void PositionPlayer(HungryGuestsGame game, Vector3 position)
    {
        position.y = 0;
        game.player.enabled = false;
        game.player.transform.position = position;
        game.player.enabled = true;
    }

    private static FieldInfo Field(HungryGuestsGame game, string name) { return game.GetType().GetField(name, PrivateInstance); }
    private static object Call(HungryGuestsGame game, string name) { return game.GetType().GetMethod(name, PrivateInstance).Invoke(game, null); }
    private static void Next() { stage++; stageStart = Time.time; }
    private static void Require(bool condition, string label) { if (!condition) throw new InvalidOperationException(label); }

    private static void Finish(string result)
    {
        RestoreCampaignVolumes();
        if (originalSeenPerks != -1)
        {
            if (originalSeenPerks == -2)
                PlayerPrefs.DeleteKey(SeenPerksPreference);
            else
                PlayerPrefs.SetInt(SeenPerksPreference, originalSeenPerks);
            PlayerPrefs.Save();
        }
        if (restoreHintPreference)
        {
            if (hadHintPreference)
                HungryGuestsSettings.SetInteractionHints(originalHintValue);
            else
            {
                PlayerPrefs.DeleteKey(HintPreference);
                PlayerPrefs.Save();
            }
        }
        File.WriteAllText(Report, result);
        File.Delete(Request);
        if (result.StartsWith("PASS", StringComparison.Ordinal))
            Debug.Log(result);
        else
            Debug.LogError(result);
        if (IsBatchRun())
        {
            EditorApplication.Exit(result.StartsWith("PASS", StringComparison.Ordinal) ? 0 : 1);
            return;
        }
        EditorApplication.isPlaying = false;
    }

    private static bool IsBatchRun()
    {
        return Array.IndexOf(Environment.GetCommandLineArgs(), "-batchmode") >= 0;
    }
}
