using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static partial class HungryGuestsPlayVerification
{
    private const string MusicPreference = "HungryGuests.MusicVolume";
    private const string EffectsPreference = "HungryGuests.EffectsVolume";
    private static bool savedCampaignVolumes;
    private static float originalMusic;
    private static float originalEffects;
    private static int expectedDay;
    private static bool[] observedMenus;
    private static int doubleOrders;
    private static bool usedThirdTable;
    private static bool servedSalad;
    private static bool sawOrderChange;
    private static bool sawCoursePlate;
    private static bool servedSkewer;
    private static bool usedLastTable;
    private static RestaurantPerk promotedPerk;
    private static int promotedLevel;

    [MenuItem("Tools/HungryGuests/Verify Seven-Day Campaign and Settings")]
    private static void StartCampaignVerification()
    {
        StartInScene(HungryGuestsBuildTools.TitlePath, "campaign");
    }

    private static void CheckCampaign(HungryGuestsGame game)
    {
        if (stage == -1)
        {
            var menu = GameObject.Find("Title UI");
            if (menu == null)
                return;
            canvas = menu.transform;
            CheckTitleOptions(menu.GetComponent<HungryGuestsTitle>().options);
            if (IsBatchRun())
                Time.timeScale = 3f;
            HungryGuestsJourney.StartJourney();
            HungryGuestsJourney.Complete(1, 0, 1);
            HungryGuestsJourney.Select(0);
            SceneManager.LoadScene(HungryGuestsJourney.SceneForDay(2));
            stage = 40;
            stageStart = Time.time;
            return;
        }
        if (game == null)
        {
            Require(Time.time - stageStart < 20f, "the next day scene opens");
            return;
        }
        var round = (RestaurantRound)Field(game, "round").GetValue(game);
        var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
        int sign = game.pickupPoints.Length + game.tables.Length;
        if (stage == 40)
        {
            if (round.TimeLeft == 0f)
                return;
            ui.OpenAlbum();
            var card = ui.albumOverlay.transform.Find("Panel/Ability Playing Card");
            Require(ui.albumOverlay.activeInHierarchy && card.Find("Card Face") != null && card.Find("Top Ornament") != null &&
                ui.albumName.text == "빠른 걸음", "the collected ability keeps the playing card frame and face");
            ui.CloseOverlay();
            ui.OpenGameSettings();
            SaveCampaignVolumes();
            ui.musicVolume.value = 0f;
            ui.settingsVolume.value = .5f;
            ui.CloseOverlay();
            Next();
            return;
        }
        if (stage == 41)
        {
            var music = Object.FindObjectOfType<HungryGuestsSoundscape>();
            var street = (AudioSource)typeof(HungryGuestsSoundscape).GetField("street", PrivateInstance).GetValue(music);
            var click = (AudioSource)typeof(HungryGuestsSoundscape).GetField("interfaceSound", PrivateInstance).GetValue(music);
            bool separated = street != null && click != null && street.volume < .001f && Mathf.Abs(click.volume - .5f) < .01f &&
                Mathf.Abs(game.gameCamera.GetComponent<HungryGuestsCamera>().doorSound.volume - .24f) < .01f;
            if (!separated)
            {
                Require(Time.time - stageStart < 1f, "music can be muted while clicks and in-game effects remain audible");
                return;
            }
            Require(street.clip.name == "street_evening_bossa" &&
                game.gameCamera.GetComponent<HungryGuestsCamera>().doorSound.clip.name == "door_bell",
                "the new street loop and door bell are wired");
            RestoreCampaignVolumes();
            Require(round.TryOpen() && round.TryDamageFromVisitor(0, true) && round.TryDamageFromVisitor(1, true),
                "destroying both tables shows the defeat screen");
            Next();
            return;
        }
        if (stage == 42)
        {
            if (!ui.results.gameObject.activeSelf)
                return;
            Require(HungryGuestsJourney.Lives == 1 && ui.defeatAction.gameObject.activeInHierarchy &&
                ui.defeatActionLabel.text.Contains("Enter"), "one remaining life exposes the retry button and Enter hint");
            ui.defeatAction.onClick.Invoke();
            Require(round.State == RestaurantRoundState.Waiting && HungryGuestsJourney.Lives == 1 &&
                !round.IsTableBitten(0) && !round.IsTableBitten(1), "the visible retry resets both tables without spending another life");
            expectedDay = 2;
            Require(game.guests.Length == 4 && ui.guideOverlay != null, "the first kitchen shift has four guests and photo instructions");
            ui.OpenDayGuide();
            Require(ui.guideOverlay.activeInHierarchy && ui.guideOverlay.GetComponentsInChildren<RawImage>(true).Length == 2,
                "Day 2 explains both cooking and cleanup with pictures");
            ui.CloseOverlay();
            observedMenus = new bool[game.guests.Length];
            doubleOrders = 0;
            sawCoursePlate = false;
            Use(game, game.outdoorOpeningPoint.position, sign);
            WalkThroughDoor(game, false);
            stage = 50;
            stageStart = Time.time;
            return;
        }
        if (stage == 50)
        {
            Require(round.State != RestaurantRoundState.Lost && Time.time - stageStart < 95f,
                "the first cooking shift can be completed with four single orders");
            if (round.State != RestaurantRoundState.Closing)
            {
                ServeCampaignGuests(game, round);
                return;
            }
            if (System.Array.Exists(game.guests, guest => !guest.HasDeparted))
                return;
            for (int table = 0; table < game.tables.Length; table++)
                if (round.HasDirtyDish(table))
                    ClearKitchenTable(game, round, table);
            ClearLitter(game, round);
            WalkThroughDoor(game, true);
            Use(game, game.outdoorOpeningPoint.position, sign);
            WalkThroughDoor(game, false);
            Use(game, game.closePoint.position, 0);
            Require(round.State == RestaurantRoundState.Won && round.ServedCount == 4 &&
                doubleOrders == 0 && !sawCoursePlate, "all four guests order one dish and the shift closes");
            expectedDay = 3;
            stage = 43;
            stageStart = Time.time;
            return;
        }
        if (stage == 43)
        {
            if (SceneManager.GetActiveScene().name != HungryGuestsJourney.SceneForDay(expectedDay) || round.TimeLeft <= 0f)
            {
                Require(Time.time - stageStart < 20f, "the cleared shift opens Day " + expectedDay + " automatically");
                return;
            }
            Require(round.State == RestaurantRoundState.Waiting && game.guests.Length == RestaurantShiftRules.GuestCount(expectedDay) &&
                ui.dayMarkers.Length == 7 && ui.guestLabels.Length == game.guests.Length &&
                HungryGuestsJourney.CompletedDays == expectedDay - 1, "the late shift starts with its full guest list and a seven-day track");
            CheckDayMarkerLabels(ui);
            Require(game.foodShelf != null && ui.shelfLabel != null, "the storage shelf stays available on later days");
            Require(Vector3.Distance(game.player.transform.position, game.workStart.position) < .2f,
                "the new shift starts on the commute");
            observedMenus = new bool[game.guests.Length];
            doubleOrders = 0;
            usedThirdTable = servedSalad = false;
            sawOrderChange = sawCoursePlate = false;
            servedSkewer = usedLastTable = false;
            if (expectedDay == 3)
                game.litterChance = 0f;
            WalkThroughDoor(game, false);
            PositionPlayer(game, new Vector3(-3.9f, 0f, 4.84f));
            game.player.Move(Vector3.left * 2.26f);
            Require(game.player.transform.position.x < -6f, "the expanded scullery is connected to the kitchen on foot");
            VerifyShelves(game, round);
            VerifyPrepDisposal(game, round, expectedDay >= 5 ? 3 : expectedDay == 4 ? 2 : 1);
            WalkThroughDoor(game, true);
            Use(game, game.outdoorOpeningPoint.position, sign);
            WalkThroughDoor(game, false);
            if (expectedDay == 4)
            {
                var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
                Require(game.tables.Length == 3 && game.pickupPoints.Length == 3 && camera.outdoorLighting != null &&
                    camera.outdoorLighting.GetComponentsInChildren<Light>(true).Length == 5 &&
                    camera.storefront.transform.Find("Dinner Renovation") != null &&
                    camera.storefront.transform.Find("Dinner Wing Exterior/Lit Window").GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_EMISSION"),
                    "the dinner layout has a third table, salad station, glowing windows and street lights");
                ui.OpenAlbum();
                Require(ui.albumSecondCard.gameObject.activeInHierarchy && ui.albumSecondName.text != ui.albumName.text,
                    "the album presents both collected cards separately");
                ui.CloseOverlay();
            }
            if (expectedDay >= 5)
            {
                Require(GameObject.Find("Expanded Kitchen") != null && game.pickupPoints.Length == 4 &&
                    game.ingredientPoints.Length == 4 && game.guests[8].GuestName == "잿불 도깨비",
                    "the kitchen wing has four recipes and the new guest roster");
                Require(game.tables.Length == expectedDay - 2 &&
                    game.recipeFinishingPoints.Length == (expectedDay == 5 ? 0 : 4),
                    "the larger dining rooms add a table and a third step to every recipe");
                if (expectedDay >= 5)
                {
                    ui.OpenAlbum();
                    Require(HungryGuestsJourney.PerkLevel(promotedPerk) == promotedLevel &&
                        System.Array.Exists(ui.albumOverlay.GetComponentsInChildren<Text>(false),
                            label => label.text == "Lv. " + promotedLevel),
                        "the collected repeat upgrades the real perk and shows its level in the album");
                    ui.CloseOverlay();
                }
                if (expectedDay == 7)
                {
                    var storefront = game.gameCamera.GetComponent<HungryGuestsCamera>().storefront.transform;
                    Require(GameObject.Find("Final Service Lounge") != null &&
                        storefront.Find("Title Storefront Details/Title Striped Awning") != null &&
                        storefront.Find("Title Storefront Details/Swinging Shop Sign") != null,
                        "the finale combines a new lounge with the title facade");
                    PositionPlayer(game, new Vector3(4.16f, 0f, 5.66f));
                    game.player.Move(Vector3.right * 2.35f);
                    Require(game.player.transform.position.x > 6f, "the player walks through the kitchen entrance to the lounge");
                    PositionPlayer(game, new Vector3(12.15f, 0f, 2.90f));
                    game.player.Move(Vector3.forward * 1.55f);
                    Require(game.player.transform.position.z > 4f, "the guest hall has its own open route to the lounge");
                }
            }
            Next();
            return;
        }
        if (stage == 44)
        {
            Require(round.State != RestaurantRoundState.Lost && Time.time - stageStart < (expectedDay < 5 ? 145f : 245f),
                "all guests can be seated, served, and sent out before the shift ends");
            if (round.State == RestaurantRoundState.Closing)
            {
                if (System.Array.Exists(game.guests, guest => !guest.HasDeparted))
                    return;
                for (int table = 0; table < game.tables.Length; table++)
                    if (round.HasDirtyDish(table))
                        ClearKitchenTable(game, round, table);
                Require(round.LitterAppeared, "at least one guest leaves litter even when the random chance is zero");
                WalkThroughDoor(game, true);
                Use(game, game.outdoorOpeningPoint.position, sign);
                WalkThroughDoor(game, false);
                if (expectedDay == 3)
                {
                    Use(game, game.closePoint.position, 0);
                    Require(round.State == RestaurantRoundState.Closing, "uncollected litter keeps the shift open for cleaning");
                }
                ClearLitter(game, round);
                Use(game, game.closePoint.position, 0);
                Require(round.State == RestaurantRoundState.Won && round.ServedCount == game.guests.Length &&
                    round.ClearedCount == game.guests.Length && doubleOrders == (expectedDay == 3 ? 2 : expectedDay) && sawCoursePlate,
                    "every scheduled guest gets every course and the shift closes normally");
                if (expectedDay == 4)
                    Require(usedThirdTable && servedSalad && sawOrderChange,
                        "guests use the third table, change their order, and finish the salad");
                if (expectedDay >= 5)
                    Require(servedSkewer && (expectedDay == 5 || usedLastTable),
                        "the skewer was served and the new dining wing is used");
                if (HungryGuestsJourney.HasReward(expectedDay))
                {
                    stage = 46;
                    stageStart = Time.time;
                }
                else if (expectedDay < HungryGuestsJourney.PlayableDays)
                {
                    expectedDay++;
                    stage = 43;
                    stageStart = Time.time;
                }
                else
                    Next();
                return;
            }
            ServeCampaignGuests(game, round);
            return;
        }
        if (stage == 46 || stage == 47)
        {
            Require(Time.time - stageStart < 16f, "the closing cards can be revealed and collected");
            if (!ui.rewardPanel.activeInHierarchy || !System.Array.TrueForAll(ui.rewardButtons, button => button.interactable))
                return;
            if (stage == 46)
            {
                Require(ui.rewardPanel.transform.Find("Closing Title").GetComponent<Text>().text == expectedDay + "일차 마감 완료",
                    "the closing reward has the matching day heading");
                for (int option = 0; option < HungryGuestsJourney.OfferCount; option++)
                    ui.rewardButtons[option].onClick.Invoke();
                Next();
                return;
            }
            if (expectedDay == 3)
            {
                ui.rewardButtons[1].onClick.Invoke();
                Require(HungryGuestsJourney.SelectionCount == 2 &&
                    HungryGuestsJourney.CardAt(0) != HungryGuestsJourney.CardAt(1), "a second ability is committed to the album");
            }
            else
            {
                promotedPerk = HungryGuestsJourney.Offer(0);
                promotedLevel = HungryGuestsJourney.PerkLevel(promotedPerk) + 1;
                Require(promotedLevel > 1, "the later reward offers an upgrade for an owned perk");
                int selectedBefore = HungryGuestsJourney.SelectionCount;
                ui.rewardButtons[0].onClick.Invoke();
                if (expectedDay == 4 || expectedDay == 6)
                {
                    Require(HungryGuestsJourney.AwaitingReward && HungryGuestsJourney.SelectionCount == selectedBefore,
                        "clicking the first card only marks it for selection");
                    ui.rewardButtons[1].onClick.Invoke();
                    ui.rewardButtons[1].onClick.Invoke();
                    ui.rewardButtons[2].onClick.Invoke();
                    ui.rewardContinue.onClick.Invoke();
                    Require(HungryGuestsJourney.SelectionCount == selectedBefore + 2 && !HungryGuestsJourney.AwaitingReward &&
                        HungryGuestsJourney.CardAt(selectedBefore + 1) == HungryGuestsJourney.Offer(2),
                        "confirming commits exactly two cards and respects a changed selection");
                }
                Require(HungryGuestsJourney.PerkLevel(promotedPerk) == promotedLevel, "taking the duplicate increases its level");
            }
            expectedDay++;
            stage = 43;
            stageStart = Time.time;
            return;
        }
        if (stage == 45)
        {
            Require(HungryGuestsJourney.CompletedDays == 7 && ui.resultTitle.text == "7일 영업 완료" &&
                !ui.defeatAction.gameObject.activeSelf && ui.nextStage.gameObject.activeInHierarchy,
                "the seventh day completes the game and offers final progress");
            ui.OpenNextScreen();
            Require(ui.dayProgressSummary.transform.parent.Find("Days Remaining").GetComponent<Text>().text == "남은 영업 0일",
                "the final progress screen records all seven days");
            HungryGuestsJourney.StartJourney();
            ui.StartService();
            Require(Mathf.Approximately(game.chairBiteChance, .08f), "the chair gag is rare during normal play");
            Use(game, game.outdoorOpeningPoint.position, sign);
            WalkThroughDoor(game, false);
            stage = 48;
            stageStart = Time.time;
            return;
        }
        if (stage == 48)
        {
            Require(Time.time - stageStart < 20f, "a seated guest can trigger the final bite");
            if (!game.guests[0].IsSeated)
                return;
            game.chairBiteChance = 1f;
            for (int table = 1; table < game.tables.Length; table++)
                Require(round.TryDamageFromVisitor(table, true) && !round.TablesDestroyed &&
                    (int)Field(game, "chairBiteGuest").GetValue(game) < 0,
                    "losing any table before the last one does not trigger the gag");
            Require((bool)game.GetType().GetMethod("BiteTable", PrivateInstance).Invoke(game, new object[] { 0, 0, false, true }) &&
                round.TablesDestroyed && (int)Field(game, "chairBiteGuest").GetValue(game) == 0 && game.tables[0].chair.gameObject.activeSelf,
                "the final attack schedules the optional chair bite and initially keeps the chair visible");
            Next();
            return;
        }
        Require(Time.time - stageStart < 4f, "the chair sequence ends and exposes retry");
        if (!ui.results.gameObject.activeSelf)
            return;
        Require(!game.tables[0].chair.gameObject.activeSelf && (int)Field(game, "chairBiteGuest").GetValue(game) < 0 && HungryGuestsJourney.Lives == 1,
            "the chair disappears and the defeat only spends one life");
        ui.defeatAction.onClick.Invoke();
        Require(game.tables[0].chair.gameObject.activeSelf && round.State == RestaurantRoundState.Waiting,
            "the chair and service are restored on retry");
        Finish("PASS Days 2–7 service, staged cooking, skewer, added tables, stacked rewards, final storefront, closing and retry.");
    }

    private static void VerifyShelves(HungryGuestsGame game, RestaurantRound round)
    {
        int count = game.serviceDay >= 7 ? 3 : game.serviceDay >= 5 ? 2 : 1;
        int primary = game.pickupPoints.Length + game.tables.Length + 1;
        Require((game.extraFoodShelves == null ? 0 : game.extraFoodShelves.Length) == count - 1,
            "the day has the expected number of extra shelves");
        for (int shelf = 0; shelf < count; shelf++)
        {
            PrepareRecipe(game, shelf);
            Use(game, KitchenApproach(game, shelf), shelf);
            var point = shelf == 0 ? game.foodShelf : game.extraFoodShelves[shelf - 1];
            int station = shelf == 0 ? primary : (1 << 15) + shelf - 1;
            Use(game, point.position + (shelf == 0 ? Vector3.back : point.forward) * .74f, station);
            Require(round.StoredAt(shelf) == (RestaurantFood)(shelf + 1) && round.Held == RestaurantFood.None,
                "each shelf stores a different finished dish");
        }
        for (int shelf = count - 1; shelf >= 0; shelf--)
        {
            var point = shelf == 0 ? game.foodShelf : game.extraFoodShelves[shelf - 1];
            int station = shelf == 0 ? primary : (1 << 15) + shelf - 1;
            Use(game, point.position + (shelf == 0 ? Vector3.back : point.forward) * .74f, station);
            Require(round.StoredAt(shelf) == RestaurantFood.None && round.Held == (RestaurantFood)(shelf + 1),
                "only the selected shelf is emptied");
            Use(game, KitchenApproach(game, shelf), shelf);
            Require(round.Held == RestaurantFood.None, "the retrieved dish can be set down for service");
        }
    }

    private static void VerifyPrepDisposal(HungryGuestsGame game, RestaurantRound round, int station)
    {
        float time = round.TimeLeft;
        var kitchen = (RestaurantKitchen)Field(game, "kitchen").GetValue(game);
        Require(game.ingredientPoints != null && game.ingredientPoints[station] != null,
            "the new ingredient step has its own kitchen station");
        PositionPlayer(game, KitchenApproach(game, station));
        Field(game, "nearby").SetValue(game, (int)Call(game, "FindNearbyStation"));
        Cook(game, true, true, 3f);
        Require(!kitchen.IsReady(station) && kitchen.NextStep(station) == 0,
            "the final station cannot bypass ingredient preparation");
        PrepareRecipe(game, station, station == 2);
        Use(game, KitchenApproach(game, station), station);
        Require(round.State == RestaurantRoundState.Waiting && round.Held == (RestaurantFood)(station + 1) && round.TimeLeft == time,
            "a meal can be prepared before opening without spending service time");
        Use(game, game.kitchenBinPoint.position + Vector3.right * .69f, game.pickupPoints.Length + game.tables.Length + 3);
        Require(round.Held == RestaurantFood.None, "a prepared dish disappears in the kitchen bin");
    }


    private static void ServeCampaignGuests(HungryGuestsGame game, RestaurantRound round)
    {
        if (expectedDay >= 6 && round.ServedCount == 0 && !game.guests[game.tables.Length - 1].IsSeated)
            return;
        if (round.Waste.FloorCount >= 3)
            ClearLitter(game, round);
        var occupants = (int[])Field(game, "occupants").GetValue(game);
        for (int table = 0; table < game.tables.Length; table++)
        {
            int guest = occupants[table];
            if (guest < 0)
                continue;
            if (round.HasDirtyDish(table) && (round.NeedsCoursePlate(table) || game.guests[guest].HasLeftTable))
            {
                sawCoursePlate |= round.NeedsCoursePlate(table);
                ClearKitchenTable(game, round, table);
                continue;
            }
            var order = round.FirstOrderAt(table);
            if (order == RestaurantFood.None || round.FoodAt(table) != RestaurantFood.None || !game.guests[guest].IsSeated)
                continue;
            if (!observedMenus[guest])
            {
                observedMenus[guest] = true;
                if (round.SecondOrderAt(table) != RestaurantFood.None)
                    doubleOrders++;
            }
            if (expectedDay == 4 && guest == 1 && !sawOrderChange)
            {
                var changed = (float[])Field(game, "changedOrderUntil").GetValue(game);
                if (changed[guest] <= 0f)
                    continue;
                sawOrderChange = true;
            }
            CookAndServeDish(game, round, order, table);
            usedThirdTable |= table == 2;
            servedSalad |= order == RestaurantFood.Salad;
            servedSkewer |= order == RestaurantFood.MushroomSkewer;
            usedLastTable |= table == game.tables.Length - 1;
        }
    }

    private static void ClearLitter(HungryGuestsGame game, RestaurantRound round)
    {
        int sign = game.pickupPoints.Length + game.tables.Length;
        var pieces = (System.Collections.Generic.List<GameObject>)Field(game, "floorWaste").GetValue(game);
        for (int slot = 0; slot < pieces.Count; slot++)
        {
            if (!round.Waste.OnFloor(slot))
                continue;
            Use(game, pieces[slot].transform.position, sign + 5 + slot);
            Require(round.HoldingLitter, "the player picks up the departed guest's litter");
            Use(game, game.kitchenBinPoint.position + Vector3.right * .69f, sign + 3);
            Require(!round.HoldingLitter, "litter is discarded in the bin");
        }
        while (round.Waste.BagsReady > 0 || round.Waste.HoldingBag)
        {
            if (!round.Waste.HoldingBag)
                Use(game, game.kitchenBinPoint.position + Vector3.right * .69f, sign + 3);
            Require(round.Waste.HoldingBag, "a ready bag can be collected in the kitchen");
            WalkThroughDoor(game, true);
            Use(game, game.trashPoint.position, sign + 4);
            Require(!round.Waste.HoldingBag, "the outside bin takes the tied bag");
            WalkThroughDoor(game, false);
        }
    }

    private static void SaveCampaignVolumes()
    {
        originalMusic = PlayerPrefs.GetFloat(MusicPreference, -1f);
        originalEffects = PlayerPrefs.GetFloat(EffectsPreference, -1f);
        savedCampaignVolumes = true;
    }

    private static void RestoreCampaignVolumes()
    {
        if (!savedCampaignVolumes)
            return;
        if (originalMusic < 0)
            PlayerPrefs.DeleteKey(MusicPreference);
        else
            PlayerPrefs.SetFloat(MusicPreference, originalMusic);
        if (originalEffects < 0)
            PlayerPrefs.DeleteKey(EffectsPreference);
        else
            PlayerPrefs.SetFloat(EffectsPreference, originalEffects);
        PlayerPrefs.Save();
        savedCampaignVolumes = false;
    }
}
