using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Layout = HungryGuestsCanvasSetup;

// 마감 연출과 캠페인 씬의 날짜별 손님, 보상, 설정 UI 및 오디오 참조를 구성한다.
internal static class HungryGuestsClosingCinematics
{
    private const string Audio = "Assets/04.Audio/";
    private static readonly Color Ink = new Color32(25, 39, 34, 255);
    private static readonly Color Moss = new Color32(53, 86, 69, 255);
    private static readonly Color Paper = new Color32(249, 235, 195, 255);
    private static readonly Color Brass = new Color32(235, 190, 111, 255);
    private static Sprite rounded;

    [MenuItem("Tools/HungryGuests/Apply Campaign and Audio Settings")]
    public static void ApplyCampaign()
    {
        ApplyCampaignFrom(1);
    }

    [MenuItem("Tools/HungryGuests/Apply Day 3–7 Expansion")]
    public static void ApplyExtendedCampaign()
    {
        ApplyCampaignFrom(3);
    }

    [MenuItem("Tools/HungryGuests/Apply Furniture and Late Shifts")]
    public static void ApplyFurnitureAndLateShifts()
    {
        ApplyCampaignFrom(1, false);
    }

    private static void ApplyCampaignFrom(int firstDay, bool updateTitle = true)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/03.Art/Restaurant/Rounded Keycap.png");
        var scenes = HungryGuestsBuildTools.CampaignScenes;
        for (int day = firstDay; day <= HungryGuestsJourney.PlayableDays; day++)
        {
            // 새 날짜는 필요한 주방 구성이 있는 씬에서 시작하고 기존 씬은 이어서 편집한다.
            if (day >= 3 && !File.Exists(scenes[day]))
            {
                string template = day >= 5 ? scenes[day - 1] : HungryGuestsBuildTools.KitchenPath;
                if (!AssetDatabase.CopyAsset(template, scenes[day]))
                    throw new IOException("Could not create " + scenes[day]);
            }
            var scene = EditorSceneManager.OpenScene(scenes[day]);
            var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
            if (ui.screenFade == null)
                SetUpClosing(ui);
            ConfigureShift(ui, day);
            ConfigureRoute(ui);
            if (HungryGuestsJourney.HasReward(day) && (ui.rewardButtons == null || ui.rewardButtons.Length != HungryGuestsJourney.OfferCount ||
                ui.cardDock == null))
                MakeCards(ui);
            UpgradeGameSettings(ui);
            UpgradeAlbum(ui);
            BindSoundscape(ui.gameObject);
            HungryGuestsRestaurantExpansion.Apply(ui, day);
            if (day >= 3)
                HungryGuestsRecipeStations.Apply(ui, day);
            HungryGuestsFurnitureAuthoring.Apply(ui);
            HungryGuestsArtDirection.InstallDayGuide(ui, day);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save " + scenes[day]);
            // 가구와 통로 배치를 저장한 뒤 NavMesh를 굽고, 해당 결과까지 저장한 씬에서 동선을 확인한다.
            UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the baked NavMesh for " + scenes[day]);
            HungryGuestsRestaurantExpansion.CheckNavigation(ui.game);
        }

        var title = EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        if (firstDay == 1 && updateTitle)
        {
            var titleCanvas = Object.FindObjectOfType<Canvas>();
            UpgradeTitleSettings(titleCanvas.GetComponent<HungryGuestsTitle>().options);
            PolishTitleButtons(titleCanvas);
            BindSoundscape(titleCanvas.gameObject);
            EditorSceneManager.MarkSceneDirty(title);
            if (!EditorSceneManager.SaveScene(title))
                throw new IOException("Could not save the title settings.");
        }
        var buildScenes = new EditorBuildSettingsScene[scenes.Length];
        for (int index = 0; index < scenes.Length; index++)
            buildScenes[index] = new EditorBuildSettingsScene(scenes[index], true);
        EditorBuildSettings.scenes = buildScenes;
        AssetDatabase.SaveAssets();
        Debug.Log("Saved the seven playable days and registered every scene in Build Settings.");
    }

    private static void ConfigureShift(HungryGuestsCanvas ui, int day)
    {
        var game = ui.game;
        game.serviceDay = day;
        game.shiftSeconds = new[] { 60f, 180f, 240f, 280f, 350f, 430f, 520f }[day - 1];
        game.queuePatienceSeconds = new[] { 30f, 34f, 33f, 33f, 38f, 42f, 42f }[day - 1];
        game.arrivalInterval = new[] { 5f, 8.5f, 6.1f, 5.8f, 6.6f, 6.6f, 6.3f }[day - 1];
        if (day == 1)
            return;

        var guests = new List<RestaurantGuest>(game.guests);
        var labels = new List<Text>(ui.guestLabels);
        int scheduledGuests = RestaurantShiftRules.GuestCount(day);
        // 손님과 HUD 상태 표시의 인덱스를 맞춘다. 정원을 넘은 오브젝트는 이후 편집에 쓸 수 있도록 비활성화한다.
        for (int index = guests.Count - 1; index >= scheduledGuests; index--)
        {
            guests[index].gameObject.SetActive(false);
            labels[index].transform.parent.gameObject.SetActive(false);
            guests.RemoveAt(index);
            labels.RemoveAt(index);
        }
        while (guests.Count < scheduledGuests)
        {
            int modelIndex = day >= 5 ? 0 : guests.Count % 2;
            var original = guests[modelIndex];
            var clone = Object.Instantiate(original.gameObject);
            clone.transform.SetParent(original.transform.parent, true);
            clone.name = "Day " + day + " Visitor " + (guests.Count + 1);
            var visitor = clone.GetComponent<RestaurantGuest>();
            visitor.guestName = modelIndex == 0 ? "저녁 버섯" : "단골 해골";
            if (day >= 5)
                HungryGuestsRestaurantExpansion.StyleLateVisitor(visitor, guests.Count - 8);
            guests.Add(visitor);
            var source = labels[modelIndex].transform.parent.gameObject;
            var tag = Object.Instantiate(source);
            var rect = (RectTransform)tag.transform;
            rect.SetParent(ui.hud, false);
            rect.anchoredPosition = ((RectTransform)source.transform).anchoredPosition;
            tag.name = "Guest Status " + guests.Count;
            labels.Add(tag.GetComponentInChildren<Text>(true));
        }
        game.guests = guests.ToArray();
        ui.guestLabels = labels.ToArray();
        foreach (var light in Object.FindObjectsOfType<Light>())
            if (light.type == LightType.Directional)
            {
                light.color = day == 4 ? new Color32(255, 198, 152, 255) : new Color32(255, 236, 197, 255);
                light.intensity = day == 4 ? .89f : 1.04f;
            }
    }

    private static void ConfigureRoute(HungryGuestsCanvas ui)
    {
        var track = (RectTransform)ui.dayMarkers[0].transform.parent;
        for (int index = track.childCount - 1; index >= 0; index--)
        {
            var child = track.GetChild(index);
            if (child.name.StartsWith("Route ", System.StringComparison.Ordinal) ||
                child.name.StartsWith("Reward Milestone ", System.StringComparison.Ordinal))
                Object.DestroyImmediate(child.gameObject);
        }
        int count = HungryGuestsJourney.TotalDays;
        for (int index = count; index < ui.dayMarkers.Length; index++)
            Object.DestroyImmediate(ui.dayMarkers[index].gameObject);
        System.Array.Resize(ref ui.dayMarkers, count);
        const float step = 69f;
        for (int index = 0; index < count; index++)
        {
            float x = 44 + index * step;
            float y = index % 2 == 0 ? 69f : 76f;
            if (ui.dayMarkers[index] == null)
            {
                var marker = Layout.Top(track, "Day " + (index + 1), x, y, 36, 29);
                ui.dayMarkers[index] = Tint(marker, Moss);
                Layout.Label(marker, "Number", (index + 1) + "일", 0, 0, 36, 29, 15, Paper, TextAnchor.MiddleCenter, true);
            }
            var number = ui.dayMarkers[index].GetComponentInChildren<Text>(true);
            if (number != null)
                number.text = (index + 1) + "일";
            ui.dayMarkers[index].rectTransform.anchoredPosition = new Vector2(x, -y);
            if (HungryGuestsJourney.HasReward(index + 1))
                Layout.Label(track, "Reward Milestone " + (index + 1), "◆", x - 4, 102, 44, 21, 14, Brass, TextAnchor.MiddleCenter);
            if (index == 0)
                continue;
            float slope = index % 2 == 0 ? -7f : 7f;
            var link = Layout.Rect(track, "Route " + index, new Vector2(0, 1), Layout.Center,
                new Vector2(x + 18 - step * .5f, -y - 14.5f + slope * .5f), new Vector2(step, 2));
            link.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(slope, step) * Mathf.Rad2Deg);
            Layout.Block(link, new Color32(116, 136, 115, 255));
            link.SetAsFirstSibling();
        }
    }

    private static void UpgradeGameSettings(HungryGuestsCanvas ui)
    {
        var summary = (RectTransform)ui.results.Find("Panel");
        if (ui.defeatAction == null)
        {
            summary.sizeDelta = new Vector2(540, 216);
            ui.defeatAction = ButtonAt(summary, "Defeat Action", "", 146, 143, 248, 44, Brass, ui.ResolveDefeat);
            ui.defeatActionLabel = ui.defeatAction.GetComponentInChildren<Text>();
            ui.defeatAction.gameObject.SetActive(false);
        }
        if (ui.musicVolume != null)
            return;
        var panel = (RectTransform)ui.settingsOverlay.transform.Find("Panel");
        panel.sizeDelta += new Vector2(0, 36);
        foreach (RectTransform child in panel)
            if (child.anchoredPosition.y <= -75)
                child.anchoredPosition += Vector2.down * 36;
        panel.Find("Volume").GetComponent<Text>().text = "효과음";
        Layout.Label(panel, "Music Label", "배경음", 36, 78, 104, 33, 16, Paper, TextAnchor.MiddleLeft, true);
        ui.musicVolumeValue = Layout.Label(panel, "Music Value", "", 350, 78, 59, 33, 15, Brass, TextAnchor.MiddleRight, true);
        ui.musicVolume = MakeSlider(panel, "Music Slider", 147, 82, 194);
    }

    private static void UpgradeTitleSettings(HungryGuestsOptionsMenu options)
    {
        if (options.musicVolumeSlider != null)
            return;
        var panel = (RectTransform)options.settingsPanel.transform.Find("Panel");
        panel.sizeDelta += new Vector2(0, 36);
        foreach (RectTransform child in panel)
            if (child.anchoredPosition.y <= -56)
                child.anchoredPosition += Vector2.down * 36;
        panel.Find("Volume Label").GetComponent<Text>().text = "효과음";
        Layout.Label(panel, "Music Label", "배경음", 30, 58, 125, 30, 16, Paper, TextAnchor.MiddleLeft);
        options.musicVolumeText = Layout.Label(panel, "Music Value", "", 392, 58, 62, 30, 16, Paper, TextAnchor.MiddleRight);
        options.musicVolumeSlider = MakeSlider(panel, "Music Slider", 159, 62, 210);
    }

    private static void UpgradeAlbum(HungryGuestsCanvas ui)
    {
        var panel = (RectTransform)ui.albumOverlay.transform.Find("Panel");
        if (panel.Find("Ability Playing Card") == null)
        {
            Remove(panel, "Collected Card");
            panel.sizeDelta = new Vector2(410, 368);
            var rect = Layout.Top(panel, "Ability Playing Card", 131.5f, 68, 147, 209);
            MakeAlbumCard(rect, out ui.albumName, out ui.albumDescription);
            var close = (RectTransform)panel.Find("Close");
            close.anchoredPosition = new Vector2(35, -303);
            close.sizeDelta = new Vector2(340, 42);
            ((RectTransform)close.Find("Label")).sizeDelta = new Vector2(338, 42);
        }
        if (ui.albumSecondCard == null)
        {
            ui.albumSecondCard = Layout.Top(panel, "Second Ability Playing Card", 210f, 68, 147, 209);
            MakeAlbumCard(ui.albumSecondCard, out ui.albumSecondName, out ui.albumSecondDescription);
            ui.albumSecondCard.gameObject.SetActive(false);
        }
    }

    private static void MakeAlbumCard(RectTransform rect, out Text name, out Text description)
    {
        MakeCardFace(rect, Paper, out name, out description);
        name.color = description.color = Ink;
        rect.Find("New").gameObject.SetActive(false);
        rect.Find("Selected").gameObject.SetActive(false);
    }

    [MenuItem("Tools/HungryGuests/Apply Closing Cinematics and Sound")]
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/03.Art/Restaurant/Rounded Keycap.png");
        var plate = LoadClip("ceramic_plate_recording.mp3");
        var lift = PlateCue(plate, "plate_pickup.wav", .38f, false);
        var bin = PlateCue(plate, "plate_bin.wav", .63f, true);

        foreach (var path in new[] { HungryGuestsBuildTools.RestaurantPath, HungryGuestsBuildTools.KitchenPath, HungryGuestsBuildTools.TitlePath })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var canvas = Object.FindObjectOfType<Canvas>();
            var ui = canvas.GetComponent<HungryGuestsCanvas>();
            var game = ui == null ? null : ui.game;
            if (game != null)
            {
                if (ui.screenFade == null)
                    SetUpClosing(ui);
                DrawSettingsGear(ui.settingsButton);
                game.effects.platePickup = lift;
                game.effects.plateDiscard = bin;
                var door = game.gameCamera.GetComponent<HungryGuestsCamera>().doorSound;
                door.clip = LoadClip("door_bell.wav");
                door.volume = .48f;
            }
            else
                PolishTitleButtons(canvas);
            BindSoundscape(canvas.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save " + path);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Saved cinematic closing, card album, settings and restaurant audio in the three game scenes.");
    }

    private static void SetUpClosing(HungryGuestsCanvas ui)
    {
        var root = (RectTransform)ui.transform;
        var summary = (RectTransform)ui.results.Find("Panel");
        summary.sizeDelta = new Vector2(540f, 174f);
        Remove(summary, "Retry");
        Remove(summary, "Back to Title");
        ((RectTransform)ui.nextStage.transform).anchoredPosition = new Vector2(36f, -106f);
        ui.nextStage.gameObject.SetActive(ui.game.hasKitchen);
        ui.routeContinue.gameObject.SetActive(false);
        if (!ui.game.hasKitchen)
            MakeCards(ui);

        ui.settingsButton = ButtonAt(root, "Settings Gear", "", 152, 16, 39, 31, Moss, ui.OpenGameSettings);
        ui.albumButton = ButtonAt(root, "Card Album", "▣  카드집", 200, 16, 92, 31, Moss, ui.OpenAlbum);
        ui.albumButton.GetComponentInChildren<Text>().fontSize = 14;

        var settings = MakeOverlay(root, "Game Settings", "설정", out ui.settingsOverlay);
        Layout.Label(settings, "Volume", "전체 음량", 36, 78, 104, 33, 16, Paper, TextAnchor.MiddleLeft, true);
        ui.settingsVolumeValue = Layout.Label(settings, "Volume Value", "", 350, 78, 59, 33, 15, Brass, TextAnchor.MiddleRight, true);
        ui.settingsVolume = MakeSlider(settings);
        ui.settingsRetry = ButtonAt(settings, "Retry", "다시 하기", 36, 142, 174, 44, Moss, ui.StartService);
        ButtonAt(settings, "Back to Title", "타이틀로", 238, 142, 174, 44, Moss, ui.ReturnToTitle);
        ButtonAt(settings, "Close", "닫기", 36, 205, 376, 43, Brass, ui.CloseOverlay);
        ui.settingsOverlay.SetActive(false);

        var album = MakeOverlay(root, "Album Overlay", "카드집", out ui.albumOverlay);
        var card = Layout.Top(album, "Collected Card", 39, 68, 368, 126);
        Tint(card, Paper);
        ui.albumName = Layout.Label(card, "Name", "", 15, 14, 338, 42, 22, Ink, TextAnchor.MiddleCenter, true);
        ui.albumDescription = Layout.Label(card, "Description", "", 15, 53, 338, 60, 15, Ink, TextAnchor.MiddleCenter);
        ButtonAt(album, "Close", "닫기", 39, 208, 368, 42, Brass, ui.CloseOverlay);
        ui.albumOverlay.SetActive(false);

        ui.screenFade = Layout.Block(Layout.Stretch(root, "Day Fade"), Color.clear);
        ui.screenFade.enabled = false;
    }

    private static void MakeCards(HungryGuestsCanvas ui)
    {
        if (ui.rewardPanel == null)
        {
            var panel = Layout.Rect(ui.results, "Reward Cards", Layout.Center, Layout.Center, Vector2.zero, new Vector2(770, 414));
            Tint(panel, Ink);
            ui.rewardPanel = panel.gameObject;
        }
        var old = (RectTransform)ui.rewardPanel.transform;
        old.sizeDelta = new Vector2(770, 414);
        for (int index = old.childCount - 1; index >= 0; index--)
            Object.DestroyImmediate(old.GetChild(index).gameObject);
        ui.rewardContinue = null;
        Layout.Label(old, "Closing Title", "1일차 마감 완료", 50, 29, 493, 51, 33, Paper, TextAnchor.MiddleLeft, true);
        ui.rewardHeading = Layout.Label(old, "Instructions", "", 53, 85, 516, 29, 16, Paper, TextAnchor.MiddleLeft);
        ui.cardDock = Layout.Top(old, "Collection Slot", 576, 29, 142, 71);
        Tint(ui.cardDock, Moss);
        Layout.Label(ui.cardDock, "Slot Name", "▣  카드집", 6, 6, 130, 22, 14, Brass, TextAnchor.MiddleCenter, true);
        ui.dockLabel = Layout.Label(ui.cardDock, "Stored Perk", "", 6, 30, 130, 32, 14, Paper, TextAnchor.MiddleCenter, true);
        ui.rewardButtons = new Button[HungryGuestsJourney.OfferCount];
        for (int index = 0; index < ui.rewardButtons.Length; index++)
        {
            var rect = Layout.Rect(old, "Choose Reward " + index, new Vector2(0f, 1f), Layout.Center,
                new Vector2(184 + index * 199, index == 1 ? -245 : -255), new Vector2(147, 209));
            rect.localRotation = Quaternion.Euler(0f, 0f, (1 - index) * 6f);
            rect.gameObject.AddComponent<CanvasGroup>();
            Text name, details;
            var face = MakeCardFace(rect, Moss, out name, out details);
            face.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, .94f, .80f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            UnityEventTools.AddIntPersistentListener(button.onClick, ui.ChooseReward, index);
            ui.rewardButtons[index] = button;
        }
        old.gameObject.SetActive(false);
    }

    private static Image MakeCardFace(RectTransform rect, Color color, out Text name, out Text details)
    {
        Tint(rect, Brass);
        var face = Tint(Layout.Top(rect, "Card Face", 5, 5, 137, 199), color);
        Layout.Label(rect, "Top Ornament", "♦", 13, 10, 17, 23, 14, Brass, TextAnchor.MiddleLeft);
        Layout.Label(rect, "Bottom Ornament", "♦", 116, 175, 17, 22, 14, Brass, TextAnchor.MiddleRight);
        Layout.Block(Layout.Top(rect, "Divider", 32, 109, 83, 2), Brass);
        name = Layout.Label(rect, "Offer", "", 9, 67, 129, 37, 19, Paper, TextAnchor.MiddleCenter, true);
        details = Layout.Label(rect, "Detail", "", 10, 115, 127, 60, 13, Paper, TextAnchor.MiddleCenter);
        Layout.Label(rect, "New", "NEW", 91, 12, 43, 21, 11, Ink, TextAnchor.MiddleRight, true);
        Layout.Label(rect, "Selected", "✓", 14, 174, 21, 21, 14, Ink, TextAnchor.MiddleLeft, true);
        return face;
    }

    private static RectTransform MakeOverlay(RectTransform root, string name, string caption, out GameObject overlay)
    {
        var layer = Layout.Stretch(root, name);
        var scrim = Layout.Block(layer, new Color32(14, 22, 18, 201));
        scrim.raycastTarget = true;
        var panel = Layout.Rect(layer, "Panel", Layout.Center, Layout.Center, Vector2.zero, new Vector2(448, 273));
        Tint(panel, Ink);
        Layout.Label(panel, "Header", caption, 36, 15, 376, 43, 25, Paper, TextAnchor.MiddleLeft, true);
        overlay = layer.gameObject;
        return panel;
    }

    private static Slider MakeSlider(RectTransform parent, string name = "Volume Slider", float x = 147f, float y = 82f, float width = 194f)
    {
        var track = Layout.Top(parent, name, x, y, width, 22);
        Tint(track, Moss).raycastTarget = true;
        var gripArea = Layout.Stretch(track, "Handle Area");
        gripArea.offsetMin = new Vector2(8f, 0f);
        gripArea.offsetMax = new Vector2(-8f, 0f);
        var grip = Layout.Rect(gripArea, "Handle", Layout.Center, Layout.Center, Vector2.zero, new Vector2(18, 25));
        var handle = Tint(grip, Brass);
        handle.raycastTarget = true;
        var slider = track.gameObject.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.handleRect = grip;
        slider.targetGraphic = handle;
        return slider;
    }

    private static void PolishTitleButtons(Canvas canvas)
    {
        foreach (var button in canvas.GetComponentsInChildren<Button>(true))
        {
            var image = button.targetGraphic as Image;
            if (image == null)
                continue;
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, .94f, .79f);
            colors.pressedColor = new Color(.77f, .75f, .62f);
            button.colors = colors;
        }
    }

    private static void DrawSettingsGear(Button button)
    {
        var rect = (RectTransform)button.transform;
        if (rect.Find("Gear Core") != null)
            return;
        rect.Find("Label").gameObject.SetActive(false);
        for (int index = 0; index < 8; index++)
        {
            float angle = index * 45f;
            Vector2 radial = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var tooth = Layout.Rect(rect, "Gear Tooth " + index, Layout.Center, Layout.Center, radial * 8.6f, new Vector2(5f, 4f));
            tooth.localRotation = Quaternion.Euler(0f, 0f, angle);
            Layout.Block(tooth, Paper);
        }
        var core = Layout.Rect(rect, "Gear Core", Layout.Center, Layout.Center, Vector2.zero, new Vector2(16.5f, 16.5f));
        Tint(core, Paper).type = Image.Type.Simple;
        var hole = Layout.Rect(rect, "Gear Hole", Layout.Center, Layout.Center, Vector2.zero, new Vector2(6.5f, 6.5f));
        Tint(hole, Moss).type = Image.Type.Simple;
    }

    private static void BindSoundscape(GameObject canvas)
    {
        var audio = Object.FindObjectOfType<HungryGuestsSoundscape>();
        if (audio == null)
            audio = new GameObject("Restaurant Soundscape").AddComponent<HungryGuestsSoundscape>();
        audio.interfaceRoot = canvas;
        audio.streetMusic = LoadClip("street_evening_bossa.wav");
        audio.diningMusic = LoadClip("dining_jazz.mp3");
        audio.click = LoadClip("confirmation_001.ogg");
        audio.deal = LoadClip("card_deal.wav");
        audio.flip = LoadClip("card_flip.wav");
        var ui = canvas.GetComponent<HungryGuestsCanvas>();
        if (ui != null)
        {
            var game = ui.game;
            game.effects.trashSound = LoadClip("drop_001.ogg");
            if (game.serviceDay == 4)
            {
                System.Array.Resize(ref game.effects.cookingSounds, 3);
                game.effects.cookingSounds[2] = LoadClip("salad_chopping.wav");
            }
            audio.worldEffects = new[] { game.sound, game.effects.audioSource, game.effects.cookingSource,
                game.gameCamera.GetComponent<HungryGuestsCamera>().doorSound };
        }
    }

    private static Button ButtonAt(RectTransform parent, string name, string label,
        float x, float y, float width, float height, Color color, UnityAction click)
    {
        var rect = Layout.Top(parent, name, x, y, width, height);
        var image = Tint(rect, color);
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Layout.Label(rect, "Label", label, 1, 0, width - 2, height, 16, color == Brass ? Ink : Paper, TextAnchor.MiddleCenter, true);
        UnityEventTools.AddPersistentListener(button.onClick, click);
        return button;
    }

    private static Image Tint(RectTransform rect, Color color)
    {
        var image = Layout.Block(rect, color);
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        return image;
    }

    private static void Remove(Transform parent, string child)
    {
        var item = parent.Find(child);
        if (item != null)
            Object.DestroyImmediate(item.gameObject);
    }

    private static AudioClip LoadClip(string file)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + file);
        if (clip == null)
            throw new IOException("Missing audio clip " + file);
        return clip;
    }

    private static AudioClip PlateCue(AudioClip source, string filename, float seconds, bool heavy)
    {
        if (File.Exists(Audio + filename))
            return LoadClip(filename);
        float[] samples = new float[source.samples * source.channels];
        if (!source.GetData(samples, 0))
            throw new IOException("Could not read the ceramic plate recording.");
        int slice = Mathf.RoundToInt(source.frequency * seconds);
        int window = source.frequency / 30;
        int hit = 0;
        float strongest = 0f;
        // 같은 녹음의 서로 다른 구간에서 가볍게 집는 소리와 내려놓는 소리를 추출한다.
        int start = heavy ? source.samples / 2 : 0;
        int end = heavy ? source.samples - slice : source.samples / 2;
        for (int frame = start; frame + window < end; frame += window)
        {
            float energy = 0f;
            for (int i = 0; i < window; i++)
            {
                float sample = samples[(frame + i) * source.channels];
                energy += sample * sample;
            }
            if (energy <= strongest)
                continue;
            strongest = energy;
            hit = frame;
        }
        start = Mathf.Clamp(hit - source.frequency / 45, 0, source.samples - slice);
        float peak = 0f;
        for (int frame = 0; frame < slice; frame++)
            peak = Mathf.Max(peak, Mathf.Abs(samples[(start + frame) * source.channels]));
        using (var file = new BinaryWriter(File.Create(Audio + filename)))
        {
            file.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            file.Write(36 + slice * 2);
            file.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            file.Write(16);
            file.Write((short)1);
            file.Write((short)1);
            file.Write(source.frequency);
            file.Write(source.frequency * 2);
            file.Write((short)2);
            file.Write((short)16);
            file.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            file.Write(slice * 2);
            for (int frame = 0; frame < slice; frame++)
            {
                float fade = Mathf.Min(1f, frame / (source.frequency * .008f), (slice - frame - 1) / (source.frequency * .06f));
                float sample = samples[(start + frame) * source.channels] * fade * .72f / Mathf.Max(.001f, peak);
                file.Write((short)Mathf.RoundToInt(sample * short.MaxValue));
            }
        }
        AssetDatabase.ImportAsset(Audio + filename, ImportAssetOptions.ForceSynchronousImport);
        return LoadClip(filename);
    }
}
