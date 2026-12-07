using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 영업 표지판과 손님이 마당을 돌아 들어오는 지점을 연결하고, 퇴근 카메라와 힌트 설정을 설치한다.
internal static class HungryGuestsShopLayout
{
    [MenuItem("Tools/HungryGuests/Apply Opening and Exit")]
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene previous = SceneManager.GetActiveScene();
        var scene = previous.path == HungryGuestsBuildTools.RestaurantPath ? previous :
            EditorSceneManager.OpenScene(HungryGuestsBuildTools.RestaurantPath);
        var game = Object.FindObjectOfType<HungryGuestsGame>();
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        var outdoor = camera.doorway.parent;
        if (camera.exitView == null)
        {
            camera.exitView = new GameObject("Courtyard Exit Camera").transform;
            camera.exitView.SetParent(outdoor, false);
            camera.exitView.position = new Vector3(3.15f, 5.7f, -10.65f);
            camera.exitView.LookAt(new Vector3(.08f, .66f, -4.95f));
        }

        var renderers = new List<Renderer>();
        foreach (var area in new[] { outdoor.gameObject, camera.streetView.parent.gameObject, GameObject.Find("Trash Can") })
            foreach (var renderer in area.GetComponentsInChildren<Renderer>(true))
                if (renderer.enabled)
                    renderers.Add(renderer);
        camera.outdoorRenderers = renderers.ToArray();

        var entrance = game.entranceStart.parent;
        foreach (string name in new[] { "Entrance Label", "Entrance Sign" })
        {
            var oldSign = entrance.Find(name);
            if (oldSign != null)
                oldSign.gameObject.SetActive(false);
        }

        if (game.shopStatusSign == null)
            game.shopStatusSign = AddCounterSign(game);
        var sign = game.shopStatusSign.transform.parent;
        if (sign.parent != camera.storefront.transform)
        {
            sign.name = "Door Opening Sign";
            sign.SetParent(camera.storefront.transform, true);
            sign.position = new Vector3(-1.48f, 1.12f, -3.75f);
            sign.rotation = Quaternion.identity;
        }
        if (game.outdoorOpeningPoint == null)
            game.outdoorOpeningPoint = Point(outdoor, "Open at the Door", new Vector3(-.72f, 0f, -4.35f));
        if (game.guestCourtyardTurn == null)
            game.guestCourtyardTurn = Point(outdoor, "Guest Courtyard Turn", new Vector3(-1.45f, 0f, -6.61f));

        var ui = Object.FindObjectOfType<HungryGuestsCanvas>();
        var keycap = ui.hintKey.transform.parent.GetComponent<Image>();
        keycap.sprite = RoundedKeycap();
        keycap.color = Color.white;

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save the opening and exit layout.");
        var titleScene = EditorSceneManager.OpenScene(HungryGuestsBuildTools.TitlePath);
        var options = Object.FindObjectOfType<HungryGuestsOptionsMenu>();
        if (options.interactionHintsValue == null)
        {
            HungryGuestsPresentationLayout.AddInteractionHintsSetting(options);
            EditorSceneManager.MarkSceneDirty(titleScene);
            if (!EditorSceneManager.SaveScene(titleScene))
                throw new IOException("Could not save the interaction hint setting.");
        }
        Debug.Log("Saved the outdoor opening sign, guest route and interaction hint setting.");
    }

    private static Transform Point(Transform parent, string name, Vector3 position)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.position = position;
        return point;
    }

    private static TextMesh AddCounterSign(HungryGuestsGame game)
    {
        var stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stand.name = "Counter Opening Sign";
        Object.DestroyImmediate(stand.GetComponent<Collider>());
        stand.transform.SetParent(game.closePoint.parent, false);
        var center = (game.pickupPoints[0].position + game.pickupPoints[1].position) * .5f;
        stand.transform.position = center + new Vector3(0f, .20f, -.14f);
        stand.transform.rotation = Quaternion.LookRotation(game.gameCamera.transform.forward);
        stand.transform.localScale = new Vector3(1.07f, .32f, .08f);
        stand.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/03.Art/Restaurant/Trim.mat");

        var label = new GameObject("Shop Status", typeof(TextMesh)).GetComponent<TextMesh>();
        label.transform.SetParent(stand.transform.parent, false);
        label.transform.position = stand.transform.position - stand.transform.forward * .048f;
        label.transform.rotation = stand.transform.rotation;
        label.text = "CLOSED";
        label.anchor = TextAnchor.MiddleCenter;
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.GetComponent<Renderer>().sharedMaterial = label.font.material;
        label.fontSize = 56;
        label.fontStyle = FontStyle.Bold;
        label.characterSize = .036f;
        label.color = new Color32(255, 219, 173, 255);
        label.transform.SetParent(stand.transform, true);
        return label;
    }

    private static Sprite RoundedKeycap()
    {
        const string path = "Assets/03.Art/Restaurant/Rounded Keycap.png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
            return sprite;

        const int width = 78, height = 50;
        const float radius = 15f;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var pixels = new Color[width * height];
        for (int y = 0; y < height; ++y)
            for (int x = 0; x < width; ++x)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x + .5f - width * .5f) - (width * .5f - radius));
                float dy = Mathf.Max(0f, Mathf.Abs(y + .5f - height * .5f) - (height * .5f - radius));
                float alpha = Mathf.Clamp01(radius + .5f - new Vector2(dx, dy).magnitude);
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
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
}
