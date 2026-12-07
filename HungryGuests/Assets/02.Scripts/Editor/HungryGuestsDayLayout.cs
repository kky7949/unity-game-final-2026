using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Layout = HungryGuestsCanvasSetup;

// 1·2일차 씬의 결과 화면, 영업 기록과 출근 동선에 필요한 UI 및 오브젝트를 설치한다.
internal static class HungryGuestsDayLayout
{
    private const string Art = "Assets/03.Art/Restaurant/";
    private static readonly Color Cream = new Color32(250, 240, 216, 255);
    private static readonly Color Gold = new Color32(248, 205, 126, 255);
    private static readonly Color PanelInk = new Color32(25, 40, 36, 255);
    private static readonly Color SoftButton = new Color32(59, 81, 70, 255);
    private const string RoundedArt = Art + "Rounded Keycap.png";

    [MenuItem("Tools/HungryGuests/Apply Separate Reward and Route Screens")]
    private static void ApplyResultScreens()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var rounded = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedArt);
        var bite = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/meal_toast_bite.mp3");
        var chew = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/meal_toast_chew.mp3");
        var sip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/meal_soup_sip.mp3");
        if (rounded == null || bite == null || chew == null || sip == null)
            throw new IOException("Import the rounded sprite and three meal recordings first.");

        foreach (var path in new[] { HungryGuestsBuildTools.RestaurantPath, HungryGuestsBuildTools.KitchenPath })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
            if (ui.journeyRoute == null)
                SeparateResultScreens(ui, rounded);
            var effects = ui.game.effects;
            effects.breadBite = bite;
            effects.breadChew = chew;
            effects.soupSip = sip;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save " + path);
        }
        EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        Debug.Log("Saved separate reward and route screens, with three recorded meal sounds in both shifts.");
    }

    private static void SeparateResultScreens(HungryGuestsCanvas ui, Sprite rounded)
    {
        var summary = (RectTransform)ui.results.Find("Panel");
        summary.sizeDelta = new Vector2(540, 236);
        ui.resultTitle.rectTransform.anchoredPosition = new Vector2(24, -23);
        ui.resultCount.rectTransform.anchoredPosition = new Vector2(24, -74);
        ((RectTransform)summary.Find("Retry")).anchoredPosition = new Vector2(36, -121);
        ((RectTransform)summary.Find("Back to Title")).anchoredPosition = new Vector2(280, -121);
        if (ui.nextStage != null)
            Object.DestroyImmediate(ui.nextStage.gameObject);
        if (ui.rewardPanel != null)
            Object.DestroyImmediate(ui.rewardPanel);
        ui.nextStage = ScreenButton(summary, "Next Stage", ui.game.hasKitchen ? "영업 기록 보기" : "능력 고르기",
            36, 177, 468, Gold, rounded, ui.OpenNextScreen);

        // 기존 날짜 표시와 진행 캐릭터를 옮겨 런타임에서 연결해 둔 참조를 유지한다.
        var route = ResultPanel(ui.results, "Journey Route", 724, 290, rounded);
        ui.journeyRoute = route;
        var track = Layout.Top(route, "Seven Day Route", 91, 66, 540, 126);
        var heading = ui.dayProgressSummary.rectTransform;
        var remaining = (RectTransform)summary.Find("Days Remaining");
        heading.SetParent(route, false);
        heading.anchoredPosition = new Vector2(39, -26);
        ui.dayProgressSummary.fontSize = 22;
        remaining.SetParent(route, false);
        remaining.anchoredPosition = new Vector2(519, -26);
        summary.Find("Route Accent").SetParent(track, false);
        for (int index = 1; index < HungryGuestsJourney.TotalDays; index++)
            summary.Find("Route " + index).SetParent(track, false);
        for (int index = 0; index < ui.dayMarkers.Length; index++)
        {
            ui.dayMarkers[index].transform.SetParent(track, false);
            var milestone = summary.Find("Reward Milestone " + (index + 1));
            if (milestone != null)
                milestone.SetParent(track, false);
        }
        ui.dayTraveler.SetParent(track, false);
        ui.routeBack = ScreenButton(route, "Back", "뒤로", 42, 223, 168, SoftButton, rounded, ui.BackFromResultScreen);
        ui.routeContinue = ui.game.hasKitchen ?
            ScreenButton(route, "Continue", "타이틀로", 503, 223, 179, Gold, rounded, ui.ReturnToTitle) :
            ScreenButton(route, "Continue", "2일차 출근", 503, 223, 179, Gold, rounded, ui.ContinueToKitchen);
        route.gameObject.SetActive(false);

        if (ui.game.hasKitchen)
            return;
        var cards = ResultPanel(ui.results, "Reward Cards", 800, 362, rounded);
        ui.rewardPanel = cards.gameObject;
        Layout.Label(cards, "Title", "2일차에 가져갈 능력", 41, 23, 620, 42, 27, Cream, TextAnchor.MiddleLeft, true);
        Layout.Label(cards, "Instructions", "뒤집어 확인하고, 선택한 카드를 다시 누르면 뺄 수 있어요.",
            42, 67, 676, 27, 15, Cream, TextAnchor.MiddleLeft);
        ui.rewardHeading = Layout.Label(cards, "Selection Count", "", 606, 28, 150, 34, 19, Gold, TextAnchor.MiddleRight, true);
        ui.rewardButtons = new Button[HungryGuestsJourney.OfferCount];
        for (int index = 0; index < ui.rewardButtons.Length; index++)
        {
            const float width = 171;
            var card = Layout.Rect(cards, "Choose Reward " + index, new Vector2(0f, 1f), Layout.Center,
                new Vector2(41f + width * .5f + index * 182f, -182f), new Vector2(width, 142f));
            var image = Layout.Block(card, SoftButton);
            RoundPanel(image, rounded);
            image.raycastTarget = true;
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Layout.Label(card, "Offer", "", 8, 35, width - 16, 34, 19, Cream, TextAnchor.MiddleCenter, true);
            Layout.Label(card, "Detail", "", 8, 73, width - 16, 53, 14, Cream, TextAnchor.MiddleCenter);
            Layout.Label(card, "New", "NEW", 102, 9, 56, 21, 13, Gold, TextAnchor.MiddleRight, true);
            Layout.Label(card, "Selected", "✓", 13, 9, 24, 21, 16, Gold, TextAnchor.MiddleLeft, true);
            UnityEventTools.AddIntPersistentListener(button.onClick, ui.ChooseReward, index);
            ui.rewardButtons[index] = button;
        }
        ScreenButton(cards, "Back", "뒤로", 42, 288, 168, SoftButton, rounded, ui.BackFromResultScreen);
        ui.rewardContinue = ScreenButton(cards, "Confirm", "영업 기록으로", 543, 288, 215, Gold, rounded, ui.OpenRoute);
        cards.gameObject.SetActive(false);
    }

    private static RectTransform ResultPanel(RectTransform parent, string name, float width, float height, Sprite rounded)
    {
        var rect = Layout.Rect(parent, name, Layout.Center, Layout.Center, Vector2.zero, new Vector2(width, height));
        RoundPanel(Layout.Block(rect, PanelInk), rounded);
        return rect;
    }

    private static Button ScreenButton(RectTransform parent, string name, string label, float x, float y, float width,
        Color color, Sprite rounded, UnityEngine.Events.UnityAction action)
    {
        const float height = 44f;
        var rect = Layout.Top(parent, name, x, y, width, height);
        var image = Layout.Block(rect, color);
        RoundPanel(image, rounded);
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Layout.Label(rect, "Label", label, 0, 0, width, height, 17, color == Gold ? PanelInk : Cream, TextAnchor.MiddleCenter, true);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    [MenuItem("Tools/HungryGuests/Apply Journey Cards and Guests")]
    private static void ApplyJourney()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var importer = (TextureImporter)AssetImporter.GetAtPath(RoundedArt);
        // 이미지 크기를 바꿔도 모서리 두께가 유지되도록 9슬라이스 경계를 저장한다.
        var border = new Vector4(16, 16, 16, 16);
        if (importer.spriteBorder != border)
        {
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }
        var rounded = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedArt);

        foreach (var path in new[] { HungryGuestsBuildTools.RestaurantPath, HungryGuestsBuildTools.KitchenPath })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
            if (ui.dayProgressSummary == null)
                AddDayTrack(ui);
            if (ui.dayTraveler == null)
                DesignJourney(ui, rounded);
            FitPrompts(ui, rounded);
            if (ui.game.hasKitchen)
                PrepareKitchenShift(ui);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save " + path);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        Debug.Log("Saved journey cards, five Day 2 guests, commute and recorded kitchen sounds.");
    }

    private static void DesignJourney(HungryGuestsCanvas ui, Sprite rounded)
    {
        var panel = (RectTransform)ui.results.Find("Panel");
        panel.sizeDelta = new Vector2(540, ui.game.hasKitchen ? 270 : 432);
        RoundPanel(panel.GetComponent<Image>(), rounded);
        var accent = Layout.Top(panel, "Route Accent", 34, 14, 27, 3);
        Layout.Block(accent, Gold);
        panel.Find("Accent").gameObject.SetActive(false);
        ui.dayProgressSummary.rectTransform.anchoredPosition = new Vector2(34, -21);
        Layout.Label(panel, "Days Remaining", "", 340, 21, 166, 24, 14, Gold, TextAnchor.MiddleRight, true);

        const float step = 69;
        for (int index = 0; index < ui.dayMarkers.Length; index++)
        {
            var node = ui.dayMarkers[index];
            float x = 45 + index * step;
            float y = index % 2 == 0 ? 69 : 76;
            node.rectTransform.anchoredPosition = new Vector2(x, -y);
            node.rectTransform.sizeDelta = new Vector2(36, 29);
            node.sprite = rounded;
            var label = (RectTransform)node.transform.Find("Number");
            label.sizeDelta = node.rectTransform.sizeDelta;
            var milestone = (RectTransform)panel.Find("Reward Milestone " + (index + 1));
            if (milestone != null)
            {
                milestone.sizeDelta = new Vector2(44, 17);
                milestone.anchoredPosition = new Vector2(x - 4, -104);
                milestone.GetComponent<Text>().text = "◆";
            }
            if (index == 0)
                continue;
            float slope = index % 2 == 0 ? -7 : 7;
            var link = Layout.Rect(panel, "Route " + index, new Vector2(0, 1), Layout.Center,
                new Vector2(x + 18 - step * .5f, -y - 14.5f + slope * .5f), new Vector2(step, 2));
            link.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(slope, step) * Mathf.Rad2Deg);
            Layout.Block(link, new Color32(116, 136, 115, 255));
            link.SetSiblingIndex(ui.dayMarkers[0].transform.GetSiblingIndex());
        }
        ui.dayTraveler = Layout.Top(panel, "Apron Traveler", 0, 0, 32, 25);
        var pin = Layout.Block(ui.dayTraveler, new Color32(244, 207, 133, 255));
        pin.sprite = rounded;
        Layout.Block(Layout.Top(ui.dayTraveler, "Apron Neck", 13, 5, 6, 5), new Color32(68, 63, 49, 255));
        Layout.Block(Layout.Top(ui.dayTraveler, "Apron", 9, 9, 14, 11), new Color32(68, 63, 49, 255));
        Layout.Block(Layout.Top(ui.dayTraveler, "Apron Pocket", 15, 13, 5, 4), Cream);
        ui.resultTitle.rectTransform.anchoredPosition = new Vector2(24, -128);
        ui.resultCount.rectTransform.anchoredPosition = new Vector2(24, -174);
        ui.resultTitle.fontSize = 28;
        if (ui.nextStage == null)
        {
            ((RectTransform)panel.Find("Retry")).anchoredPosition = new Vector2(36, -216);
            ((RectTransform)panel.Find("Back to Title")).anchoredPosition = new Vector2(280, -216);
            return;
        }

        ((RectTransform)ui.rewardPanel.transform).anchoredPosition = new Vector2(36, -219);
        for (int index = 0; index < ui.rewardButtons.Length; index++)
        {
            var card = (RectTransform)ui.rewardButtons[index].transform;
            card.pivot = Layout.Center;
            card.anchoredPosition = new Vector2(112 + index * 244, -65);
            card.sizeDelta = new Vector2(224, 76);
            RoundPanel(card.GetComponent<Image>(), rounded);
            var name = card.Find("Offer").GetComponent<Text>();
            name.rectTransform.anchoredPosition = new Vector2(4, -17);
            name.rectTransform.sizeDelta = new Vector2(216, 28);
            name.fontSize = 16;
            Layout.Label(card, "Detail", "", 4, 43, 216, 24, 13, Cream, TextAnchor.MiddleCenter);
            Layout.Label(card, "New", "NEW", 170, 4, 42, 18, 11, Gold, TextAnchor.MiddleRight, true);
            Layout.Label(card, "Selected", "✓", 12, 5, 22, 18, 14, Gold, TextAnchor.MiddleLeft, true);
        }
        ((RectTransform)panel.Find("Retry")).anchoredPosition = new Vector2(36, -331);
        ((RectTransform)panel.Find("Back to Title")).anchoredPosition = new Vector2(280, -331);
        ((RectTransform)ui.nextStage.transform).anchoredPosition = new Vector2(36, -378);
        ((RectTransform)ui.nextStage.transform).sizeDelta = new Vector2(468, 44);
        var button = ui.nextStage.GetComponentInChildren<Text>();
        button.rectTransform.sizeDelta = new Vector2(468, 44);
        button.text = "2일차 출근";
        RoundPanel(ui.nextStage.GetComponent<Image>(), rounded);
    }

    private static void FitPrompts(HungryGuestsCanvas ui, Sprite rounded)
    {
        var status = (RectTransform)ui.timer.transform.parent;
        status.sizeDelta = new Vector2(193, 35);
        ui.served.rectTransform.sizeDelta = new Vector2(118, 29);
        ui.timer.rectTransform.anchoredPosition = new Vector2(128, 0);
        ((RectTransform)ui.timeFill.transform.parent).anchoredPosition = new Vector2(132, -28);
        RoundPanel(ui.thoughtPanel.GetComponent<Image>(), rounded);
        ui.thoughtLabel.rectTransform.anchoredPosition = new Vector2(8, 0);
        ui.thoughtLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        ui.thoughtLabel.verticalOverflow = VerticalWrapMode.Overflow;
        var tail = (RectTransform)ui.thoughtPanel.Find("Speech Tail");
        tail.anchorMin = tail.anchorMax = new Vector2(.5f, 0);
        tail.pivot = Layout.Center;
        tail.anchoredPosition = new Vector2(0, 1);
        var action = (RectTransform)ui.hintPanel.Find("Action");
        action.anchoredPosition = new Vector2(82, -5);
        foreach (var label in ui.guestLabels)
        {
            RoundPanel(label.transform.parent.GetComponent<Image>(), rounded);
            label.rectTransform.anchoredPosition = new Vector2(6, 0);
            label.rectTransform.sizeDelta = new Vector2(146, 24);
            label.verticalOverflow = VerticalWrapMode.Overflow;
        }
        if (ui.cookingOutline != null)
            ui.cookingOutline.transform.parent.SetAsLastSibling();
    }

    private static void PrepareKitchenShift(HungryGuestsCanvas ui)
    {
        SetUpCooking(ui);
        var game = ui.game;
        game.stageEntry = null;
        var guests = new List<RestaurantGuest>(game.guests);
        var labels = new List<Text>(ui.guestLabels);
        var names = new[] { "황금버섯", "해골 손님", "푸른버섯" };
        while (guests.Count < 5)
        {
            int index = guests.Count;
            int model = index % 2;
            var original = guests[model];
            var copy = Object.Instantiate(original.gameObject);
            copy.transform.SetParent(original.transform.parent, false);
            copy.transform.localPosition = original.transform.localPosition;
            copy.transform.localRotation = original.transform.localRotation;
            copy.transform.localScale = original.transform.localScale;
            copy.name = "Day 2 Visitor " + (index + 1);
            var guest = copy.GetComponent<RestaurantGuest>();
            guest.guestName = names[index - 2];
            if (guest.alternativeModel != null)
            {
                var cap = guest.alternativeModel.transform.Find("Red Cap").GetComponent<Renderer>();
                cap.sharedMaterial = index == 2 ? ColorMaterial("Golden Mushroom Cap", new Color32(220, 164, 60, 255))
                    : ColorMaterial("Blue Mushroom Cap", new Color32(79, 151, 181, 255));
            }
            guests.Add(guest);
            var tag = Object.Instantiate(labels[model].transform.parent.gameObject);
            ((RectTransform)tag.transform).SetParent(ui.hud, false);
            tag.name = "Guest Status " + (index + 1);
            labels.Add(tag.GetComponentInChildren<Text>(true));
        }
        game.guests = guests.ToArray();
        ui.guestLabels = labels.ToArray();
        var oven = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/kitchen_oven_recording.wav");
        var pot = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/kitchen_pot_recording.ogg");
        if (oven == null || pot == null)
            throw new IOException("The oven and stockpot recordings must be imported first.");
        game.effects.cookingSounds = new[] { oven, pot };
        game.effects.cookingSource.volume = .42f;
    }

    private static void RoundPanel(Image image, Sprite rounded)
    {
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
    }

    [MenuItem("Tools/HungryGuests/Apply Day Progress and East Lane")]
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        foreach (var path in new[] { HungryGuestsBuildTools.RestaurantPath, HungryGuestsBuildTools.KitchenPath })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
            if (ui.game.eastStreetStart == null)
                BuildEastLane(ui.game);
            if (ui.dayProgressSummary == null)
                AddDayTrack(ui);
            if (ui.game.hasKitchen)
                SetUpCooking(ui);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the updated day in " + path);
        }
        EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Saved seven-day progress, east lane and cooking presentation in both days.");
    }

    private static void BuildEastLane(HungryGuestsGame game)
    {
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        var courtyard = camera.doorway.parent;
        foreach (Transform part in courtyard)
        {
            if ((part.name != "Side Wall" && part.name != "Side Wall Cap") || part.position.x < 0f)
                continue;
            float north = part.position.z + part.localScale.z * .5f;
            Vector3 size = part.localScale;
            size.z = north + 5.62f;
            part.localScale = size;
            Vector3 position = part.position;
            position.z = (north - 5.62f) * .5f;
            part.position = position;
        }

        var lane = Point(courtyard, "East Side Lane", Vector3.zero);
        var pavement = Load("Kitchen Stone");
        var stone = Load("Kitchen Tile");
        var wood = Load("Wall");
        var teal = Load("Trim");
        var light = Load("BreadStation");
        var leaf = ColorMaterial("Lane Foliage", new Color32(104, 144, 94, 255));
        var pale = ColorMaterial("Lane Plaster", new Color32(157, 122, 98, 255));
        var dark = Load("Kitchen Iron");

        Block(lane, "Sidewalk", new Vector3(5.90f, -.13f, -6.55f), new Vector3(7.60f, .26f, 2.03f), pavement, true);
        Block(lane, "South Curb", new Vector3(5.91f, .12f, -7.62f), new Vector3(7.63f, .24f, .15f), stone, true);
        Block(lane, "Paving Border", new Vector3(5.91f, -.09f, -8.10f), new Vector3(7.63f, .17f, .92f), teal);
        Block(lane, "East Curb", new Vector3(9.71f, .14f, -6.56f), new Vector3(.16f, .28f, 2.10f), stone, true);
        Block(lane, "Neighbour Garden Wall", new Vector3(6.32f, .83f, -4.88f), new Vector3(6.50f, 1.66f, .60f), pale, true);
        Block(lane, "Garden Wall Coping", new Vector3(6.32f, 1.69f, -4.89f), new Vector3(6.63f, .15f, .71f), teal);
        for (int index = 0; index < 7; index++)
            Block(lane, "Paving Strip", new Vector3(2.72f + index * 1.03f, .006f, -6.99f), new Vector3(.67f, .012f, .13f), stone);
        for (int index = 0; index < 2; index++)
        {
            float x = 3.92f + index * 4.02f;
            Block(lane, "Planter", new Vector3(x, .25f, -5.54f), new Vector3(.91f, .5f, .45f), wood);
            for (int sprout = 0; sprout < 3; sprout++)
                Shape(lane, "Plant", PrimitiveType.Sphere, new Vector3(x + (sprout - 1) * .25f, .54f + sprout * .065f, -5.54f),
                    new Vector3(.31f, .37f, .35f), leaf);
            Block(lane, "Lantern Post", new Vector3(x + .72f, .62f, -5.54f), new Vector3(.085f, 1.24f, .09f), dark);
            Block(lane, "Lantern Glass", new Vector3(x + .72f, 1.32f, -5.54f), new Vector3(.22f, .29f, .22f), light);
            Block(lane, "Lantern Cap", new Vector3(x + .72f, 1.49f, -5.54f), new Vector3(.31f, .08f, .31f), teal);
        }
        Block(lane, "Bench Seat", new Vector3(6.06f, .43f, -5.51f), new Vector3(1.48f, .13f, .43f), wood);
        Block(lane, "Bench Back", new Vector3(6.06f, .65f, -5.34f), new Vector3(1.48f, .27f, .09f), wood);
        for (int side = -1; side <= 1; side += 2)
            Block(lane, "Bench Leg", new Vector3(6.06f + side * .58f, .20f, -5.51f), new Vector3(.10f, .4f, .31f), dark);

        game.eastCourtyardTurn = Point(lane, "Turn at Courtyard", new Vector3(1.48f, 0, -6.57f));
        game.eastStreetStart = Point(lane, "East Arrival and Exit", new Vector3(9.15f, 0, -6.57f));
        camera.eastStreetView = Point(lane, "East Lane Tracking View", new Vector3(6.48f, 4.90f, -12.03f));
        camera.eastStreetView.LookAt(new Vector3(5.40f, .54f, -6.30f));
        var renderers = new List<Renderer>(camera.outdoorRenderers);
        renderers.AddRange(lane.GetComponentsInChildren<Renderer>(true));
        camera.outdoorRenderers = renderers.ToArray();
    }

    private static void AddDayTrack(HungryGuestsCanvas ui)
    {
        const int cards = HungryGuestsJourney.TotalDays;
        var panel = (RectTransform)ui.results.Find("Panel");
        panel.sizeDelta = new Vector2(540, ui.game.hasKitchen ? 276 : 398);
        ui.dayProgressSummary = Layout.Label(panel, "Day Progress", "영업 진척도  0 / 7일", 34, 13, 472, 24, 16, Cream, TextAnchor.MiddleLeft, true);
        ui.dayMarkers = new Image[cards];
        for (int index = 0; index < cards; index++)
        {
            int day = index + 1;
            float x = 34 + index * 68;
            var tile = Layout.Top(panel, "Day " + day, x, 43, 62, 34);
            ui.dayMarkers[index] = Layout.Block(tile, new Color32(43, 57, 55, 255));
            Layout.Label(tile, "Number", day + "일", 0, 0, 62, 34, 14, Cream, TextAnchor.MiddleCenter, true);
            if (HungryGuestsJourney.HasReward(day))
                Layout.Label(panel, "Reward Milestone " + day, "능력", x, 79, 62, 18, 11, Gold, TextAnchor.MiddleCenter);
        }

        ui.resultTitle.rectTransform.anchoredPosition = new Vector2(24, -102);
        ui.resultTitle.rectTransform.sizeDelta = new Vector2(492, 47);
        ui.resultCount.rectTransform.anchoredPosition = new Vector2(24, -151);
        int navigationY = ui.game.hasKitchen ? 209 : 276;
        ((RectTransform)panel.Find("Retry")).anchoredPosition = new Vector2(36, -navigationY);
        ((RectTransform)panel.Find("Back to Title")).anchoredPosition = new Vector2(280, -navigationY);
        if (ui.nextStage == null)
            return;
        ((RectTransform)ui.nextStage.transform).anchoredPosition = new Vector2(36, -334);
        ui.nextStage.GetComponentInChildren<Text>(true).text = "2일차 · 조리실";
        var reward = Layout.Top(panel, "Checkpoint Reward", 36, 190, 468, 78);
        ui.rewardPanel = reward.gameObject;
        ui.rewardHeading = Layout.Label(reward, "Reward Heading", "2일차에 가져갈 능력 선택", 0, 0, 468, 24, 14, Gold, TextAnchor.MiddleLeft, true);
        ui.rewardButtons = new Button[2];
        for (int index = 0; index < ui.rewardButtons.Length; index++)
        {
            var row = Layout.Top(reward, "Choose Reward " + index, index * 244, 26, 224, 48);
            var image = Layout.Block(row, new Color32(72, 97, 85, 255));
            image.raycastTarget = true;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Layout.Label(row, "Offer", "", 3, 0, 218, 48, 13, Cream, TextAnchor.MiddleCenter, true);
            UnityEventTools.AddIntPersistentListener(button.onClick, ui.ChooseReward, index);
            ui.rewardButtons[index] = button;
        }
        reward.gameObject.SetActive(false);
    }

    private static void SetUpCooking(HungryGuestsCanvas ui)
    {
        if (ui.cookingOutline == null)
        {
            var key = (RectTransform)ui.hintKey.transform.parent;
            var outline = Layout.Rect(key, "Rounded Cooking Outline", Layout.Center, Layout.Center,
                Vector2.zero, key.sizeDelta + new Vector2(9, 9));
            ui.cookingOutline = outline.gameObject.AddComponent<RoundedCookingOutline>();
            ui.cookingOutline.color = Gold;
            ui.cookingOutline.raycastTarget = false;
            if (ui.cookingRing != null)
                ui.cookingRing.gameObject.SetActive(false);
        }

        var effects = ui.game.effects;
        if (effects.cookingSource != null)
            return;
        effects.cookingSource = effects.gameObject.AddComponent<AudioSource>();
        effects.cookingSource.playOnAwake = false;
        effects.cookingSource.loop = true;
        effects.cookingSource.volume = .52f;
        effects.cookingSounds = new[]
        {
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/kitchen_bake_loop.wav"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/kitchen_simmer_loop.wav")
        };
    }

    private static Transform Point(Transform parent, string name, Vector3 position)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.position = position;
        return point;
    }

    private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
    {
        Shape(parent, name, PrimitiveType.Cube, position, size, material, solid);
    }

    private static void Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size,
        Material material, bool solid = false)
    {
        var objectInLane = GameObject.CreatePrimitive(type);
        objectInLane.name = name;
        objectInLane.transform.SetParent(parent, false);
        objectInLane.transform.position = position;
        objectInLane.transform.localScale = size;
        objectInLane.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid)
            Object.DestroyImmediate(objectInLane.GetComponent<Collider>());
    }

    private static Material Load(string name) { return AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat"); }

    private static Material ColorMaterial(string name, Color color)
    {
        var material = Load(name);
        if (material != null)
            return material;
        material = new Material(Shader.Find("Standard"));
        material.color = color;
        AssetDatabase.CreateAsset(material, Art + name + ".mat");
        return material;
    }
}
