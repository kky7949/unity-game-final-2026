using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 첫 식당의 기본 HUD와 결과 UI를 만들고 다른 씬 편집 도구에서 쓰는 UI 생성 함수를 제공한다.
internal static class HungryGuestsCanvasSetup
{
    internal static readonly Vector2 Center = new Vector2(.5f, .5f);
    internal static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    internal static readonly Color Panel = new Color32(22, 34, 35, 248);
    private static readonly Color Border = new Color32(79, 101, 91, 255);
    internal static readonly Color Cream = new Color32(250, 237, 212, 255);
    internal static readonly Color Muted = new Color32(190, 205, 194, 255);
    private static readonly Color Gold = new Color32(255, 204, 112, 255);
    private static readonly Color Teal = new Color32(149, 227, 213, 255);

    [MenuItem("Tools/HungryGuests/Add Canvas to Scene")]
    private static void AddCanvas()
    {
        var scene = SceneManager.GetActiveScene();
        var game = Object.FindObjectOfType<HungryGuestsGame>();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != HungryGuestsBuildTools.RestaurantPath ||
            game == null || game.gameObject.scene != scene)
        {
            Debug.LogWarning("Open HungryGuests.unity in Edit Mode to add its Canvas.");
            return;
        }
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<HungryGuestsCanvas>(true) != null)
            {
                Debug.LogWarning("This scene already has a Hungry Guests Canvas.", root);
                return;
            }
        }

        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Add Hungry Guests Canvas");
        var rootObject = new GameObject("Restaurant UI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(HungryGuestsCanvas));
        rootObject.layer = LayerMask.NameToLayer("UI");
        rootObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = rootObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960f, 540f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var ui = rootObject.GetComponent<HungryGuestsCanvas>();
        ui.game = game;
        var rootRect = (RectTransform)rootObject.transform;
        AddHud(ui, rootRect);
        AddResults(ui, rootRect);
        ui.results.gameObject.SetActive(false);

        Undo.RegisterCreatedObjectUndo(rootObject, "Add Hungry Guests Canvas");
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            events.GetComponent<EventSystem>().sendNavigationEvents = false;
            Undo.RegisterCreatedObjectUndo(events, "Add UI EventSystem");
        }
        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = rootObject;
        Debug.Log("Hungry Guests Canvas added. Save the scene to keep its UI.", rootObject);
    }

    [MenuItem("Tools/HungryGuests/Move Title to Its Own Scene")]
    private static void MoveTitleToOwnScene()
    {
        var restaurant = SceneManager.GetActiveScene();
        var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
        if (EditorApplication.isPlayingOrWillChangePlaymode || restaurant.path != HungryGuestsBuildTools.RestaurantPath ||
            restaurant.isDirty || ui == null || ui.gameObject.scene != restaurant)
        {
            Debug.LogWarning("Open and save HungryGuests.unity in Edit Mode before moving the title.");
            return;
        }

        var original = ui.transform.Find("Title");
        string titlePath = HungryGuestsBuildTools.TitlePath;
        if (original == null || System.IO.File.Exists(titlePath))
        {
            Debug.LogWarning("The title must exist in the restaurant and Title.unity must be available.");
            return;
        }

        var titleScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(titleScene);
        var title = new GameObject("Title UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(HungryGuestsTitle));
        title.layer = ui.gameObject.layer;
        title.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        EditorUtility.CopySerialized(ui.GetComponent<CanvasScaler>(), title.GetComponent<CanvasScaler>());
        var menu = Object.Instantiate(original.gameObject, title.transform, false);
        menu.name = original.name;
        menu.SetActive(true);
        var start = menu.transform.Find("Panel/Start Service").GetComponent<Button>();
        for (int index = start.onClick.GetPersistentEventCount() - 1; index >= 0; index--)
            if (start.onClick.GetPersistentTarget(index) == ui)
                UnityEventTools.RemovePersistentListener(start.onClick, index);
        UnityEventTools.AddPersistentListener(start.onClick, title.GetComponent<HungryGuestsTitle>().StartService);
        var camera = new GameObject("Title Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(43, 70, 66, 255);
        camera.cullingMask = 0;
        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        events.GetComponent<EventSystem>().sendNavigationEvents = false;

        // 별도 타이틀 씬을 먼저 저장해야 원본의 타이틀을 안전하게 제거할 수 있다.
        if (!EditorSceneManager.SaveScene(titleScene, titlePath))
        {
            Debug.LogError("Title scene could not be saved. The restaurant has not been changed.");
            return;
        }

        SceneManager.SetActiveScene(restaurant);
        Undo.DestroyObjectImmediate(original.gameObject);
        ui.hud.gameObject.SetActive(true);
        AddResultNavigation(ui);
        EditorSceneManager.MarkSceneDirty(restaurant);
        if (!EditorSceneManager.SaveScene(restaurant))
        {
            Debug.LogError("Save the updated restaurant scene to complete the title migration.");
            return;
        }
        RegisterScenes();
        EditorSceneManager.OpenScene(titlePath);
        Selection.activeGameObject = GameObject.Find("Title UI");
        Debug.Log("Hungry Guests title and restaurant scenes saved and registered.");
    }

    private static void RegisterScenes()
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(HungryGuestsBuildTools.TitlePath, true));
        scenes.Add(new EditorBuildSettingsScene(HungryGuestsBuildTools.RestaurantPath, true));
        foreach (var scene in EditorBuildSettings.scenes)
            if (scene.path != HungryGuestsBuildTools.TitlePath && scene.path != HungryGuestsBuildTools.RestaurantPath)
                scenes.Add(scene);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void AddHud(HungryGuestsCanvas ui, RectTransform parent)
    {
        ui.hud = Rect(parent, "HUD", Center, Center, Vector2.zero, new Vector2(960, 540));
        var counter = Block(Top(ui.hud, "Service Status", 18, 16, 924, 68), Panel).rectTransform;
        Block(Top(counter, "Accent", 0, 0, 5, 68), Gold);
        Label(counter, "Stage", "1스테이지", 18, 7, 300, 29, 22, Cream, TextAnchor.MiddleLeft, true);
        Label(counter, "Carried Food", "", 18, 37, 350, 22, 15, Muted, TextAnchor.MiddleLeft);
        ui.served = Label(counter, "Orders Served", "서빙  0 / 2", 620, 16, 136, 35, 20, Cream, TextAnchor.MiddleRight, true);
        ui.timer = Label(counter, "Time Left", "60초", 785, 9, 109, 33, 24, Cream, TextAnchor.MiddleRight, true);
        var track = Block(Top(counter, "Timer Track", 786, 49, 108, 5), Border).rectTransform;
        ui.timeFill = Block(Stretch(track, "Fill"), Teal);

        var footer = Block(Top(ui.hud, "Interaction Bar", 18, 482, 924, 42), Panel).rectTransform;
        Label(footer, "Controls", "WASD 이동   ·   E 집기/놓기   ·   R 재시작", 14, 0, 356, 42, 14, Muted, TextAnchor.MiddleLeft);
        Label(footer, "Interaction Prompt", "", 375, 0, 532, 42,
            16, Cream, TextAnchor.MiddleRight);

        ui.guestLabels = new Text[ui.game.guests.Length];
        for (int index = 0; index < ui.guestLabels.Length; index++)
        {
            var tag = Block(Rect(ui.hud, index == 0 ? "Slime Status" : "Skeleton Status", Center, Center,
                new Vector2(index == 0 ? -108 : 105, -68), new Vector2(166, 25)), Panel).rectTransform;
            ui.guestLabels[index] = Label(tag, "Status", index == 0 ? "빵을 기다리는 중" : "수프를 기다리는 중",
                2, 0, 162, 25, 14, Cream, TextAnchor.MiddleCenter);
        }

        var notice = Block(Top(ui.hud, "Notice", 206, 99, 548, 36), Panel).rectTransform;
        Block(Top(notice, "Accent", 0, 0, 4, 36), Gold);
        ui.noticePanel = notice.gameObject;
        ui.notice = Label(notice, "Message", "", 10, 0, 528, 36, 16, Cream, TextAnchor.MiddleCenter, true);
        ui.noticePanel.SetActive(false);
    }

    private static void AddResults(HungryGuestsCanvas ui, RectTransform parent)
    {
        ui.results = FullScreen(parent, "Results");
        var panel = MenuPanel(ui.results, 540, 270);
        ui.resultTitle = Label(panel, "Result Title", "두 손님 모두 만족!", 24, 28, 492, 58, 34, Cream, TextAnchor.MiddleCenter, true);
        ui.resultCount = Label(panel, "Orders Served", "서빙  2 / 2", 24, 94, 492, 38, 20, Muted, TextAnchor.MiddleCenter);
        AddButton(panel, "Retry", "다시 하기", 158, 151, ui.StartService);
        Label(panel, "Controls", "Enter 또는 R로 재시작", 24, 211, 492, 28, 14, Muted, TextAnchor.MiddleCenter);
        AddResultNavigation(ui);
    }

    private static void AddResultNavigation(HungryGuestsCanvas ui)
    {
        var panel = (RectTransform)ui.results.Find("Panel");
        var retry = (RectTransform)panel.Find("Retry");
        retry.anchoredPosition = new Vector2(36, retry.anchoredPosition.y);
        panel.Find("Controls").GetComponent<Text>().text = "Enter / R 다시 하기     Esc 타이틀로";
        AddButton(panel, "Back to Title", "타이틀로", 280, 151, ui.ReturnToTitle);
    }

    private static RectTransform FullScreen(RectTransform parent, string name)
    {
        var screen = Stretch(parent, name);
        Block(Stretch(screen, "Backdrop"), new Color32(13, 23, 23, 170));
        return screen;
    }

    private static RectTransform MenuPanel(RectTransform screen, int width, int height)
    {
        var panel = Block(Rect(screen, "Panel", Center, Center, Vector2.zero, new Vector2(width, height)), Panel).rectTransform;
        Block(Top(panel, "Accent", 0, 0, width, 4), Gold);
        return panel;
    }

    private static void AddButton(RectTransform parent, string name, string caption, int x, int y, UnityAction onClick)
    {
        var rect = Top(parent, name, x, y, 224, 48);
        var background = Block(rect, Gold);
        background.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var colors = button.colors;
        colors.highlightedColor = new Color32(255, 244, 224, 255);
        colors.pressedColor = new Color32(209, 186, 149, 255);
        button.colors = colors;
        UnityEventTools.AddPersistentListener(button.onClick, onClick);
        Label(rect, "Label", caption, 0, 0, 224, 48, 20, Panel, TextAnchor.MiddleCenter, true);
    }

    internal static Text Label(RectTransform parent, string name, string value, float x, float y,
        float width, float height, int size, Color color, TextAnchor alignment, bool bold = false)
    {
        var label = Top(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.text = value;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    internal static Image Block(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal static RectTransform Top(RectTransform parent, string name, float x, float y, float width, float height)
    {
        // 배치 좌표는 왼쪽 위에서 아래로 잰다. RectTransform의 Y 방향에 맞춰 부호를 바꾼다.
        return Rect(parent, name, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
    }

    internal static RectTransform Stretch(RectTransform parent, string name)
    {
        var rect = Rect(parent, name, Vector2.zero, Center, Vector2.zero, Vector2.zero);
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    internal static RectTransform Rect(RectTransform parent, string name, Vector2 anchor, Vector2 pivot,
        Vector2 position, Vector2 size)
    {
        var item = new GameObject(name, typeof(RectTransform));
        item.layer = parent.gameObject.layer;
        var rect = (RectTransform)item.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
