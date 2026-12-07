using UnityEngine;
using UnityEngine.UI;

public sealed partial class HungryGuestsCanvas
{
    public GameObject guideOverlay;
    public Button guideButton;
    public Text guideFirstCaption;
    public Text guideSecondCaption;
    public GameObject guidePreparationPage;
    public GameObject guideServicePage;
    public Button guidePreparationTab;
    public Button guideServiceTab;
    public Text[] guideBindingLabels;
    private bool entranceGuideShown;
    private string[] guideBindingTemplates;

    internal void OfferEntranceGuide()
    {
        if (!entranceGuideShown && game.Round.State == RestaurantRoundState.Waiting)
            OpenDayGuide();
    }

    public void OpenDayGuide()
    {
        if (guideOverlay == null || OverlayOpen || traveling || game.OpeningIntroPlaying || game.ChairBitePlaying)
            return;
        var state = game.Round.State;
        if (state == RestaurantRoundState.Won || state == RestaurantRoundState.Lost)
            return;

        // {키}가 있는 원본 문구를 저장해 두고, 안내를 열 때마다 현재 설정된 키로 바꾼다.
        if (guideBindingLabels == null || guideBindingLabels.Length == 0)
            guideBindingLabels = new[] { guideFirstCaption, guideSecondCaption };
        if (guideBindingTemplates == null)
            guideBindingTemplates = System.Array.ConvertAll(guideBindingLabels, label => label.text);
        string interact = HungryGuestsSettings.KeyName(RestaurantAction.Interact);
        for (int index = 0; index < guideBindingLabels.Length; index++)
            guideBindingLabels[index].text = guideBindingTemplates[index].Replace("{키}", interact);
        ShowGuidePage(state == RestaurantRoundState.Waiting);
        entranceGuideShown = true;
        ShowOverlay(guideOverlay);
    }

    public void ShowPreparationGuide() { ShowGuidePage(true); }
    public void ShowServiceGuide() { ShowGuidePage(false); }

    private void ShowGuidePage(bool preparation)
    {
        if (guidePreparationPage == null || guideServicePage == null)
            return;
        guidePreparationPage.SetActive(preparation);
        guideServicePage.SetActive(!preparation);
        StyleGuideTab(guidePreparationTab, preparation);
        StyleGuideTab(guideServiceTab, !preparation);
    }

    private static void StyleGuideTab(Button tab, bool selected)
    {
        tab.targetGraphic.color = selected ? new Color32(245, 178, 101, 255) : new Color32(63, 87, 76, 255);
        tab.GetComponentInChildren<Text>().color = selected ? new Color32(46, 37, 26, 255) : new Color32(255, 237, 206, 255);
    }

    private void UpdateDayGuideButton(bool available)
    {
        if (guideButton == null)
            return;
        bool show = available && game.Round.State != RestaurantRoundState.Won && game.Round.State != RestaurantRoundState.Lost;
        guideButton.gameObject.SetActive(show);
        if (!Input.GetKeyDown(KeyCode.F1))
            return;
        if (guideOverlay != null && guideOverlay.activeSelf)
            CloseOverlay();
        else if (show)
            OpenDayGuide();
    }
}
