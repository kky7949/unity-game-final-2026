using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static partial class HungryGuestsPlayVerification
{
    private static Vector3 firstOpeningView;

    [MenuItem("Tools/HungryGuests/Verify Twilight Title and Opening")]
    private static void StartArtVerification()
    {
        StartInScene(HungryGuestsBuildTools.TitlePath, "art");
    }

    private static void CheckTitleAndOpening(HungryGuestsGame game)
    {
        if (stage == -1 || stage == 63)
        {
            var title = Object.FindObjectOfType<HungryGuestsTitle>();
            if (title == null)
                return;
            canvas = title.transform;
            Require(GameObject.Find("Twilight Restaurant") != null && GameObject.Find("Twilight Scrim") != null,
                "the title displays its 3D set and contrast scrim");
            var display = canvas.Find("Title/Panel/Sign Lines/First Line").GetComponent<Text>();
            Require(display.font != null && display.font.name.Contains("Jua"), "the bundled rounded Korean title font is wired");
            Canvas.ForceUpdateCanvases();
            Require(display.cachedTextGenerator.vertexCount > 4 &&
                canvas.Find("Title/Panel/Sign Lines/Second Line").GetComponent<Text>().cachedTextGenerator.vertexCount > 4,
                "both Korean title lines generate visible text geometry");
            if (stage == -1)
                CheckTitleOptions(title.options);
            Click("Title/Panel/Start Service");
            title.StartService();
            stage = stage == -1 ? 60 : 64;
            stageStart = Time.time;
            return;
        }
        Require(Time.time - stageStart < 8f, "the opening enters and hands control back on time");
        if (game == null)
            return;
        var opening = game.GetComponent<HungryGuestsOpeningIntro>();
        Require(opening != null, "Day 1 owns the opening film");
        bool playing = (bool)typeof(HungryGuestsOpeningIntro).GetProperty("IsPlaying", PrivateInstance).GetValue(opening, null);
        var round = (RestaurantRound)Field(game, "round").GetValue(game);
        var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
        if (stage == 60 || stage == 64)
        {
            if (!playing || !ui.transform.Find("Opening Film").gameObject.activeInHierarchy || ui.hud.gameObject.activeSelf)
                return;
            Require(round.State == RestaurantRoundState.Waiting && round.TimeLeft == 60f,
                "the cutscene leaves the shop closed, hides the HUD and preserves service time");
            firstOpeningView = game.gameCamera.transform.position;
            if (stage == 64)
                typeof(HungryGuestsOpeningIntro).GetMethod("Finish", PrivateInstance).Invoke(opening, null);
            Next();
            return;
        }
        if (stage == 61)
        {
            if (!playing || Vector3.Distance(firstOpeningView, game.gameCamera.transform.position) < 4f)
                return;
            Next();
            return;
        }
        if (playing || ui.transform.Find("Opening Film").gameObject.activeSelf)
            return;
        Require(ui.hud.gameObject.activeSelf && round.State == RestaurantRoundState.Waiting && round.TimeLeft == 60f &&
            Vector3.Distance(game.player.transform.position, game.workStart.position) < .2f,
            "the camera returns to the normal commute, with the same player spawn, HUD and untouched timer");
        ui.OpenDayGuide();
        Require(ui.guideOverlay.activeInHierarchy && Time.timeScale == 0f &&
            ui.guideOverlay.GetComponentsInChildren<RawImage>(true).Length == 2 && ui.guidePreparationPage.activeInHierarchy &&
            !ui.guideFirstCaption.text.Contains("{키}"), "the photo guide pauses the closed shop and shows the player's key");
        ui.CloseOverlay();
        Require(GameObject.Find("Floor").GetComponent<MeshRenderer>().sharedMaterial.mainTexture != null &&
            GameObject.Find("Sidewalk").GetComponent<MeshRenderer>().sharedMaterial.mainTexture != null,
            "dining and outdoor materials are saved in the scene");
        if (stage == 62)
        {
            SceneManager.LoadScene("Title");
            Next();
            return;
        }
        Finish("PASS twilight set and Korean title, working controls/settings, two opening shots, normal finish and skip handoff, original commute state, and saved floor/pavement texture maps.");
    }
}
