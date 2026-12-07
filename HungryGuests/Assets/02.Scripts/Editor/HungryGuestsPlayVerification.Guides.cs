using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static partial class HungryGuestsPlayVerification
{
    [MenuItem("Tools/HungryGuests/Verify Pre-opening Guides")]
    private static void StartGuideVerification()
    {
        StartInScene(HungryGuestsBuildTools.RestaurantPath, "guides");
    }

    private static void CheckPreOpeningGuides(HungryGuestsGame game)
    {
        if (stage == -1)
            Next();
        Require(Time.time - stageStart < 10f, "the next guide test scene loads");
        if (game == null || game.serviceDay != stage + 1)
            return;
        var round = (RestaurantRound)Field(game, "round").GetValue(game);
        if (round.TimeLeft <= 0f)
            return;
        var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
        float remaining = round.TimeLeft;
        var offer = ui.GetType().GetMethod("OfferEntranceGuide", PrivateInstance);
        offer.Invoke(ui, null);
        Require(ui.guideOverlay.activeInHierarchy && ui.guidePreparationPage.activeInHierarchy &&
            !ui.guideServicePage.activeInHierarchy && Time.timeScale == 0f &&
            round.State == RestaurantRoundState.Waiting, "the first approach shows preparing while the shop stays closed");
        CheckGuidePage(ui.guidePreparationPage);
        ui.guideServiceTab.onClick.Invoke();
        Require(ui.guideServicePage.activeInHierarchy && !ui.guidePreparationPage.activeInHierarchy,
            "the second tab shows service and closing");
        CheckGuidePage(ui.guideServicePage);
        ui.guidePreparationTab.onClick.Invoke();
        Require(ui.guidePreparationPage.activeInHierarchy, "the preparation tab remains accessible");
        ui.CloseOverlay();
        Require(Time.timeScale > 0f && Mathf.Approximately(remaining, round.TimeLeft), "the guide leaves service time untouched");
        offer.Invoke(ui, null);
        Require(!ui.guideOverlay.activeSelf, "approaching the same door twice does not reopen the guide");
        Require(round.TryOpen(), "the shop can open after closing the guide");
        ui.OpenDayGuide();
        Require(ui.guideServicePage.activeInHierarchy, "the manual guide opens to service during a shift");
        ui.CloseOverlay();
        Debug.Log("Guide check passed for Day " + game.serviceDay + ".");

        if (game.serviceDay == HungryGuestsJourney.PlayableDays)
            Finish("PASS seven pre-opening guides, both tabs, bound-key labels, one-time door prompts, and in-shift reopening.");
        else
        {
            Next();
            SceneManager.LoadScene(HungryGuestsJourney.SceneForDay(stage + 1));
        }
    }

    private static void CheckGuidePage(GameObject page)
    {
        Canvas.ForceUpdateCanvases();
        var photos = page.GetComponentsInChildren<RawImage>();
        Require(photos.Length == 1 && photos[0].texture != null, "each page has a photo of the relevant map");
        for (int step = 1; step <= 4; step++)
        {
            var row = page.transform.Find("Step " + step);
            var detail = row.Find("Detail").GetComponent<Text>();
            Require(!string.IsNullOrEmpty(row.Find("Heading").GetComponent<Text>().text) &&
                !string.IsNullOrEmpty(detail.text) && !detail.text.Contains("{키}") &&
                detail.preferredHeight <= detail.rectTransform.rect.height + 1f,
                "the guide step fits its row: " + detail.text);
        }
        var note = page.transform.Find("Quick Reference/Detail").GetComponent<Text>();
        Require(!note.text.Contains("{키}") && note.preferredHeight <= note.rectTransform.rect.height + 1f,
            "the quick reference fits and shows the player's key");
    }
}
