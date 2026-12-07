using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Layout = HungryGuestsCanvasSetup;

internal static partial class HungryGuestsArtDirection
{
    private const string GuideArt = Art + "Guides/";

    // 각 날짜의 씬을 직접 촬영하고, 안내 문구 및 버튼 참조와 함께 저장한다.
    [MenuItem("Tools/HungryGuests/Apply Pre-opening Guides")]
    public static void ApplyPreOpeningGuides()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var paths = HungryGuestsBuildTools.CampaignScenes;
        for (int day = 1; day < paths.Length; day++)
        {
            var scene = EditorSceneManager.OpenScene(paths[day]);
            InstallDayGuide(Object.FindObjectOfType<HungryGuestsCanvas>(), day);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the pre-opening guide in " + paths[day]);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        Debug.Log("Saved updated preparation, service, and closing guides in all seven restaurant scenes.");
    }

    internal static void InstallDayGuide(HungryGuestsCanvas ui, int day)
    {
        Directory.CreateDirectory(GuideArt);
        ui.guestMeterRing = GetGuestRing();
        var root = (RectTransform)ui.transform;
        if (ui.guideOverlay != null)
            Object.DestroyImmediate(ui.guideOverlay);
        if (ui.guideButton != null)
            Object.DestroyImmediate(ui.guideButton.gameObject);
        var layer = Layout.Stretch(root, "Day Guide");
        Layout.Block(layer, new Color32(12, 20, 23, 219)).raycastTarget = true;
        var panel = Layout.Rect(layer, "Panel", Layout.Center, Layout.Center, Vector2.zero, new Vector2(850, 474));
        Layout.Block(panel, new Color32(26, 41, 37, 255));
        var rule = new Color32(99, 114, 94, 255);
        Layout.Block(Layout.Top(panel, "Header Rule", 26, 65, 798, 1), rule);
        Layout.Block(Layout.Top(panel, "Footer Rule", 26, 424, 798, 1), rule);
        var brief = HungryGuestsDayGuideContent.ForDay(day);
        Layout.Label(panel, "Heading", day + "일차 · " + brief.Title, 26, 16, 460, 39, 28, Cream, TextAnchor.MiddleLeft, true);
        var tab = new Color32(63, 87, 76, 255);
        ui.guidePreparationTab = GuideButton(panel, "Preparation Tab", "개점 전", 544, 19, 132, 34, tab, ui.ShowPreparationGuide);
        ui.guideServiceTab = GuideButton(panel, "Service Tab", "영업·마감", 690, 19, 134, 34, tab, ui.ShowServiceGuide);
        var game = ui.game;
        var firstPhoto = day == 1 ? CaptureGuide(game, "Day1-Open", new Vector3(-3.8f, 3.7f, -11.2f), new Vector3(.1f, 1.15f, -3.42f), 2.70f, true) :
            day == 2 ? CaptureGuide(game, "Day2-Cook", new Vector3(.0f, 7.6f, 1.3f), new Vector3(0f, .55f, 6.23f), 2.15f, false) :
            day == 3 ? CaptureGuide(game, "Day3-Prep", new Vector3(-2.4f, 6.8f, 1.5f), new Vector3(-1.1f, .45f, 5.25f), 3.30f, false) :
            day == 4 ? CaptureGuide(game, "Day4-Salad", new Vector3(0, 6.8f, 2.40f), new Vector3(0, .55f, 6.10f), 1.92f, false) :
            day == 7 ? CaptureGuide(game, "Day7-Storefront", new Vector3(1.8f, 6.5f, -16.9f), new Vector3(2.3f, 1.3f, -3.46f), 5.7f, true) :
            day == 6 ? CaptureGuide(game, "Day6-PrepWing", new Vector3(0f, 10.3f, 2.4f), new Vector3(.4f, .55f, 6.9f), 3.75f, false) :
            CaptureGuide(game, "Day" + day + "-PrepWing", new Vector3(2.85f, 9.3f, 4.35f), new Vector3(1.0f, .55f, 9.55f), 3.45f, false);
        var secondPhoto = day == 2 ? CaptureGuide(game, "Day2-Wash", new Vector3(-6.0f, 5.5f, 1.90f), new Vector3(-6.3f, .5f, 4.85f), 1.53f, false) :
            day == 4 ? CaptureGuide(game, "Day4-Dining", new Vector3(3.2f, 8.5f, -3.7f), new Vector3(3.0f, .2f, .46f), 3.45f, false) :
            day == 5 ? CaptureGuide(game, "Day5-Shelves", new Vector3(.5f, 8.1f, 1.4f), new Vector3(.6f, .60f, 4.20f), 2.83f, false) :
            day == 6 ? CaptureGuide(game, "Day6-NewTable", new Vector3(7.8f, 8.4f, -5.3f), new Vector3(9.35f, .45f, .38f), 3.8f, false) :
            day == 7 ? CaptureGuide(game, "Day7-Lounge", new Vector3(7.0f, 8.8f, -.3f), new Vector3(9.1f, .5f, 5.36f), 3.45f, false) :
            CaptureGuide(game, "Day" + day + "-Serve", new Vector3(-.15f, 7.7f, -4.0f), new Vector3(0f, .3f, -.06f), 2.85f, false);

        string[] prepLocations =
        {
            "문 왼쪽의 개점 표지판", "왼쪽 오븐과 오른쪽 냄비", "주방 입구 쪽 반죽·육수 준비대",
            "주방 중앙의 샐러드 작업대", "뒤쪽 주방의 버섯 작업대와 불판", "메뉴별로 모아 둔 준비대와 조리대",
            "마지막 출근길에 보이는 식당 정면"
        };
        string[] serviceLocations =
        {
            "주문을 확인하는 두 식탁", "왼쪽 세척 구역의 세척기와 실내 쓰레기통", "첫 접시를 치우는 식탁",
            "오른쪽으로 확장된 세 번째 식탁", "주방 앞쪽에 놓인 두 보관 선반",
            "오른쪽 홀의 네 번째 식탁", "주방과 홀 양쪽에서 들어가는 라운지"
        };
        var bindingLabels = new List<Text>();
        ui.guidePreparationPage = MakeGuidePage(panel, "Preparation Page", firstPhoto, prepLocations[day - 1],
            "가구 배치", "빈손으로 Tab을 누른 채 이동해요. F2 회전 · [{키}] 확정 · Tab 놓기 취소.",
            brief.Preparation, bindingLabels, out ui.guideFirstCaption);
        ui.guideServicePage = MakeGuidePage(panel, "Service Page", secondPhoto, serviceLocations[day - 1],
            "마감 순서", day == 1
                ? "그릇을 실외 통에 비우고 표지판을 CLOSED로 돌려요. 실내 카운터에서 [{키}]를 눌러 마감해요."
                : "접시와 쓰레기를 치우고 밖의 표지판을 CLOSED로 돌려요. 실내 카운터에서 [{키}]로 마감해요.",
            brief.Service, bindingLabels, out ui.guideSecondCaption);
        ui.guideServicePage.SetActive(false);
        ui.guideBindingLabels = bindingLabels.ToArray();
        GuideButton(panel, "Continue", "안내 닫기", 681, 433, 143, 32, Gold, ui.CloseOverlay);
        Layout.Label(panel, "Key Tip", "F1 또는 Esc로 닫기   ·   영업 중에도 F1로 확인", 26, 434, 535, 30, 14,
            new Color32(182, 199, 184, 255), TextAnchor.MiddleLeft);
        ui.guideOverlay = layer.gameObject;
        ui.guideOverlay.SetActive(false);
        ui.guideButton = GuideButton(root, "Guide Button", "F1 안내", 300, 16, 75, 29, new Color32(73, 100, 87, 255), ui.OpenDayGuide);
    }

    private static GameObject MakeGuidePage(RectTransform panel, string name, Texture2D photo, string location,
        string noteHeading, string noteText, string[][] rows, List<Text> bindingLabels, out Text firstDetail)
    {
        var page = Layout.Top(panel, name, 0, 76, 850, 343);
        var image = Layout.Top(page, "Photo", 26, 8, 322, 181).gameObject.AddComponent<RawImage>();
        image.texture = photo;
        image.raycastTarget = false;
        Layout.Label(page, "Photo Caption", location, 26, 195, 322, 33, 15, Cream, TextAnchor.MiddleLeft, true);
        var note = Layout.Top(page, "Quick Reference", 26, 238, 322, 102);
        Layout.Block(note, new Color32(39, 55, 48, 255));
        Layout.Label(note, "Heading", noteHeading, 12, 7, 298, 23, 16, Gold, TextAnchor.MiddleLeft, true);
        bindingLabels.Add(Layout.Label(note, "Detail", noteText, 12, 34, 298, 62, 14, Cream, TextAnchor.UpperLeft));

        firstDetail = null;
        for (int index = 0; index < rows.Length; index++)
        {
            var row = Layout.Top(page, "Step " + (index + 1), 366, 8 + 83 * index, 458, 79);
            Layout.Block(row, new Color32(39, 55, 48, 255));
            Layout.Label(row, "Heading", rows[index][0], 13, 6, 432, 23, 17, Gold, TextAnchor.MiddleLeft, true);
            var detail = Layout.Label(row, "Detail", rows[index][1], 13, 31, 432, 46, 15, Cream, TextAnchor.UpperLeft);
            bindingLabels.Add(detail);
            if (index == 0)
                firstDetail = detail;
        }
        return page.gameObject;
    }

    private static Button GuideButton(RectTransform parent, string name, string caption, int x, int y, int width,
        int height, Color color, UnityEngine.Events.UnityAction action)
    {
        var rect = Layout.Top(parent, name, x, y, width, height);
        var background = Layout.Block(rect, color);
        background.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        Color text = name == "Continue" ? (Color)new Color32(46, 37, 26, 255) : Cream;
        Layout.Label(rect, "Label", caption, 0, 0, width, height, 14, text, TextAnchor.MiddleCenter, true);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    private static Sprite GetGuestRing()
    {
        string path = GuideArt + "Guest Ring.png";
        if (!File.Exists(path))
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                    float alpha = Mathf.Clamp01(30f - distance) * Mathf.Clamp01(distance - 22f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // 임시 카메라로 씬을 찍고, 촬영에 필요한 표시 상태와 렌더 텍스처는 finally에서 복원한다.
    private static Texture2D CaptureGuide(HungryGuestsGame game, string name, Vector3 position, Vector3 focus, float size, bool outdoors)
    {
        string path = GuideArt + name + ".jpg";
        var playView = game.gameCamera.GetComponent<HungryGuestsCamera>();
        var camera = new GameObject("Temporary Guide Camera").AddComponent<Camera>();
        var renderers = new Dictionary<Renderer, bool>();
        bool storefront = playView.storefront.activeSelf;
        bool hasOutsideLights = playView.outdoorLighting != null;
        bool outsideLights = hasOutsideLights && playView.outdoorLighting.activeSelf;
        const int width = 576, height = 324;
        var target = new RenderTexture(width, height, 24);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            playView.storefront.SetActive(outdoors);
            if (hasOutsideLights)
                playView.outdoorLighting.SetActive(outdoors);
            foreach (var renderer in playView.outdoorRenderers)
            {
                if (renderer == null || renderers.ContainsKey(renderer))
                    continue;
                renderers.Add(renderer, renderer.enabled);
                renderer.enabled = outdoors;
            }
            if (playView.indoorStationLabels != null)
                foreach (var label in playView.indoorStationLabels)
                {
                    renderers.Add(label, label.enabled);
                    label.enabled = !outdoors;
                }
            // 안내 사진에는 편집 시점에 임의의 위치에 서 있는 캐릭터를 찍지 않는다.
            HideGuideActor(game.playerModel, renderers);
            foreach (var guest in game.guests)
                HideGuideActor(guest.animator.transform, renderers);
            camera.CopyFrom(game.gameCamera);
            camera.enabled = false;
            camera.targetTexture = target;
            camera.orthographicSize = size;
            camera.transform.position = position;
            camera.transform.LookAt(focus);
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToJPG(88));
        }
        finally
        {
            RenderTexture.active = previous;
            foreach (var renderer in renderers)
                renderer.Key.enabled = renderer.Value;
            playView.storefront.SetActive(storefront);
            if (hasOutsideLights)
                playView.outdoorLighting.SetActive(outsideLights);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void HideGuideActor(Transform root, Dictionary<Renderer, bool> renderers)
    {
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderers.ContainsKey(renderer))
                renderers.Add(renderer, renderer.enabled);
            renderer.enabled = false;
        }
    }
}
