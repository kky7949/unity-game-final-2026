using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class HungryGuestsCanvas
{
    public Button settingsButton;
    public Button albumButton;
    public GameObject settingsOverlay;
    public GameObject albumOverlay;
    public Button settingsRetry;
    public Slider settingsVolume;
    public Text settingsVolumeValue;
    public Slider musicVolume;
    public Text musicVolumeValue;
    public Button defeatAction;
    public Text defeatActionLabel;
    public Text albumName;
    public Text albumDescription;
    public RectTransform albumSecondCard;
    public Text albumSecondName;
    public Text albumSecondDescription;
    public RectTransform cardDock;
    public Text dockLabel;
    public Image screenFade;

    private Vector2[] cardPositions;
    private CanvasGroup[] cardGroups;
    private RectTransform[] albumCards;
    private RectTransform[] albumStacks;
    private static readonly string[] ExtraAlbumCardNames =
    {
        "Third Ability Playing Card", "Fourth Ability Playing Card", "Fifth Ability Playing Card",
        "Sixth Ability Playing Card", "Seventh Ability Playing Card"
    };
    private bool dealingCards;
    private bool cardStored;
    private float previousTimeScale = 1f;
    private HungryGuestsDisplayMenu displayMenu;

    internal bool OverlayOpen
    {
        get { return settingsOverlay != null && (settingsOverlay.activeSelf || albumOverlay.activeSelf) ||
            guideOverlay != null && guideOverlay.activeSelf; }
    }
    internal bool TransitionBusy { get { return traveling || resultScreen == ResultScreen.Rewards; } }

    private void SetUpCinematics()
    {
        if (dayMarkers != null)
            for (int index = 0; index < dayMarkers.Length; index++)
            {
                var label = dayMarkers[index].GetComponentInChildren<Text>(true);
                if (label != null)
                    label.text = (index + 1) + "일";
            }
        if (settingsOverlay == null)
            return;
        displayMenu = HungryGuestsDisplayMenu.Attach(settingsOverlay, settingsVolumeValue.font);
        settingsOverlay.SetActive(false);
        albumOverlay.SetActive(false);
        SetUpAlbumCards();
        settingsVolume.value = HungryGuestsSettings.EffectsVolume;
        SetVolumeLabel(settingsVolumeValue, settingsVolume.value);
        settingsVolume.onValueChanged.AddListener(ChangeEffectsVolume);
        if (musicVolume != null)
        {
            musicVolume.value = HungryGuestsSettings.MusicVolume;
            SetVolumeLabel(musicVolumeValue, musicVolume.value);
            musicVolume.onValueChanged.AddListener(ChangeMusicVolume);
        }
        if (rewardPanel != null)
        {
            if (HungryGuestsJourney.RewardPickCount(game.Day) == 2)
                SetUpRewardConfirmation();
            cardPositions = new Vector2[rewardButtons.Length];
            cardGroups = new CanvasGroup[rewardButtons.Length];
            for (int index = 0; index < rewardButtons.Length; index++)
            {
                cardPositions[index] = ((RectTransform)rewardButtons[index].transform).anchoredPosition;
                cardGroups[index] = rewardButtons[index].GetComponent<CanvasGroup>();
                var badge = (RectTransform)rewardButtons[index].transform.Find("New");
                badge.anchoredPosition = new Vector2(57f, badge.anchoredPosition.y);
                badge.sizeDelta = new Vector2(77f, badge.sizeDelta.y);
            }
        }
    }

    private void SetUpRewardConfirmation()
    {
        var rect = new GameObject("Confirm Two Cards", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(rewardPanel.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 22f);
        rect.sizeDelta = new Vector2(171f, 32f);
        var face = rect.gameObject.AddComponent<Image>();
        face.sprite = cardDock.GetComponent<Image>().sprite;
        face.type = Image.Type.Sliced;
        face.color = new Color32(53, 86, 69, 255);
        rewardContinue = rect.gameObject.AddComponent<Button>();
        rewardContinue.targetGraphic = face;
        rewardContinue.onClick.AddListener(ConfirmRewardPair);
        rewardConfirmLabel = AddCaption(rect, "Label", rewardHeading, 15);
        rect.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (screenFade != null && game.hasKitchen && HungryGuestsJourney.SelectionCount > 0)
        {
            SetFade(1f);
            StartCoroutine(FadeTo(0f, .6f));
        }
    }

    private void Update()
    {
        if (settingsButton == null)
            return;
        if (game.OpeningIntroPlaying)
        {
            settingsButton.gameObject.SetActive(false);
            albumButton.gameObject.SetActive(false);
            UpdateDayGuideButton(false);
            return;
        }
        settingsButton.gameObject.SetActive(!traveling && !game.ChairBitePlaying && !OverlayOpen);
        albumButton.gameObject.SetActive(!traveling && !game.ChairBitePlaying && !OverlayOpen &&
            (game.hasKitchen || cardStored) && HungryGuestsJourney.SelectionCount > 0);
        UpdateDayGuideButton(!traveling && !game.ChairBitePlaying && !OverlayOpen);
        if (Input.GetKeyDown(KeyCode.Escape) && !traveling && !game.ChairBitePlaying)
        {
            if (displayMenu != null && displayMenu.IsOpen)
                displayMenu.Back();
            else if (OverlayOpen)
                CloseOverlay();
            else
                OpenGameSettings();
        }
    }

    public void OpenGameSettings()
    {
        if (traveling || game.ChairBitePlaying || OverlayOpen)
            return;
        settingsRetry.gameObject.SetActive(game.CanRetry);
        ShowOverlay(settingsOverlay);
    }

    public void OpenAlbum()
    {
        if (traveling || game.ChairBitePlaying || OverlayOpen || HungryGuestsJourney.SelectionCount == 0)
            return;
        if (albumCards == null)
        {
            var first = HungryGuestsJourney.CollectedPerk;
            albumName.text = PerkName(first);
            albumDescription.text = PerkDescription(first, HungryGuestsJourney.PerkLevel(first));
        }
        else
            RefreshAlbumCards();
        ShowOverlay(albumOverlay);
    }

    private void SetUpAlbumCards()
    {
        if (albumSecondCard == null)
            return;
        var first = (RectTransform)albumName.rectTransform.parent;
        albumCards = new RectTransform[HungryGuestsJourney.MaxCards];
        albumCards[0] = first;
        albumCards[1] = albumSecondCard;
        for (int index = 2; index < albumCards.Length; index++)
        {
            var card = Instantiate(albumSecondCard, first.parent, false);
            card.name = ExtraAlbumCardNames[index - 2];
            albumCards[index] = card;
        }
        albumStacks = new RectTransform[albumCards.Length];
        for (int index = 0; index < albumCards.Length; index++)
        {
            var card = albumCards[index];
            var stack = new GameObject(card.name + " Stack", typeof(RectTransform)).GetComponent<RectTransform>();
            stack.SetParent(card.parent, false);
            stack.anchorMin = stack.anchorMax = card.anchorMin;
            stack.pivot = card.pivot;
            stack.sizeDelta = card.sizeDelta;
            stack.SetSiblingIndex(card.GetSiblingIndex());
            // 같은 능력은 한 번의 보상에 한 장만 나오므로 기존 카드 더미는 네 장까지만 그린다.
            for (int level = 4; level > 1; level--)
            {
                var back = AddAlbumStackImage(stack, "Card Back " + level, 0f, new Color32(235, 190, 111, 255));
                back.anchoredPosition = new Vector2(9f, 7f) * (level - 1);
                AddAlbumStackImage(back, "Card Face", 5f, new Color32(53, 86, 69, 255));
            }
            stack.gameObject.SetActive(false);
            albumStacks[index] = stack;
        }
    }

    private static RectTransform AddAlbumStackImage(RectTransform parent, string name, float inset, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = Vector2.one * -inset;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private void RefreshAlbumCards()
    {
        var perks = new RestaurantPerk[albumCards.Length];
        int distinct = 0;
        // 획득 순서대로 능력별 대표 카드만 남기고, 중복 카드는 레벨과 뒷면 더미로 표시한다.
        for (int index = 0; index < HungryGuestsJourney.SelectionCount; index++)
        {
            var perk = HungryGuestsJourney.CardAt(index);
            if (System.Array.IndexOf(perks, perk) < 0)
                perks[distinct++] = perk;
        }
        var panel = (RectTransform)albumCards[0].parent;
        const float spacing = 174f;
        const float rowSpacing = 148f;
        const int cardsPerRow = 4;
        float cardWidth = albumCards[0].sizeDelta.x;
        float rowWidth = cardWidth + spacing * (Mathf.Min(distinct, cardsPerRow) - 1);
        float width = Mathf.Max(410f, rowWidth + 84f);
        float extraHeight = distinct > cardsPerRow ? rowSpacing : 0f;
        panel.sizeDelta = new Vector2(width, 273f + extraHeight);
        var close = (RectTransform)panel.Find("Close");
        close.anchoredPosition = new Vector2((width - close.sizeDelta.x) * .5f, -208f - extraHeight);
        for (int index = 0; index < albumCards.Length; index++)
        {
            var card = albumCards[index];
            var stack = albumStacks[index];
            bool visible = index < distinct;
            card.gameObject.SetActive(visible);
            int level = HungryGuestsJourney.PerkLevel(perks[index]);
            stack.gameObject.SetActive(level > 1);
            if (!visible)
                continue;
            int row = index / cardsPerRow;
            int rowSize = Mathf.Min(cardsPerRow, distinct - row * cardsPerRow);
            float left = (width - cardWidth - spacing * (rowSize - 1)) * .5f;
            card.anchoredPosition = stack.anchoredPosition =
                new Vector2(left + spacing * (index % cardsPerRow), -68f - row * rowSpacing);
            for (int copy = 0; copy < stack.childCount; copy++)
                stack.GetChild(copy).gameObject.SetActive(copy >= stack.childCount - (level - 1));
            card.Find("Offer").GetComponent<Text>().text = PerkName(perks[index]);
            card.Find("Detail").GetComponent<Text>().text = PerkDescription(perks[index], level);
            var badge = card.Find("New").GetComponent<Text>();
            badge.text = "Lv. " + level;
            badge.gameObject.SetActive(true);
        }
    }

    private void ShowOverlay(GameObject overlay)
    {
        // 이미 설정된 시간 배율을 기억해 두어 설정이나 안내를 닫을 때 복원한다.
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        overlay.SetActive(true);
    }

    public void CloseOverlay()
    {
        if (!OverlayOpen)
            return;
        if (displayMenu != null && displayMenu.IsOpen)
            displayMenu.Close();
        settingsOverlay.SetActive(false);
        albumOverlay.SetActive(false);
        if (guideOverlay != null)
            guideOverlay.SetActive(false);
        Time.timeScale = previousTimeScale;
    }

    public void ResolveDefeat()
    {
        if (game.Round.State != RestaurantRoundState.Lost)
            return;
        if (game.CanRetry)
            StartService();
        else
            ReturnToTitle();
    }

    private void ChangeEffectsVolume(float value)
    {
        HungryGuestsSettings.SetEffectsVolume(value);
        SetVolumeLabel(settingsVolumeValue, value);
    }

    private void ChangeMusicVolume(float value)
    {
        HungryGuestsSettings.SetMusicVolume(value);
        SetVolumeLabel(musicVolumeValue, value);
    }

    private static void SetVolumeLabel(Text label, float value) { label.text = Mathf.RoundToInt(value * 100f) + "%"; }

    private void StartClosingCards()
    {
        if (cardGroups == null)
            return;
        resultScreen = ResultScreen.Rewards;
        rewardPanel.transform.Find("Closing Title").GetComponent<Text>().text = game.Day + "일차 마감 완료";
        selectedRewards.Clear();
        cardStored = false;
        dockLabel.text = "";
        dealingCards = true;
        for (int index = 0; index < cardGroups.Length; index++)
        {
            revealed[index] = flipping[index] = firstDiscovery[index] = false;
            cardGroups[index].alpha = 0f;
            rewardButtons[index].transform.localScale = Vector3.one;
            ((RectTransform)rewardButtons[index].transform).anchoredPosition = cardPositions[index] + Vector2.down * 78f;
        }
        StartCoroutine(DealClosingCards());
    }

    private IEnumerator DealClosingCards()
    {
        yield return new WaitForSecondsRealtime(.38f);
        HungryGuestsSoundscape.PlayDeal();
        for (float elapsed = 0f; elapsed < .79f; elapsed += Time.unscaledDeltaTime)
        {
            for (int index = 0; index < cardGroups.Length; index++)
            {
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - index * .13f) / .45f));
                ((RectTransform)rewardButtons[index].transform).anchoredPosition =
                    cardPositions[index] + Vector2.down * (78f * (1f - rise));
                cardGroups[index].alpha = rise;
            }
            yield return null;
        }
        for (int index = 0; index < cardGroups.Length; index++)
        {
            cardGroups[index].alpha = 1f;
            ((RectTransform)rewardButtons[index].transform).anchoredPosition = cardPositions[index];
        }
        dealingCards = false;
    }

    private IEnumerator CollectAndDepart()
    {
        traveling = true;
        rewardHeading.text = "카드집에 보관";
        // 선택한 카드를 차례로 보관하되, 고르지 않은 카드는 첫 장을 보관할 때 함께 숨긴다.
        for (int pick = 0; pick < selectedRewards.Count; pick++)
            yield return StoreRewardCard(selectedRewards[pick], pick == 0);
        cardStored = true;
        yield return new WaitForSecondsRealtime(.52f);
        yield return FadeTo(1f, .30f);
        resultScreen = ResultScreen.Route;
        RefreshResultScreens(true);
        yield return FadeTo(0f, .38f);
        yield return TravelToNextDay();
    }

    private IEnumerator StoreRewardCard(int index, bool fadeUnselected)
    {
        var card = (RectTransform)rewardButtons[index].transform;
        card.SetAsLastSibling();
        Vector3 start = card.position;
        Quaternion angle = card.localRotation;
        HungryGuestsSoundscape.PlayFlip();
        float duration = selectedRewards.Count > 1 ? .46f : .65f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            card.position = Vector3.Lerp(start, cardDock.position, progress);
            card.localRotation = Quaternion.Slerp(angle, Quaternion.identity, progress);
            card.localScale = Vector3.one * Mathf.Lerp(1f, .24f, progress);
            if (fadeUnselected)
                for (int other = 0; other < cardGroups.Length; other++)
                    if (!selectedRewards.Contains(other))
                        cardGroups[other].alpha = 1f - progress;
            yield return null;
        }
        cardGroups[index].alpha = 0f;
        var perk = HungryGuestsJourney.Offer(index);
        dockLabel.text = PerkName(perk) + " · Lv. " + HungryGuestsJourney.PerkLevel(perk);
    }

    private IEnumerator AdvanceServiceDay()
    {
        traveling = true;
        yield return new WaitForSecondsRealtime(.85f);
        yield return FadeTo(1f, .3f);
        resultScreen = ResultScreen.Route;
        RefreshResultScreens(true);
        yield return FadeTo(0f, .38f);
        yield return TravelToNextDay();
    }

    private IEnumerator FadeTo(float target, float duration)
    {
        if (screenFade == null)
            yield break;
        float start = screenFade.color.a;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            SetFade(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, elapsed / duration)));
            yield return null;
        }
        SetFade(target);
    }

    private void SetFade(float opacity)
    {
        screenFade.color = new Color(12f / 255f, 23f / 255f, 19f / 255f, opacity);
        screenFade.enabled = opacity > 0f;
        // 페이드가 거의 걷히면 이미지가 뒤의 버튼 입력을 가로채지 않게 한다.
        screenFade.raycastTarget = opacity > .05f;
    }
}
