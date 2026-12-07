using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static partial class HungryGuestsPlayVerification
{
    [MenuItem("Tools/HungryGuests/Verify Compact Context HUD")]
    private static void StartContextHudVerification()
    {
        StartInScene(HungryGuestsBuildTools.FinalServicePath, "context-hud");
    }

    private static void CheckContextHud(HungryGuestsGame game)
    {
        if (game == null)
            return;
        var round = (RestaurantRound)Field(game, "round").GetValue(game);
        if (round.TimeLeft <= 0f)
            return;

        var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
        WalkThroughDoor(game, false);
        PositionPlayer(game, KitchenApproach(game, 0));
        Field(game, "nearby").SetValue(game, (int)Call(game, "FindNearbyStation"));
        var refresh = ui.GetType().GetMethod("RefreshContextHud", PrivateInstance);
        Require(refresh != null, "the compact context HUD replaces the old floating station panels");
        refresh.Invoke(ui, null);
        Require(ui.hintPanel.gameObject.activeSelf && IsBottomPanel(ui.hintPanel) &&
            ui.hintVerb.text.Contains("빵") && ui.hintVerb.text.Contains("반죽"),
            "the selected oven gives a single readable bottom prompt for its next step");
        Require(ui.hintGlow.rectTransform.rect.width <= 24.1f &&
            !ui.hintGlow.transform.IsChildOf(ui.hintPanel), "a small map cue separates from the bottom text");
        foreach (var label in ui.kitchenLabels)
            Require(!label.transform.parent.gameObject.activeSelf, "inactive recipe signs stay hidden");
        Require(!ui.shelfLabel.transform.parent.gameObject.activeSelf, "an idle empty shelf has no floating UI");
        foreach (var label in ui.extraShelfLabels)
            Require(!label.transform.parent.gameObject.activeSelf, "extra shelves have no floating UI");

        game.tutorialDialogue = true;
        game.GetType().GetMethod("Think", PrivateInstance).Invoke(game, new object[] { "다른 조리대부터 쓰자.", 4f });
        refresh.Invoke(ui, null);
        Require(ui.thoughtPanel.gameObject.activeSelf && IsBottomPanel(ui.thoughtPanel) &&
            ui.thoughtPanel.anchoredPosition.y > ui.hintPanel.anchoredPosition.y,
            "player dialogue stays at the bottom and clears the action row");

        Field(game, "furniturePreview").SetValue(game, game.movableFurniture[0]);
        game.GetType().GetMethod("ShowFurnitureMessage", PrivateInstance)
            .Invoke(game, new object[] { "이동 · F2 회전", 4f });
        refresh.Invoke(ui, null);
        Require(!ui.hintPanel.gameObject.activeSelf && !ui.hintGlow.gameObject.activeSelf &&
            ui.thoughtPanel.gameObject.activeSelf && IsBottomPanel(ui.thoughtPanel) &&
            ui.thoughtLabel.text.Contains("F2"), "furniture mode shows one bottom control line");
        game.GetType().GetMethod("CancelFurniturePreview", PrivateInstance).Invoke(game, null);
        Require(round.TryOpen(), "the initial service hint window starts when the sign opens");
        round.Advance(19.9f);
        refresh.Invoke(ui, null);
        Require(ui.hintPanel.gameObject.activeSelf, "the nearby hint remains visible during the first twenty seconds");
        round.Advance(.2f);
        refresh.Invoke(ui, null);
        Require(!ui.hintPanel.gameObject.activeSelf && !ui.hintGlow.gameObject.activeSelf,
            "after twenty seconds, idle service hides both the hint and glow");
        HungryGuestsJourney.StartJourney();
        float speed = (float)Call(game, "PlayerMovementSpeed");
        HungryGuestsJourney.Complete(1, 0, 1);
        Require(HungryGuestsJourney.Offer(0) == RestaurantPerk.QuickStep && HungryGuestsJourney.Select(0) &&
            Mathf.Approximately((float)Call(game, "PlayerMovementSpeed"), speed * 1.15f),
            "the drawn Quick Step card raises the speed used by the CharacterController by 15 percent");
        HungryGuestsJourney.Complete(3, 0, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(4, 0, 1);
        HungryGuestsJourney.SelectPair(1, 2);
        HungryGuestsJourney.Complete(5, 0, 1);
        HungryGuestsJourney.Select(1);
        HungryGuestsJourney.Complete(6, 0, 1);
        HungryGuestsJourney.SelectPair(1, 2);
        ui.OpenAlbum();
        var panel = ui.albumOverlay.transform.Find("Panel");
        var first = (RectTransform)panel.Find("Ability Playing Card");
        var seventh = (RectTransform)panel.Find("Seventh Ability Playing Card");
        Require(ui.albumOverlay.activeSelf && seventh.gameObject.activeInHierarchy &&
            seventh.anchoredPosition.y < first.anchoredPosition.y - 100f,
            "seven different abilities fit into two rows of the album");
        ui.CloseOverlay();
        CheckDayMarkerLabels(ui);
        CheckPlayerStatCards(game, ui);
        Finish("PASS compact prompts, seven day labels, seven-card album, and equipped speed, reach, and life stats.");
    }

    private static void CheckDayMarkerLabels(HungryGuestsCanvas ui)
    {
        for (int index = 0; index < ui.dayMarkers.Length; index++)
        {
            var text = ui.dayMarkers[index].GetComponentInChildren<Text>(true);
            Require(text != null && text.text == (index + 1) + "일" && text.preferredWidth <= text.rectTransform.rect.width,
                "the route badge shows the day suffix and fits in its panel");
        }
    }

    private static void CheckPlayerStatCards(HungryGuestsGame game, HungryGuestsCanvas ui)
    {
        HungryGuestsJourney.StartJourney();
        float basicSpeed = (float)Call(game, "PlayerMovementSpeed");
        HungryGuestsJourney.Complete(1, 1, 1);
        HungryGuestsJourney.Select(0);
        HungryGuestsJourney.Complete(3, 2, 1);
        HungryGuestsJourney.Select(0);
        Vector3 original = game.player.transform.position;
        var point = game.pickupPoints[0];
        Vector3 originalStation = point.position;
        PositionPlayer(game, new Vector3(80f, 0f, 80f));
        point.position = game.player.transform.position + Vector3.right * 1.47f;
        Require((int)Call(game, "FindNearbyStation") == -1, "a station 1.47m away is beyond the base reach");

        HungryGuestsJourney.Complete(4, 6, 1, 100, 100);
        Require(HungryGuestsJourney.Offer(1) == RestaurantPerk.LongReach &&
            HungryGuestsJourney.Offer(2) == RestaurantPerk.SpareApron && HungryGuestsJourney.SelectPair(1, 2),
            "both stat cards are obtained through a two-card reward");
        Require((int)Call(game, "FindNearbyStation") == 0, "the equipped Long Reach card extends actual station selection");
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = game.player.transform.position + new Vector3(.65f, .5f, 0f);
        wall.transform.localScale = new Vector3(.18f, 1.2f, 1f);
        Require((int)Call(game, "FindNearbyStation") == -1, "the additional reach cannot interact through a wall");
        wall.SetActive(false);
        Object.Destroy(wall);
        point.position = originalStation;
        PositionPlayer(game, original);
        var refresh = ui.GetType().GetMethod("Refresh", PrivateInstance);
        refresh.Invoke(ui, null);
        var lives = (Text)ui.GetType().GetField("livesLabel", PrivateInstance).GetValue(ui);
        Require(lives.text.Contains("♥♥♥"), "the equipped apron shows a filled extra heart");
        HungryGuestsJourney.LoseLife();
        refresh.Invoke(ui, null);
        Require(lives.text.Contains("♥♥♡"), "losing the extra life leaves an empty heart without losing its slot");

        HungryGuestsJourney.Complete(5, 0, 1, 100, 0);
        Require(HungryGuestsJourney.Offer(1) == RestaurantPerk.QuickStep && HungryGuestsJourney.Select(1) &&
            Mathf.Approximately((float)Call(game, "PlayerMovementSpeed"), basicSpeed * 1.15f),
            "a first Quick Step picked during the Day 5 reward changes the actual movement stat");
    }

    private static bool IsBottomPanel(RectTransform rect)
    {
        return Mathf.Approximately(rect.anchorMin.y, 0f) && Mathf.Approximately(rect.anchorMax.y, 0f) &&
            rect.anchoredPosition.y < 76f;
    }
}
