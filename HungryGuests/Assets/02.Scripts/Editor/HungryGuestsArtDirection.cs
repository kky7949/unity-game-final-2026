using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Layout = HungryGuestsCanvasSetup;

// 타이틀 연출, 오프닝, 식당 재질을 기존 씬에 저장해 플레이어 빌드에서도 바로 사용할 수 있게 한다.
internal static partial class HungryGuestsArtDirection
{
    private const string Art = "Assets/03.Art/Restaurant/";
    private const string Surfaces = Art + "Surfaces/";
    private static readonly Color Cream = new Color32(255, 237, 206, 255);
    private static readonly Color Gold = new Color32(245, 178, 101, 255);
    private const string TitleSetName = "Twilight Restaurant";

    [MenuItem("Tools/HungryGuests/Apply Twilight Title and Materials")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        // 기존 재질을 다른 소품도 공유하므로, 변경 대상에는 별도의 재질 에셋을 지정한다.
        var wood = Surface("Dining Oak", "WoodFloor051", new Color32(164, 118, 86, 255), new Vector2(5.6f, 3.8f), .15f, .19f);
        var oakDetail = Surface("Oak Counter Detail", "WoodFloor051", new Color32(186, 123, 81, 255), new Vector2(1.4f, 2.2f), .17f, .22f);
        var stone = Surface("Twilight Pavers", "PavingStones082", new Color32(155, 151, 142, 255), new Vector2(7.5f, 2.2f), .24f, .33f);
        var tiles = Surface("Kitchen Tile Grain", "PavingStones082", new Color32(143, 164, 154, 255), new Vector2(6.5f, 4f), .12f, .17f);
        var plaster = Surface("Dining Plaster", "Plaster001", new Color32(174, 124, 105, 255), new Vector2(5.5f, 2.2f), .21f, .12f);
        var windows = Colour("Twilight Window", new Color32(237, 156, 81, 255), .23f, .70f);
        var scenes = HungryGuestsBuildTools.CampaignScenes;
        for (int day = 1; day < scenes.Length; day++)
        {
            var restaurant = EditorSceneManager.OpenScene(scenes[day]);
            ApplyRestaurantMaterials(restaurant.GetRootGameObjects(), wood, oakDetail, stone, tiles, plaster, windows);
            var restaurantUi = Object.FindObjectOfType<HungryGuestsCanvas>();
            if (day == 1)
                InstallIntro(restaurantUi);
            if (day == 4)
                RenovateDinnerFacade(restaurantUi.game);
            InstallDayGuide(restaurantUi, day);
            EditorSceneManager.MarkSceneDirty(restaurant);
            if (!EditorSceneManager.SaveScene(restaurant))
                throw new IOException("Could not save restaurant art in " + restaurant.path);
        }

        var titleScene = EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        var title = Object.FindObjectOfType<HungryGuestsTitle>();
        var face = AssetDatabase.LoadAssetAtPath<Font>(Art + "Jua-Regular.ttf");
        if (face == null)
            throw new IOException("Jua must be imported before applying the title.");
        BuildTitleSet(Object.FindObjectOfType<Camera>(), stone, oakDetail, plaster, windows, face);
        BuildMenu(title, face);
        EditorSceneManager.MarkSceneDirty(titleScene);
        if (!EditorSceneManager.SaveScene(titleScene))
            throw new IOException("Could not save the twilight title scene.");
        AssetDatabase.SaveAssets();
        Debug.Log("Saved twilight title, opening shots, and material updates in the original restaurant scenes.");
    }

    private static void ApplyRestaurantMaterials(GameObject[] roots, Material wood, Material detail, Material stone,
        Material tiles, Material plaster, Material windows)
    {
        foreach (var root in roots)
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                switch (renderer.name)
                {
                    case "Floor":
                    case "Dining Wing Floor":
                        renderer.sharedMaterial = wood;
                        break;
                    case "Sidewalk":
                    case "Outdoor Floor":
                    case "Entry Landing":
                        renderer.sharedMaterial = stone;
                        break;
                    case "Kitchen Floor":
                    case "Wash Room Floor":
                        renderer.sharedMaterial = tiles;
                        break;
                    case "Back wall":
                    case "Front Wall":
                    case "Wing Front":
                        renderer.sharedMaterial = plaster;
                        break;
                    case "Shelf Worktop":
                    case "Plate Landing":
                    case "Chopping Board":
                    case "Pass Ledge":
                    case "Bench Seat":
                    case "Remaining tabletop":
                    case "Tabletop past the bite":
                        renderer.sharedMaterial = detail;
                        break;
                    case "Lit Window":
                    case "Door Window":
                        if (renderer.sharedMaterial == null || renderer.sharedMaterial.name != "Dinner Window Glass")
                            renderer.sharedMaterial = windows;
                        break;
                }
            }
    }

    private static void InstallIntro(HungryGuestsCanvas ui)
    {
        var root = (RectTransform)ui.transform;
        var layer = (RectTransform)root.Find("Opening Film");
        if (layer == null)
        {
            layer = Layout.Stretch(root, "Opening Film");
            AddLetterbox(layer, "Top Bar", 1f);
            AddLetterbox(layer, "Bottom Bar", 0f);
            var skip = Layout.Label(layer, "Skip", "Enter / Esc  ·  건너뛰기", 0, 0, 238, 28, 15, Cream, TextAnchor.MiddleRight);
            var rect = skip.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-25f, 9f);
            Layout.Block(Layout.Stretch(layer, "Opening Fade"), Color.black).raycastTarget = true;
        }
        var intro = ui.game.GetComponent<HungryGuestsOpeningIntro>();
        if (intro == null)
            intro = ui.game.gameObject.AddComponent<HungryGuestsOpeningIntro>();
        var serialized = new SerializedObject(intro);
        Bind(serialized, "sceneCamera", ui.game.gameCamera.GetComponent<HungryGuestsCamera>());
        Bind(serialized, "letterbox", layer);
        Bind(serialized, "fade", layer.Find("Opening Fade").GetComponent<Image>());
        serialized.ApplyModifiedProperties();
        layer.SetAsLastSibling();
        layer.gameObject.SetActive(false);
    }

    private static void AddLetterbox(RectTransform layer, string name, float edge)
    {
        var bar = Layout.Rect(layer, name, new Vector2(0f, edge), new Vector2(0f, edge), Vector2.zero, new Vector2(0f, 44f));
        bar.anchorMax = new Vector2(1f, edge);
        Layout.Block(bar, new Color32(6, 10, 12, 255));
    }

    private static void BuildMenu(HungryGuestsTitle title, Font typeface)
    {
        var root = (RectTransform)title.transform;
        var page = (RectTransform)root.Find("Title");
        var panel = (RectTransform)page.Find("Panel");
        foreach (var item in new[] { root.Find("Twilight Scrim"), panel.Find("Sign Lines"), root.Find("Title Transition") })
            if (item != null)
                Object.DestroyImmediate(item.gameObject);
        // 기존 버튼을 다시 꾸며 클릭 이벤트와 플레이 검증에서 사용하는 계층 경로를 유지한다.
        foreach (Image image in page.GetComponentsInChildren<Image>(true))
            if (image.transform.parent == page || image.transform == page)
                image.enabled = false;
        foreach (Transform child in panel)
            if (child.name != "Start Service" && child.name != "Controls Button" && child.name != "Settings" && child.name != "Quit")
                child.gameObject.SetActive(false);

        var scrim = Layout.Stretch(root, "Twilight Scrim").gameObject.AddComponent<RawImage>();
        scrim.texture = MenuScrim();
        scrim.raycastTarget = false;
        scrim.transform.SetAsFirstSibling();
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        panel.pivot = new Vector2(0f, .5f);
        panel.anchoredPosition = new Vector2(-408f, 2f);
        panel.sizeDelta = new Vector2(352f, 418f);

        var sign = Layout.Top(panel, "Sign Lines", 0, 0, 352, 173);
        var first = Layout.Label(sign, "First Line", "손님이", 0, 32, 345, 64, 61, Cream, TextAnchor.MiddleLeft);
        var second = Layout.Label(sign, "Second Line", "식탁을 먹어요", 0, 96, 352, 69, 61, Cream, TextAnchor.MiddleLeft);
        first.font = second.font = typeface;
        first.verticalOverflow = second.verticalOverflow = VerticalWrapMode.Overflow;
        first.horizontalOverflow = second.horizontalOverflow = HorizontalWrapMode.Overflow;
        AddTextShadow(first);
        AddTextShadow(second);

        var start = StyleAction(panel, "Start Service", "영업 시작", 209f, true);
        var controls = StyleAction(panel, "Controls Button", "조작법", 258f, false);
        var settings = StyleAction(panel, "Settings", "설정", 303f, false);
        var quitRect = (RectTransform)panel.Find("Quit");
        if (quitRect == null)
        {
            quitRect = Layout.Top(panel, "Quit", 0, 0, 1, 1);
            var button = quitRect.gameObject.AddComponent<Button>();
            button.targetGraphic = Layout.Block(quitRect, Cream);
            Layout.Label(quitRect, "Label", "종료", 0, 0, 1, 1, 18, Cream, TextAnchor.MiddleLeft);
            UnityEventTools.AddPersistentListener(button.onClick, title.Quit);
        }
        var quit = StyleAction(panel, "Quit", "종료", 348f, false);

        var group = page.GetComponent<CanvasGroup>();
        if (group == null)
            group = page.gameObject.AddComponent<CanvasGroup>();
        var fade = Layout.Block(Layout.Stretch(root, "Title Transition"), Color.clear);
        fade.raycastTarget = true;
        fade.gameObject.SetActive(false);
        var serialized = new SerializedObject(title);
        Bind(serialized, "displayFont", typeface);
        BindArray(serialized, "displayLines", new Object[] { first, second });
        BindArray(serialized, "menuActions", new Object[] { start, controls, settings, quit });
        Bind(serialized, "menuGroup", group);
        Bind(serialized, "sceneFade", fade);
        serialized.ApplyModifiedProperties();
    }

    private static Button StyleAction(RectTransform panel, string name, string caption, float top, bool primary)
    {
        var rect = (RectTransform)panel.Find(name);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(0f, -top);
        rect.sizeDelta = new Vector2(202f, 41f);
        var button = rect.GetComponent<Button>();
        var background = (Image)button.targetGraphic;
        background.enabled = true;
        background.sprite = null;
        background.type = Image.Type.Simple;
        background.color = Color.white;
        background.raycastTarget = true;
        var colors = button.colors;
        colors.normalColor = primary ? new Color32(110, 65, 44, 211) : new Color32(24, 32, 35, 12);
        colors.highlightedColor = new Color32(113, 79, 52, 224);
        colors.pressedColor = new Color32(76, 49, 36, 242);
        colors.disabledColor = new Color32(36, 34, 34, 48);
        colors.fadeDuration = .13f;
        button.colors = colors;
        background.canvasRenderer.SetColor(colors.normalColor);
        var label = rect.GetComponentInChildren<Text>(true);
        label.text = caption;
        label.color = primary ? Cream : (Color)new Color32(224, 211, 191, 255);
        label.fontStyle = primary ? FontStyle.Bold : FontStyle.Normal;
        label.fontSize = primary ? 20 : 18;
        label.alignment = TextAnchor.MiddleLeft;
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(0, 1);
        label.rectTransform.anchoredPosition = new Vector2(19f, 0f);
        label.rectTransform.sizeDelta = new Vector2(168f, 41f);
        if (primary && rect.Find("Brass Edge") == null)
            Layout.Block(Layout.Top(rect, "Brass Edge", 0f, 1f, 2f, 39f), Gold);
        return button;
    }

    private static void AddTextShadow(Text label)
    {
        var shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(0f, -1.5f);
        shadow.effectColor = new Color32(4, 10, 15, 185);
    }

    private static Texture2D MenuScrim()
    {
        string path = Art + "Twilight Scrim.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;
        const int width = 384;
        const int height = 128;
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float side = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.28f, .68f, x / (float)(width - 1)));
                float vignette = Mathf.Pow(Mathf.Abs(y * 2f / (height - 1) - 1f), 2.5f);
                image.SetPixel(x, y, new Color(.025f, .057f, .073f, Mathf.Clamp01(side * .88f + vignette * .28f + .03f)));
            }
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.DestroyImmediate(image);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material Surface(string name, string source, Color tint, Vector2 scale, float bump, float gloss)
    {
        var material = Colour(name, tint, gloss);
        string colorPath = Surfaces + source + "_1K-JPG_Color.jpg";
        string normalPath = Surfaces + source + "_1K-JPG_NormalGL.jpg";
        var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (importer == null || AssetImporter.GetAtPath(colorPath) == null)
            throw new IOException("Missing texture maps for " + source);
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath);
        material.mainTextureScale = scale;
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.SetFloat("_BumpScale", bump);
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Colour(string name, Color tint, float gloss = .12f, float emission = 0f)
    {
        string path = Art + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = tint;
        material.SetFloat("_Glossiness", gloss);
        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", tint * emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Bind(SerializedObject host, string property, Object item)
    {
        host.FindProperty(property).objectReferenceValue = item;
    }

    private static void BindArray(SerializedObject host, string property, Object[] items)
    {
        var array = host.FindProperty(property);
        array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }
}
