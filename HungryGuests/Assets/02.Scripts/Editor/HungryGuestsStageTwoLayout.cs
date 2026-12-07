using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Layout = HungryGuestsCanvasSetup;

// 첫 식당을 템플릿으로 2일차 주방을 설치하고 결과 화면에서 다음 씬으로 이어지게 한다.
internal static class HungryGuestsStageTwoLayout
{
    private const string Art = "Assets/03.Art/Restaurant/";

    [MenuItem("Tools/HungryGuests/Install Stage 2 Kitchen")]
    private static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!File.Exists(HungryGuestsBuildTools.KitchenPath) &&
            !AssetDatabase.CopyAsset(HungryGuestsBuildTools.RestaurantPath, HungryGuestsBuildTools.KitchenPath))
            throw new IOException("Could not make the stage 2 scene from the existing restaurant.");

        var kitchenScene = EditorSceneManager.OpenScene(HungryGuestsBuildTools.KitchenPath);
        var kitchenGame = Object.FindObjectOfType<HungryGuestsGame>();
        if (!kitchenGame.hasKitchen)
        {
            kitchenGame.hasKitchen = true;
            InstallKitchen(kitchenGame);
            AddMushroom(kitchenGame.guests[0]);
            AddKitchenHud(Object.FindObjectOfType<HungryGuestsCanvas>());
            if (!EditorSceneManager.SaveScene(kitchenScene))
                throw new IOException("Could not save the stage 2 kitchen scene.");
        }

        var firstScene = EditorSceneManager.OpenScene(HungryGuestsBuildTools.RestaurantPath);
        var firstCanvas = Object.FindObjectOfType<HungryGuestsCanvas>();
        if (firstCanvas.nextStage == null)
        {
            AddNextStage(firstCanvas);
            if (!EditorSceneManager.SaveScene(firstScene))
                throw new IOException("Could not save stage progression in the first restaurant scene.");
        }

        var titleScene = EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        if (CleanTitle(Object.FindObjectOfType<HungryGuestsTitle>()) && !EditorSceneManager.SaveScene(titleScene))
            throw new IOException("Could not save the simplified title scene.");

        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(scene => scene.path == HungryGuestsBuildTools.KitchenPath && scene.enabled))
        {
            scenes.RemoveAll(scene => scene.path == HungryGuestsBuildTools.KitchenPath);
            scenes.Add(new EditorBuildSettingsScene(HungryGuestsBuildTools.KitchenPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Saved stage 2 kitchen, stage progression and the simplified title.");
    }

    private static void InstallKitchen(HungryGuestsGame game)
    {
        var room = new GameObject("Stage 2 Kitchen").transform;
        var teal = Load("Trim");
        var stone = Colour("Kitchen Stone", new Color32(93, 105, 101, 255));
        var tile = Colour("Kitchen Tile", new Color32(111, 128, 121, 255));
        var brick = Colour("Kitchen Brick", new Color32(152, 70, 52, 255));
        var dark = Colour("Kitchen Iron", new Color32(47, 49, 46, 255));
        var brass = Colour("Kitchen Brass", new Color32(200, 156, 79, 255));

        Block(room, "Kitchen Floor", new Vector3(0, -.13f, 5.75f), new Vector3(10, .26f, 4.5f), stone, true);
        for (int row = 0; row < 4; row++)
            for (int column = 0; column < 9; column++)
                if ((row + column) % 2 == 0)
                    Block(room, "Tile", new Vector3(-4.4f + column * 1.1f, .005f, 4.03f + row * 1.1f),
                        new Vector3(1.08f, .01f, 1.08f), tile);
        foreach (var label in new[] { "Back wall", "Wall panel" })
            GameObject.Find(label).transform.position += Vector3.forward * 4.5f;
        foreach (var name in new[] { "Serving counter", "bread station", "bowl-soup station" })
            GameObject.Find(name).SetActive(false);

        foreach (int side in new[] { -1, 1 })
        {
            Block(room, "Side Wall", new Vector3(side * 4.94f, .56f, 5.75f), new Vector3(.14f, 1.12f, 4.5f), teal, true);
            Block(room, "Pass Partition", new Vector3(side * 3.39f, .39f, 3.49f), new Vector3(3.15f, .78f, .18f), teal, true);
            Block(room, "Pass Ledge", new Vector3(side * 3.39f, .82f, 3.49f), new Vector3(3.24f, .12f, .34f), brass);
        }

        Block(room, "Bread Oven", new Vector3(-2.48f, .47f, 6.70f), new Vector3(2.1f, .94f, 1.4f), brick, true);
        Block(room, "Oven Door", new Vector3(-2.48f, .49f, 5.98f), new Vector3(1.65f, .53f, .11f), dark);
        Block(room, "Oven Handle", new Vector3(-2.48f, .64f, 5.9f), new Vector3(.73f, .07f, .09f), brass);
        Block(room, "Oven Worktop", new Vector3(-2.48f, .97f, 6.66f), new Vector3(2.15f, .10f, 1.6f), dark);
        Block(room, "Oven Flue", new Vector3(-3.16f, 1.50f, 7.13f), new Vector3(.36f, 1f, .4f), brick);
        Block(room, "Soup Counter", new Vector3(2.48f, .46f, 6.70f), new Vector3(2.1f, .92f, 1.4f), teal, true);
        Block(room, "Soup Worktop", new Vector3(2.48f, .97f, 6.66f), new Vector3(2.15f, .10f, 1.6f), dark);
        var pot = Shape(room, "Soup Pot", PrimitiveType.Cylinder, new Vector3(2.48f, 1.29f, 6.98f), new Vector3(.75f, .28f, .75f), dark);
        Shape(room, "Pot Lid", PrimitiveType.Cylinder, pot.position + Vector3.up * .30f, new Vector3(.81f, .035f, .81f), brass);
        Block(room, "Pot Handle", pot.position + Vector3.up * .35f, new Vector3(.32f, .10f, .12f), dark);

        for (int index = 0; index < game.pickupPoints.Length; index++)
        {
            Vector3 handoff = new Vector3(index == 0 ? -2.48f : 2.48f, 1.04f, 6.24f);
            game.pickupPoints[index].position = handoff;
            game.dishes[index].transform.position = handoff;
            game.dishes[index].SetActive(false);
        }
        game.closePoint.position = new Vector3(0, 0, 2.85f);
        game.stageEntry = new GameObject("Next Shift Start").transform;
        game.stageEntry.SetParent(game.outdoorOpeningPoint.parent, false);
        game.stageEntry.position = new Vector3(-.53f, 0f, -5.55f);
        game.gameCamera.transform.position += Vector3.forward * 2.35f;
        game.gameCamera.orthographicSize = 5.45f;
    }

    private static void AddMushroom(RestaurantGuest guest)
    {
        var existing = guest.animator.GetComponentsInChildren<Renderer>(true);
        Bounds shape = existing[0].bounds;
        foreach (var renderer in existing)
            shape.Encapsulate(renderer.bounds);
        var head = guest.animator.transform.Find("Armature/Root/Body/Neck/Head");
        var root = new GameObject("Mushroom Guest").transform;
        root.SetParent(head, false);
        guest.guestName = "버섯";
        guest.alternativeModel = root.gameObject;
        Vector3 basePoint = new Vector3(shape.center.x, shape.min.y, shape.center.z);
        var cream = Colour("Mushroom Cream", new Color32(255, 221, 166, 255));
        var red = Colour("Mushroom Cap", new Color32(221, 83, 67, 255));
        var eyes = Colour("Mushroom Eyes", new Color32(40, 32, 31, 255));
        Shape(root, "Stem", PrimitiveType.Sphere, basePoint + Vector3.up * .32f, new Vector3(.58f, .67f, .57f), cream);
        Shape(root, "Red Cap", PrimitiveType.Sphere, basePoint + Vector3.up * .70f, new Vector3(.96f, .42f, .91f), red);

        Vector3 look = ((head.Find("LeftEye").position + head.Find("RightEye").position) * .5f - head.position);
        look.y = 0;
        look.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, look);
        foreach (float side in new[] { -.12f, .12f })
        {
            Shape(root, "Eye", PrimitiveType.Sphere, basePoint + Vector3.up * .39f + look * .255f + right * side,
                new Vector3(.085f, .11f, .065f), eyes);
            Shape(root, "Cap Spot", PrimitiveType.Sphere, basePoint + Vector3.up * .82f + look * .24f + right * (side * 1.6f),
                new Vector3(.15f, .075f, .13f), cream);
        }
        foreach (var renderer in existing)
            renderer.enabled = false;
    }

    private static void AddNextStage(HungryGuestsCanvas ui)
    {
        var panel = (RectTransform)ui.results.Find("Panel");
        panel.sizeDelta += new Vector2(0, 39);
        var rect = Layout.Top(panel, "Next Stage", 36, 211, 468, 48);
        var shade = Layout.Block(rect, new Color32(149, 227, 213, 255));
        shade.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = shade;
        Layout.Label(rect, "Label", "2일차 · 조리실", 0, 0, 468, 48, 20, Layout.Panel, TextAnchor.MiddleCenter, true);
        UnityEventTools.AddPersistentListener(button.onClick, ui.ContinueToKitchen);
        ui.nextStage = button;
        rect.gameObject.SetActive(false);
    }

    private static void AddKitchenHud(HungryGuestsCanvas ui)
    {
        ui.kitchenLabels = new Text[2];
        for (int index = 0; index < ui.kitchenLabels.Length; index++)
        {
            var status = Layout.Rect(ui.hud, "Kitchen Station " + index, Layout.Center, Layout.Center, Vector2.zero, new Vector2(108, 23));
            Layout.Block(status, new Color32(34, 45, 43, 214));
            ui.kitchenLabels[index] = Layout.Label(status, "Status", "", 0, 0, 108, 23, 13, Layout.Cream, TextAnchor.MiddleCenter);
        }
        var keycap = (RectTransform)ui.hintKey.transform.parent;
        var rect = Layout.Rect(keycap, "Cooking Progress", Layout.Center, Layout.Center, Vector2.zero, new Vector2(48, 48));
        ui.cookingRing = Layout.Block(rect, new Color32(255, 210, 117, 255));
        ui.cookingRing.sprite = RingSprite();
        ui.cookingRing.type = Image.Type.Filled;
        ui.cookingRing.fillMethod = Image.FillMethod.Radial360;
        ui.cookingRing.fillOrigin = 2;
        ui.cookingRing.fillAmount = 0f;
        rect.SetAsFirstSibling();
    }

    private static Sprite RingSprite()
    {
        const string path = Art + "Cooking Progress Ring.png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
            return sprite;
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(2.5f - Mathf.Abs(distance - 28f)));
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

    private static bool CleanTitle(HungryGuestsTitle title)
    {
        var panel = (RectTransform)title.transform.Find("Title/Panel");
        bool changed = false;
        foreach (var label in panel.GetComponentsInChildren<Text>(true))
            if (label.gameObject.activeSelf && (label.text.StartsWith("슬라임에게") || label.text.StartsWith("60초")))
            {
                label.gameObject.SetActive(false);
                changed = true;
            }
        if (!changed)
            return false;
        panel.sizeDelta -= new Vector2(0, 72);
        foreach (string name in new[] { "Start Service", "Controls Button", "Settings" })
            ((RectTransform)panel.Find(name)).anchoredPosition += Vector2.up * 72f;
        return true;
    }

    private static Material Load(string name) { return AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat"); }

    private static Material Colour(string name, Color colour)
    {
        var material = Load(name);
        if (material != null)
            return material;
        material = new Material(Shader.Find("Standard"));
        material.color = colour;
        AssetDatabase.CreateAsset(material, Art + name + ".mat");
        return material;
    }

    private static void Block(Transform parent, string name, Vector3 center, Vector3 size, Material material, bool solid = false)
    {
        Shape(parent, name, PrimitiveType.Cube, center, size, material, solid);
    }

    private static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 center, Vector3 size, Material material, bool solid = false)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.position = center;
        part.transform.localScale = size;
        part.transform.SetParent(parent, true);
        part.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid)
            Object.DestroyImmediate(part.GetComponent<Collider>());
        return part.transform;
    }
}
