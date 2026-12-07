using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Layout = HungryGuestsCanvasSetup;

// 첫 식당의 HUD와 캐릭터 연출을 다듬고 타이틀의 조작 및 설정 화면을 구성한다.
internal static class HungryGuestsPresentationLayout
{
    private const string Art = "Assets/03.Art/Restaurant/";
    private const string Audio = "Assets/04.Audio/";
    private static readonly Color Ink = new Color32(34, 45, 43, 239);
    private static readonly Color Paper = new Color32(251, 243, 218, 255);
    private static readonly Color Brass = new Color32(232, 190, 112, 255);
    private static readonly Color Chalk = new Color32(225, 233, 202, 255);

    [MenuItem("Tools/HungryGuests/Apply Presentation")]
    internal static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var restaurant = EditorSceneManager.OpenScene(HungryGuestsBuildTools.RestaurantPath);
        var canvas = Object.FindObjectOfType<HungryGuestsCanvas>();
        if (canvas.hintPanel == null)
            SetUpHud(canvas);
        SetUpEffects(canvas.game);
        SetUpPlayer(canvas.game);
        EditorSceneManager.MarkSceneDirty(restaurant);
        if (!EditorSceneManager.SaveScene(restaurant))
            throw new IOException("Could not save the restaurant scene.");

        var titleScene = EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        var title = Object.FindObjectOfType<HungryGuestsTitle>();
        if (title.options == null)
            SetUpOptions(title);
        AddInteractionHintsSetting(title.options);
        var handle = title.options.volumeSlider.handleRect;
        var handleArea = (RectTransform)handle.parent;
        handleArea.offsetMin = new Vector2(8f, 7f);
        handleArea.offsetMax = new Vector2(-8f, -7f);
        handle.sizeDelta = new Vector2(15f, 0f);
        EditorSceneManager.MarkSceneDirty(titleScene);
        if (!EditorSceneManager.SaveScene(titleScene))
            throw new IOException("Could not save the title scene.");
        AssetDatabase.SaveAssets();
        Debug.Log("Saved Hungry Guests presentation in both scenes.");
    }

    private static void SetUpHud(HungryGuestsCanvas ui)
    {
        var status = (RectTransform)ui.timer.transform.parent;
        status.anchorMin = status.anchorMax = status.pivot = Vector2.one;
        status.anchoredPosition = new Vector2(-18, -16);
        status.sizeDelta = new Vector2(160, 35);
        status.GetComponent<Image>().color = Ink;
        status.Find("Accent").gameObject.SetActive(false);
        status.Find("Stage").gameObject.SetActive(false);
        status.Find("Carried Food").gameObject.SetActive(false);
        ui.hud.Find("Interaction Bar").gameObject.SetActive(false);
        Place(ui.served.rectTransform, 10, 0, 81, 29);
        Place(ui.timer.rectTransform, 95, 0, 53, 29);
        Place((RectTransform)ui.timeFill.transform.parent, 99, 28, 48, 2);
        ui.served.fontSize = 13;
        ui.timer.fontSize = 16;
        status.gameObject.SetActive(false);

        var notice = (RectTransform)ui.noticePanel.transform;
        notice.anchorMin = notice.anchorMax = Layout.Center;
        notice.pivot = Layout.Center;
        notice.anchoredPosition = new Vector2(0f, 181f);
        notice.sizeDelta = new Vector2(244, 30);
        notice.GetComponent<Image>().color = Ink;
        notice.Find("Accent").gameObject.SetActive(false);
        Place(ui.notice.rectTransform, 4, 0, 236, 30);
        ui.notice.fontSize = 14;

        foreach (var label in ui.guestLabels)
        {
            var tag = (RectTransform)label.transform.parent;
            tag.sizeDelta = new Vector2(142, 22);
            tag.GetComponent<Image>().color = new Color32(34, 45, 43, 195);
            Place(label.rectTransform, 1, 0, 140, 22);
            label.fontSize = 13;
        }

        ui.hintPanel = Centered(ui.hud, "Tutorial Interaction", 134, 65);
        var glow = Centered(ui.hintPanel, "Object Glow", 100, 72);
        ui.hintGlow = Layout.Block(glow, Color.white);
        ui.hintGlow.sprite = GlowSprite();
        var key = Layout.Top(ui.hintPanel, "Keycap", 29, 5, 39, 25);
        Layout.Block(key, Paper);
        ui.hintKey = Layout.Label(key, "Key", "E", 0, 0, 39, 25, 13, Ink, TextAnchor.MiddleCenter, true);
        var verb = Layout.Top(ui.hintPanel, "Action", 70, 5, 42, 25);
        Layout.Block(verb, Ink);
        ui.hintVerb = Layout.Label(verb, "Label", "집기", 0, 0, 42, 25, 12, Paper, TextAnchor.MiddleCenter, true);
        ui.hintPanel.gameObject.SetActive(false);

        ui.thoughtPanel = Centered(ui.hud, "Player Speech", 154, 29);
        Layout.Block(ui.thoughtPanel, Paper);
        var tail = Layout.Top(ui.thoughtPanel, "Speech Tail", 72, 25, 9, 9);
        Layout.Block(tail, Paper);
        tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
        ui.thoughtLabel = Layout.Label(ui.thoughtPanel, "Line", "", 3, 0, 148, 29, 14, Ink, TextAnchor.MiddleCenter, true);
        ui.thoughtPanel.gameObject.SetActive(false);

        ((RectTransform)ui.results.Find("Panel")).Find("Controls").gameObject.SetActive(false);
    }

    private static Sprite GlowSprite()
    {
        string path = Art + "Interaction Glow.png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
            return sprite;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(x + .5f, y + .5f) / (size / 2f) - Vector2.one;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - point.magnitude), 2.15f) * .85f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void SetUpEffects(HungryGuestsGame game)
    {
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        if (camera.doorSound == null || camera.doorSound.transform == camera.doorHinge)
        {
            if (camera.doorSound != null)
                Object.DestroyImmediate(camera.doorSound);
            var door = camera.doorway.gameObject.AddComponent<AudioSource>();
            door.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "workdoor_open.wav");
            door.playOnAwake = false;
            door.volume = .72f;
            door.spatialBlend = .15f;
            camera.doorSound = door;
        }
        if (game.effects != null)
            return;

        var emitter = new GameObject("Meal and Table Crumbs", typeof(ParticleSystem), typeof(HungryGuestsEffects));
        var particles = emitter.GetComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = .70f;
        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.enabled = false;
        var renderer = emitter.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Material("Crumb Particles", "Particles/Alpha Blended", Color.white);
        game.effects = emitter.GetComponent<HungryGuestsEffects>();
        game.effects.crumbs = particles;
        game.effects.audioSource = game.sound;
        game.effects.eatingSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "meal_crunch.wav");
    }

    private static void SetUpPlayer(HungryGuestsGame game)
    {
        var model = game.playerModel;
        if (model.GetComponent<HungryGuestsPlayerLook>() != null)
            return;

        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;
        var shirt = Material("Waiter Linen", "Standard", new Color32(243, 228, 185, 255));
        var apron = Material("Waiter Moss", "Standard", new Color32(49, 112, 93, 255));
        var skin = Material("Waiter Skin", "Standard", new Color32(224, 159, 101, 255));
        var dark = Material("Waiter Shoes", "Standard", new Color32(51, 39, 39, 255));
        var scarf = Material("Waiter Scarf", "Standard", new Color32(199, 88, 59, 255));

        var look = model.gameObject.AddComponent<HungryGuestsPlayerLook>();
        var body = look.body = Pivot(model, "Waiter Rig", Vector3.zero);
        Shape(body, "Jacket", new Vector3(0f, .79f, 0f), new Vector3(.46f, .50f, .29f), shirt);
        Shape(body, "Apron Front", new Vector3(0f, .69f, .158f), new Vector3(.37f, .39f, .045f), apron);
        Shape(body, "Apron Belt", new Vector3(0f, .67f, 0f), new Vector3(.48f, .07f, .31f), apron);
        Shape(body, "Apron Pocket", new Vector3(.08f, .61f, .187f), new Vector3(.13f, .09f, .015f), shirt);
        Shape(body, "Scarf", new Vector3(0f, 1.05f, .04f), new Vector3(.30f, .08f, .32f), scarf);
        Shape(body, "Head", new Vector3(0f, 1.23f, 0f), new Vector3(.38f, .36f, .34f), skin, PrimitiveType.Sphere);
        Shape(body, "Nose", new Vector3(0f, 1.21f, .168f), new Vector3(.09f, .075f, .09f), skin, PrimitiveType.Sphere);
        Shape(body, "Left Eye", new Vector3(-.077f, 1.268f, .155f), new Vector3(.041f, .051f, .034f), dark);
        Shape(body, "Right Eye", new Vector3(.077f, 1.268f, .155f), new Vector3(.041f, .051f, .034f), dark);
        Shape(body, "Hat", new Vector3(0f, 1.40f, -.018f), new Vector3(.43f, .17f, .42f), apron, PrimitiveType.Sphere);
        Shape(body, "Hat Brim", new Vector3(0f, 1.355f, .085f), new Vector3(.43f, .062f, .40f), apron, PrimitiveType.Sphere);

        look.leftArm = Arm(body, "Left Arm", -.29f, shirt, skin);
        look.rightArm = Arm(body, "Right Arm", .29f, shirt, skin);
        look.leftLeg = Leg(body, "Left Leg", -.118f, apron, dark);
        look.rightLeg = Leg(body, "Right Leg", .118f, apron, dark);
    }

    private static Transform Arm(Transform body, string name, float x, Material shirt, Material skin)
    {
        var arm = Pivot(body, name, new Vector3(x, .99f, 0f));
        Shape(arm, "Sleeve", new Vector3(0f, -.15f, 0f), new Vector3(.15f, .31f, .17f), shirt);
        Shape(arm, "Hand", new Vector3(0f, -.34f, .01f), new Vector3(.13f, .12f, .14f), skin, PrimitiveType.Sphere);
        return arm;
    }

    private static Transform Leg(Transform body, string name, float x, Material trousers, Material shoes)
    {
        var leg = Pivot(body, name, new Vector3(x, .55f, 0f));
        Shape(leg, "Trouser Leg", new Vector3(0f, -.23f, 0f), new Vector3(.17f, .46f, .18f), trousers);
        Shape(leg, "Shoe", new Vector3(0f, -.49f, .05f), new Vector3(.19f, .105f, .29f), shoes);
        return leg;
    }

    private static Transform Pivot(Transform parent, string name, Vector3 local)
    {
        var transform = new GameObject(name).transform;
        transform.SetParent(parent, false);
        transform.localPosition = local;
        return transform;
    }

    private static void Shape(Transform parent, string name, Vector3 point, Vector3 size, Material material,
        PrimitiveType shape = PrimitiveType.Cube)
    {
        var piece = GameObject.CreatePrimitive(shape);
        piece.name = name;
        Object.DestroyImmediate(piece.GetComponent<Collider>());
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = point;
        piece.transform.localScale = size;
        piece.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Material Material(string name, string shader, Color color)
    {
        string path = Art + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find(shader));
            if (material.HasProperty("_Color"))
                material.color = color;
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    private static void SetUpOptions(HungryGuestsTitle title)
    {
        var root = (RectTransform)title.transform;
        var options = title.gameObject.AddComponent<HungryGuestsOptionsMenu>();
        title.options = options;
        var main = (RectTransform)root.Find("Title/Panel");
        options.titlePanel = main.parent.gameObject;
        main.Find("Controls").gameObject.SetActive(false);
        var start = (RectTransform)main.Find("Start Service");
        float footerY = -start.anchoredPosition.y + 59f;
        float menuWidth = main.rect.width;
        main.sizeDelta = new Vector2(menuWidth, Mathf.Max(main.rect.height, footerY + 56f));
        Button(main, "Controls Button", "조작법", menuWidth * .5f - 128f, footerY, 118f, 34f, options.OpenControls);
        Button(main, "Settings", "설정", menuWidth * .5f + 10f, footerY, 118f, 34f, options.OpenSettings);

        var controls = Overlay(root, "Controls Overlay", 275f);
        options.controlsPanel = controls.parent.gameObject;
        Title(controls, "조작법");
        options.controlsText = Layout.Label(controls, "Key Guide", "", 31, 58, 425, 150, 16, Paper, TextAnchor.UpperLeft);
        Button(controls, "Back", "돌아가기", 31, 220, 112, 33, options.Back);
        options.controlsPanel.SetActive(false);

        var settings = Overlay(root, "Settings Overlay", 404f);
        options.settingsPanel = settings.parent.gameObject;
        Title(settings, "설정");
        Layout.Label(settings, "Volume Label", "전체 소리", 30, 58, 125, 30, 16, Paper, TextAnchor.MiddleLeft);
        options.volumeSlider = VolumeSlider(settings);
        options.volumeText = Layout.Label(settings, "Volume Value", "80%", 392, 58, 62, 30, 16, Paper, TextAnchor.MiddleRight);
        Layout.Block(Layout.Top(settings, "Rule", 30, 102, 423, 1), new Color32(136, 151, 118, 180));
        string[] actions = { "위로 이동", "아래로 이동", "왼쪽으로 이동", "오른쪽으로 이동", "집기 · 놓기 · 정리", "다시 시작" };
        options.keyLabels = new Text[actions.Length];
        for (int index = 0; index < actions.Length; index++)
        {
            float y = 115f + index * 34f;
            Layout.Label(settings, "Action " + index, actions[index], 30, y, 280, 28, 15, Paper, TextAnchor.MiddleLeft);
            var button = Button(settings, "Key " + index, "", 344, y, 110, 27);
            UnityEventTools.AddIntPersistentListener(button.onClick, options.ChooseBinding, index);
            options.keyLabels[index] = button.GetComponentInChildren<Text>();
        }
        options.bindingStatus = Layout.Label(settings, "Binding Status", "", 31, 324, 425, 24, 13, Chalk, TextAnchor.MiddleLeft);
        Button(settings, "Back", "돌아가기", 30, 352, 112, 33, options.Back);
        Button(settings, "Reset", "기본 키로 복원", 314, 352, 140, 33, options.ResetBindings);
        options.settingsPanel.SetActive(false);
    }

    private static RectTransform Overlay(RectTransform root, string name, float height)
    {
        var overlay = Layout.Stretch(root, name);
        Layout.Block(overlay, new Color32(20, 33, 32, 226));
        var card = Centered(overlay, "Panel", 484, height);
        Layout.Block(card, Ink);
        Layout.Block(Layout.Top(card, "Top Edge", 30, 16, 29, 2), Brass);
        return card;
    }

    internal static void AddInteractionHintsSetting(HungryGuestsOptionsMenu options)
    {
        if (options.interactionHintsValue != null)
            return;

        var panel = (RectTransform)options.settingsPanel.transform.Find("Panel");
        panel.sizeDelta += new Vector2(0f, 34f);
        foreach (RectTransform row in panel)
            if (row.anchoredPosition.y <= -102f)
                row.anchoredPosition += Vector2.down * 34f;

        Layout.Label(panel, "Interaction Hints Label", "상호작용 안내", 30, 96, 260, 27, 15, Paper, TextAnchor.MiddleLeft);
        var button = Button(panel, "Interaction Hints", "켜짐", 344, 96, 110, 27, options.ToggleInteractionHints);
        options.interactionHintsValue = button.GetComponentInChildren<Text>();
    }

    private static void Title(RectTransform card, string title)
    {
        Layout.Label(card, "Heading", title, 30, 20, 424, 32, 23, Paper, TextAnchor.MiddleLeft, true);
    }

    private static Slider VolumeSlider(RectTransform card)
    {
        var sliderRect = Layout.Top(card, "Volume", 159, 58, 210, 30);
        var track = Layout.Top(sliderRect, "Track", 0, 12, 210, 6);
        Layout.Block(track, new Color32(102, 126, 116, 255));
        var fill = Layout.Block(Layout.Stretch(track, "Fill"), Brass);
        var handleArea = Layout.Stretch(sliderRect, "Handle Area");
        var handle = Layout.Block(Centered(handleArea, "Handle", 15, 0), Paper);
        handle.raycastTarget = true;
        var hitArea = Layout.Block(sliderRect, Color.clear);
        hitArea.raycastTarget = true;
        var slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.handleRect = handle.rectTransform;
        slider.fillRect = fill.rectTransform;
        slider.targetGraphic = handle;
        slider.value = .8f;
        return slider;
    }

    private static Button Button(RectTransform parent, string name, string caption, float x, float y,
        float width, float height, UnityAction click = null)
    {
        var rect = Layout.Top(parent, name, x, y, width, height);
        var image = Layout.Block(rect, new Color32(71, 93, 80, 255));
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color32(218, 232, 199, 255);
        colors.pressedColor = new Color32(160, 179, 151, 255);
        button.colors = colors;
        if (click != null)
            UnityEventTools.AddPersistentListener(button.onClick, click);
        Layout.Label(rect, "Label", caption, 0, 0, width, height, 15, Paper, TextAnchor.MiddleCenter, true);
        return button;
    }

    private static RectTransform Centered(RectTransform parent, string name, float width, float height)
    {
        return Layout.Rect(parent, name, Layout.Center, Layout.Center, Vector2.zero, new Vector2(width, height));
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Layout.TopLeft;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
