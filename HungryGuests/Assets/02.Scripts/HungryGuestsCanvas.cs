using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed partial class HungryGuestsCanvas : MonoBehaviour
{
    public HungryGuestsGame game;
    public RectTransform hud;
    public RectTransform results;
    public Text served;
    public Text timer;
    public Image timeFill;
    public GameObject noticePanel;
    public Text notice;
    public RectTransform hintPanel;
    public Image hintGlow;
    public Text hintKey;
    public Text hintVerb;
    public RectTransform thoughtPanel;
    public Text thoughtLabel;
    public Text[] guestLabels;
    public Sprite guestMeterRing;
    public Text resultTitle;
    public Text resultCount;
    public Button nextStage;
    public Text[] kitchenLabels;
    public Text shelfLabel;
    public Text[] extraShelfLabels;
    public Image cookingRing;
    public RoundedCookingOutline cookingOutline;
    public Text dayProgressSummary;
    public Image[] dayMarkers;
    public RectTransform dayTraveler;
    public RectTransform journeyRoute;
    public Button routeContinue;
    public Button routeBack;
    public GameObject rewardPanel;
    public Text rewardHeading;
    public Button[] rewardButtons;
    public Button rewardContinue;

    private Font runtimeFont;
    private Image[] patienceBars;
    private Image[] angerBars;
    private Text[] queueLabels;
    private Image[] queueBars;
    private Image raidMarker;
    private Text livesLabel;
    private Text dayBadge;
    private RectTransform resultsPanel;
    private bool recordedWin;
    private bool traveling;
    private enum ResultScreen { Overview, Rewards, Route }
    private ResultScreen resultScreen;
    private readonly bool[] revealed = new bool[HungryGuestsJourney.OfferCount];
    private readonly bool[] flipping = new bool[HungryGuestsJourney.OfferCount];
    private readonly bool[] firstDiscovery = new bool[HungryGuestsJourney.OfferCount];
    private readonly List<int> selectedRewards = new List<int>(2);
    private Text rewardConfirmLabel;
    private const string SeenPerksPreference = "HungryGuests.SeenPerks";
    private static readonly Color TimerNormal = new Color32(149, 227, 213, 255);
    private static readonly Color TimerUrgent = new Color32(255, 204, 112, 255);

    private void Awake()
    {
        runtimeFont = ApplyDefaultFont(gameObject);
        AddGuestMeters();
        resultsPanel = (RectTransform)results.Find("Panel");
        SetUpCinematics();
        if (hintPanel != null)
            SetUpContextHud();
    }

    private void AddGuestMeters()
    {
        int count = guestLabels.Length;
        patienceBars = new Image[count];
        angerBars = new Image[count];
        queueLabels = new Text[count];
        queueBars = new Image[count];
        for (int index = 0; index < count; index++)
        {
            var panel = (RectTransform)guestLabels[index].transform.parent;
            patienceBars[index] = AddRoundMeter(panel, "Patience", new Vector2(-3f, 3f), 18f);
            angerBars[index] = AddRoundMeter(panel, "Anger", new Vector2(-3f, 3f), 27f);
            var row = AddOverlay("Door Queue " + (index + 1), Vector2.one, new Vector2(-18f, -61f), new Vector2(154f, 29f));
            row.gameObject.AddComponent<Image>().color = new Color32(27, 38, 35, 232);
            row.GetComponent<Image>().raycastTarget = false;
            queueLabels[index] = AddCaption(row, "Guest", guestLabels[index], 13);
            queueLabels[index].rectTransform.offsetMax = new Vector2(-28f, 0f);
            queueBars[index] = AddRoundMeter(row, "Patience", new Vector2(-15f, -14f), 17f);
            row.gameObject.SetActive(false);
        }
        var livesPanel = AddOverlay("Lives", new Vector2(0f, 1f), new Vector2(17f, -16f), new Vector2(128f, 29f));
        livesPanel.gameObject.AddComponent<Image>().color = new Color32(27, 38, 35, 232);
        livesPanel.GetComponent<Image>().raycastTarget = false;
        livesLabel = AddCaption(livesPanel, "Remaining Lives", served, 15);
        var badge = AddOverlay("Current Shift", new Vector2(.5f, 1f), new Vector2(0f, -16f), new Vector2(160f, 29f));
        dayBadge = AddCaption(badge, "Day", served, 15);
        var marker = AddOverlay("Anger Raid Target", new Vector2(.5f, .5f), Vector2.zero, new Vector2(25f, 25f));
        raidMarker = marker.gameObject.AddComponent<Image>();
        raidMarker.sprite = guestMeterRing;
        raidMarker.raycastTarget = false;
        var mark = AddCaption(marker, "Warning", served, 17);
        mark.text = "!";
        mark.fontStyle = FontStyle.Bold;
        marker.gameObject.SetActive(false);
    }

    private RectTransform AddOverlay(string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(hud, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static Text AddCaption(RectTransform panel, string name, Text style, int size)
    {
        var caption = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
        caption.rectTransform.SetParent(panel, false);
        caption.rectTransform.anchorMin = Vector2.zero;
        caption.rectTransform.anchorMax = Vector2.one;
        caption.rectTransform.offsetMin = new Vector2(4f, 3f);
        caption.rectTransform.offsetMax = new Vector2(-4f, 0f);
        caption.font = style.font;
        caption.color = style.color;
        caption.fontSize = size;
        caption.alignment = TextAnchor.MiddleCenter;
        caption.raycastTarget = false;
        return caption;
    }

    private Image AddRoundMeter(RectTransform parent, string name, Vector2 offset, float size)
    {
        var track = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        var rect = track.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.anchoredPosition = offset;
        rect.sizeDelta = Vector2.one * size;
        track.sprite = guestMeterRing;
        track.color = new Color32(27, 31, 31, 244);
        track.raycastTarget = false;
        var fill = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
        fill.rectTransform.SetParent(rect, false);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        fill.sprite = guestMeterRing;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.raycastTarget = false;
        return fill;
    }

    private static void SetMeter(Image meter, float fraction, bool isAnger = false)
    {
        // 음수는 게이지를 표시하지 않는 상태이고, 0은 비어 있는 게이지다.
        meter.transform.parent.gameObject.SetActive(fraction >= 0f);
        meter.fillAmount = Mathf.Clamp01(fraction);
        var color = isAnger ? (Color)new Color32(249, 109, 99, 255) :
            Color.Lerp(new Color32(248, 166, 95, 255), TimerNormal, Mathf.Clamp01(fraction * 1.5f));
        if (isAnger && fraction >= 1f)
            color.a = .56f + .44f * Mathf.PingPong(Time.unscaledTime * 3f, 1f);
        meter.color = color;
    }

    internal static Font ApplyDefaultFont(GameObject root)
    {
        var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 22);
        if (font == null)
            return null;
        var defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        // 씬에서 별도 글꼴을 지정한 제목 등은 그대로 두고 기본 글꼴만 바꾼다.
        foreach (var label in root.GetComponentsInChildren<Text>(true))
            if (label.font == defaultFont)
                label.font = font;
        return font;
    }

    private void OnDestroy()
    {
        if (OverlayOpen)
            Time.timeScale = previousTimeScale;
        if (runtimeFont != null)
            Destroy(runtimeFont);
    }

    public void StartService()
    {
        CloseOverlay();
        if (!game.CanRetry)
            return;
        StopAllCoroutines();
        dealingCards = traveling = false;
        if (screenFade != null)
            SetFade(0f);
        game.Begin();
        Refresh();
    }

    public void ReturnToTitle()
    {
        CloseOverlay();
        SceneManager.LoadScene(HungryGuestsTitle.TitleScene);
    }

    public void ContinueToKitchen()
    {
        if (!traveling && game.Day < HungryGuestsJourney.PlayableDays && game.Round.State == RestaurantRoundState.Won &&
            resultScreen == ResultScreen.Route && !HungryGuestsJourney.AwaitingReward)
            StartCoroutine(TravelToNextDay());
    }

    public void OpenNextScreen()
    {
        if (game.Round.State != RestaurantRoundState.Won)
            return;
        resultScreen = HungryGuestsJourney.AwaitingReward ? ResultScreen.Rewards : ResultScreen.Route;
        RefreshResultScreens(true);
    }

    public void OpenRoute()
    {
        if (game.Round.State != RestaurantRoundState.Won || HungryGuestsJourney.AwaitingReward)
            return;
        resultScreen = ResultScreen.Route;
        RefreshResultScreens(true);
    }

    public void BackFromResultScreen()
    {
        if (traveling)
            return;
        resultScreen = resultScreen == ResultScreen.Route && !game.hasKitchen ? ResultScreen.Rewards : ResultScreen.Overview;
        RefreshResultScreens(true);
    }

    public void ChooseReward(int index)
    {
        if (dealingCards || traveling || OverlayOpen || !HungryGuestsJourney.AwaitingReward ||
            resultScreen != ResultScreen.Rewards || game.Round.State != RestaurantRoundState.Won ||
            index < 0 || index >= revealed.Length || flipping[index])
            return;
        if (revealed[index])
        {
            if (HungryGuestsJourney.RewardPickCount(game.Day) == 2)
            {
                // 두 장을 고르는 날에는 확정하기 전까지 선택을 다시 바꿀 수 있다.
                if (!selectedRewards.Remove(index) && selectedRewards.Count < 2)
                    selectedRewards.Add(index);
            }
            else if (HungryGuestsJourney.Select(index))
            {
                selectedRewards.Add(index);
                StartCoroutine(CollectAndDepart());
            }
        }
        else
            StartCoroutine(RevealCard(index));
    }

    private void ConfirmRewardPair()
    {
        if (traveling || dealingCards || OverlayOpen || resultScreen != ResultScreen.Rewards ||
            selectedRewards.Count != 2 || !HungryGuestsJourney.SelectPair(selectedRewards[0], selectedRewards[1]))
            return;
        StartCoroutine(CollectAndDepart());
    }

    private IEnumerator RevealCard(int index)
    {
        flipping[index] = true;
        HungryGuestsSoundscape.PlayFlip();
        var card = rewardButtons[index].transform;
        for (float elapsed = 0f; elapsed < .32f; elapsed += Time.unscaledDeltaTime)
        {
            // 카드가 옆면을 보이는 순간에 뒷면을 능력 설명으로 바꾼다.
            if (elapsed >= .16f && !revealed[index])
                DiscoverOffer(index);
            card.localScale = new Vector3(Mathf.Max(.06f, Mathf.Abs(1f - elapsed / .16f)), 1f, 1f);
            yield return null;
        }
        if (!revealed[index])
            DiscoverOffer(index);
        card.localScale = Vector3.one;
        flipping[index] = false;
    }

    private void DiscoverOffer(int index)
    {
        revealed[index] = true;
        int flag = 1 << (int)HungryGuestsJourney.Offer(index);
        int seen = PlayerPrefs.GetInt(SeenPerksPreference, 0);
        firstDiscovery[index] = (seen & flag) == 0;
        if (firstDiscovery[index])
        {
            PlayerPrefs.SetInt(SeenPerksPreference, seen | flag);
            PlayerPrefs.Save();
        }
    }

    private IEnumerator TravelToNextDay()
    {
        var nextScene = HungryGuestsJourney.SceneForDay(game.Day + 1);
        if (nextScene == null)
            yield break;
        traveling = true;
        if (dayTraveler != null)
        {
            var start = TravelerPosition(game.Day - 1);
            var end = TravelerPosition(game.Day);
            for (float elapsed = 0f; elapsed < 1.15f; elapsed += Time.unscaledDeltaTime)
            {
                if (game.Round.State != RestaurantRoundState.Won)
                {
                    traveling = false;
                    yield break;
                }
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .1f) / .85f));
                dayTraveler.anchoredPosition = Vector2.Lerp(start, end, progress) + Vector2.up * (Mathf.Sin(Mathf.PI * progress) * 10f);
                yield return null;
            }
        }
        yield return FadeTo(1f, .43f);
        SceneManager.LoadScene(nextScene);
    }

    private void LateUpdate()
    {
        Refresh();
    }

    private void Refresh()
    {
        var round = game.Round;
        if (game.OpeningIntroPlaying)
        {
            hud.gameObject.SetActive(false);
            results.gameObject.SetActive(false);
            return;
        }
        bool won = round.State == RestaurantRoundState.Won;
        // 식탁을 물어뜯는 연출이 있는 날은 그 장면을 보여 준 뒤 실패 화면을 띄운다.
        bool showResults = won || (round.State == RestaurantRoundState.Lost && !game.ChairBitePlaying);
        hud.gameObject.SetActive(!showResults);
        results.gameObject.SetActive(showResults);

        if (showResults)
        {
            // 결과 화면을 매 프레임 갱신하므로 영업 기록과 보상 추첨은 처음 한 번만 처리한다.
            if (won && !recordedWin)
            {
                HungryGuestsJourney.Complete(game.Day, Random.Range(0, HungryGuestsJourney.RewardStartRange(game.Day)),
                    Random.Range(1, HungryGuestsJourney.OpeningPoolSize), Random.Range(0, 100), Random.Range(0, 100));
                recordedWin = true;
                if (HungryGuestsJourney.HasReward(game.Day) && HungryGuestsJourney.AwaitingReward && rewardPanel != null)
                    StartClosingCards();
                else if (game.Day < HungryGuestsJourney.PlayableDays)
                    StartCoroutine(AdvanceServiceDay());
            }
            RefreshResultScreens(won);
            resultTitle.text = won ? (game.Day == HungryGuestsJourney.PlayableDays ? game.Day + "일 영업 완료" : game.Day + "일차 마감 완료") :
                round.TablesDestroyed ? "식탁이 모두 사라졌어요" : "영업 시간이 끝났어요";
            resultCount.gameObject.SetActive(!won);
            resultCount.text = won ? "" : "남은 목숨 " + HungryGuestsJourney.Lives;
            if (defeatAction != null)
            {
                defeatAction.gameObject.SetActive(!won);
                defeatActionLabel.text = game.CanRetry ? "재도전   Enter" : "타이틀로";
            }
            return;
        }
        recordedWin = false;
        resultScreen = ResultScreen.Overview;

        bool closing = round.State == RestaurantRoundState.Closing;
        timer.transform.parent.gameObject.SetActive(game.ShowServiceStatus);
        dayBadge.gameObject.SetActive(game.ShowServiceStatus);
        dayBadge.text = game.Day + "일차";
        livesLabel.text = "목숨  " + new string('♥', HungryGuestsJourney.Lives) +
            new string('♡', HungryGuestsJourney.MaxLives - HungryGuestsJourney.Lives);
        served.text = "서빙 " + round.ServedCount + "   정리 " + round.ClearedCount;
        int seconds = Mathf.CeilToInt(round.TimeLeft);
        timer.text = closing ? "마감" : (seconds / 60) + ":" + (seconds % 60).ToString("00");
        timeFill.transform.parent.gameObject.SetActive(!closing);
        timeFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(round.TimeLeft / game.ServiceLimit), 1f);
        timeFill.color = round.TimeLeft < 15f ? TimerUrgent : TimerNormal;

        for (int index = 0; index < guestLabels.Length; index++)
            PositionGuestLabel(index);
        RefreshAngerTarget();
        RefreshDoorQueue();
        if (hintPanel != null)
            RefreshContextHud();
    }

    private void RefreshResultScreens(bool won)
    {
        bool showRoute = won && resultScreen == ResultScreen.Route;
        bool showRewards = won && resultScreen == ResultScreen.Rewards;
        resultsPanel.gameObject.SetActive(!showRoute && !showRewards);
        if (nextStage != null)
            nextStage.gameObject.SetActive(won && game.Day == HungryGuestsJourney.PlayableDays);
        if (journeyRoute != null)
        {
            journeyRoute.gameObject.SetActive(showRoute);
            if (showRoute)
                RefreshDayTrack();
        }
        if (rewardPanel != null)
        {
            rewardPanel.SetActive(showRewards);
            if (showRewards)
                RefreshRewardCards();
        }
    }

    private void RefreshDayTrack()
    {
        if (dayProgressSummary == null)
            return;
        int completed = HungryGuestsJourney.CompletedDays;
        dayProgressSummary.text = traveling ? (game.Day + 1) + "일차 출근길" : "영업 기록";
        var remaining = dayProgressSummary.transform.parent.Find("Days Remaining");
        if (remaining != null)
            remaining.GetComponent<Text>().text = "남은 영업 " + (HungryGuestsJourney.TotalDays - completed) + "일";
        if (dayTraveler != null && !traveling)
            dayTraveler.anchoredPosition = TravelerPosition(Mathf.Clamp(completed - 1, 0, dayMarkers.Length - 1));
        for (int index = 0; index < dayMarkers.Length; index++)
        {
            int day = index + 1;
            dayMarkers[index].color = day <= completed ? new Color32(67, 123, 102, 255) :
                day == HungryGuestsJourney.AvailableDay ? new Color32(118, 95, 62, 255) : new Color32(43, 57, 55, 255);
        }
        routeBack.gameObject.SetActive(!traveling);
        routeContinue.gameObject.SetActive(false);
    }

    private void RefreshRewardCards()
    {
        bool pickTwo = HungryGuestsJourney.RewardPickCount(game.Day) == 2;
        rewardHeading.text = traveling ? "카드집에 보관" : pickTwo ?
            "카드를 뒤집어 두 장을 고르고 확정하세요." : "카드를 뒤집어 보고 한 장을 고르세요.";
        if (rewardConfirmLabel != null)
        {
            rewardContinue.gameObject.SetActive(pickTwo && !traveling);
            rewardContinue.interactable = !dealingCards && !traveling && selectedRewards.Count == 2;
            rewardConfirmLabel.text = "선택 확정  " + selectedRewards.Count + "/2";
        }
        for (int index = 0; index < rewardButtons.Length; index++)
        {
            var offer = HungryGuestsJourney.Offer(index);
            var button = rewardButtons[index];
            bool selected = selectedRewards.Contains(index);
            bool collected = selected && traveling;
            // 확정 전에는 획득으로 오를 레벨을 미리 보여 준다. 보관 중에는 이미 반영된 레벨을 쓴다.
            int level = HungryGuestsJourney.PerkLevel(offer) + (collected ? 0 : 1);
            bool upgrade = level > 1;
            var name = button.transform.Find("Offer").GetComponent<Text>();
            var details = button.transform.Find("Detail").GetComponent<Text>();
            var badge = button.transform.Find("New").GetComponent<Text>();
            var color = revealed[index] ? new Color32(39, 55, 46, 255) : new Color32(252, 223, 156, 255);
            name.color = details.color = color;
            name.text = revealed[index] ? PerkName(offer) : "◆";
            details.text = revealed[index] ? PerkDescription(offer, level) : "뒤집기";
            badge.text = upgrade ? (collected ? "Lv. " + level : "Lv. " + (level - 1) + " → " + level) : "NEW";
            badge.gameObject.SetActive(revealed[index] && (upgrade || firstDiscovery[index]));
            button.transform.Find("Selected").gameObject.SetActive(selected);
            button.targetGraphic.color = selected ? new Color32(255, 220, 146, 255) :
                revealed[index] ? new Color32(250, 235, 196, 255) : new Color32(39, 78, 63, 255);
            button.interactable = !dealingCards && !traveling && !flipping[index];
        }
    }

    private Vector2 TravelerPosition(int index)
    {
        Vector2 node = dayMarkers[index].rectTransform.anchoredPosition;
        return node + new Vector2(2f, 21f);
    }

    private static string PerkName(RestaurantPerk perk)
    {
        if (perk == RestaurantPerk.QuickStep) return "빠른 걸음";
        if (perk == RestaurantPerk.FastCooking) return "능숙한 조리";
        if (perk == RestaurantPerk.ExtraWarning) return "한 박자 여유";
        if (perk == RestaurantPerk.WarmWelcome) return "따뜻한 환영";
        if (perk == RestaurantPerk.Overtime) return "여유 영업";
        if (perk == RestaurantPerk.SeatedPatience) return "편안한 자리";
        if (perk == RestaurantPerk.LightLoad) return "가벼운 운반";
        if (perk == RestaurantPerk.CalmGuests) return "차분한 응대";
        if (perk == RestaurantPerk.SureFooted) return "가뿐한 발밑";
        if (perk == RestaurantPerk.QuickTurnover) return "가벼운 작별";
        if (perk == RestaurantPerk.SecondHelping) return "두 번째 기회";
        if (perk == RestaurantPerk.LongReach) return "긴 팔";
        if (perk == RestaurantPerk.SpareApron) return "여벌 앞치마";
        return "식탁 보강";
    }

    private static string PerkDescription(RestaurantPerk perk, int level)
    {
        if (perk == RestaurantPerk.QuickStep) return "이동 속도 " + 15 * level + "% 증가";
        if (perk == RestaurantPerk.FastCooking) return "조리 진행 속도 " + 20 * level + "% 증가";
        if (perk == RestaurantPerk.ExtraWarning) return "식탁 공격 예고 " + level + "초 연장";
        if (perk == RestaurantPerk.WarmWelcome) return "줄에 선 손님의\n인내심 " + 4 * level + "초 증가";
        if (perk == RestaurantPerk.Overtime) return "영업 시간\n" + 15 * level + "초 증가";
        if (perk == RestaurantPerk.SeatedPatience) return "앉은 손님의 인내심\n" + 6 * level + "초 증가";
        if (perk == RestaurantPerk.LightLoad) return "쓰레기봉투 이동 감속\n12% → " + Mathf.Max(0, 12 - 6 * level) + "%";
        if (perk == RestaurantPerk.CalmGuests) return "손님 분노 증가량\n" + 15 * level + "% 감소";
        if (perk == RestaurantPerk.SureFooted) return "바닥 쓰레기 감속\n22% → " + (22 - 8 * level) + "%";
        if (perk == RestaurantPerk.QuickTurnover) return "식사 뒤 일어나기까지\n" + 20 * level + "% 단축";
        if (perk == RestaurantPerk.SecondHelping) return "접시를 먹은 손님의\n인내심 " + (30 + 10 * level) + "% 회복";
        if (perk == RestaurantPerk.LongReach)
            return "실내 상호작용 거리\n" + (HungryGuestsJourney.LongReachCentimetersPerLevel * level) + "cm 증가";
        if (perk == RestaurantPerk.SpareApron) return "최대 목숨 +" + level + "\n획득 시 목숨 하나 회복";
        return "식탁 첫 파손의 시간 손실\n5초 → " + Mathf.Max(0, 5 - 2 * level) + "초";
    }

    private void PositionGuestLabel(int index)
    {
        var label = guestLabels[index];
        var panel = (RectTransform)label.rectTransform.parent;
        var guest = game.guests[index];
        if (!guest.HasEntered || !game.GuestVisible(guest))
        {
            panel.gameObject.SetActive(false);
            return;
        }
        float patience = game.GuestPatience(index);
        float anger = game.GuestAnger(index);
        string note = game.GuestNote(index);
        if (string.IsNullOrEmpty(note) && patience < 0f && anger <= 0f)
        {
            panel.gameObject.SetActive(false);
            return;
        }
        SetMeter(patienceBars[index], patience);
        SetMeter(angerBars[index], anger > 0f ? anger : -1f, true);
        label.text = note;
        var size = label.rectTransform.sizeDelta;
        size.x = Mathf.Clamp(Mathf.Ceil(label.preferredWidth) + 12f, 36f, game.GuestInQueue(index) ? 93f : 146f);
        label.rectTransform.sizeDelta = size;
        size.y = Mathf.Max(24f, Mathf.Ceil(label.preferredHeight) + 8f);
        label.rectTransform.sizeDelta = size;
        panel.sizeDelta = new Vector2(size.x + 12f, size.y);
        Vector3 world = guest.transform.position + Vector3.up * (guest.order == RestaurantFood.Bread ? .9f : 1.8f);
        bool visible = PositionOver(panel, world, Vector2.up * 16f);
        panel.gameObject.SetActive(visible);
    }

    private void RefreshDoorQueue()
    {
        bool indoors = !game.gameCamera.GetComponent<HungryGuestsCamera>().IsOutside;
        int row = 0;
        for (int index = 0; index < queueLabels.Length; index++)
        {
            var label = queueLabels[index];
            var panel = (RectTransform)label.transform.parent;
            bool visible = indoors && game.GuestInQueue(index);
            panel.gameObject.SetActive(visible);
            if (!visible)
                continue;
            panel.anchoredPosition = new Vector2(-18f, -61f - row++ * 40f);
            label.text = "대기 · " + game.guests[index].GuestName;
            SetMeter(queueBars[index], game.GuestPatience(index));
        }
    }

    private void RefreshAngerTarget()
    {
        var target = game.AngerTarget;
        bool inside = !game.gameCamera.GetComponent<HungryGuestsCamera>().IsOutside;
        bool visible = target != null && inside &&
            PositionOver(raidMarker.rectTransform, target.position + Vector3.up * .48f, new Vector2(17f, 9f));
        raidMarker.gameObject.SetActive(visible);
        if (visible)
            raidMarker.color = new Color(1f, .37f, .30f, .60f + .40f * Mathf.PingPong(Time.unscaledTime * 3f, 1f));
    }

    private bool PositionOver(RectTransform panel, Vector3 point, Vector2 offset)
    {
        // 월드 위치를 UI 좌표로 바꾸고, 라벨을 배치할 화면 여유가 있는지 확인한다.
        Vector3 screen = game.gameCamera.WorldToScreenPoint(point);
        Vector2 position;
        float right = hud.rect.width * .5f - panel.rect.width * .5f - 8f;
        float top = hud.rect.height * .5f - panel.rect.height * .5f - 10f;
        bool visible = RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, screen, null, out position)
            && screen.z > 0f && Mathf.Abs(position.x) < right && Mathf.Abs(position.y) < top;
        if (visible)
            panel.anchoredPosition = position + offset;
        return visible;
    }
}
