using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 실외 정리 구역을 바탕으로 가게 정면과 개폐할 문, 출근 시작 지점을 연결한다.
internal static class HungryGuestsStorefrontLayout
{
    [MenuItem("Tools/HungryGuests/Set Up Storefront and Work Arrival")]
    private static void SetUpStorefront()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != HungryGuestsBuildTools.RestaurantPath || scene.isDirty ||
            EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Open and save HungryGuests.unity in Edit Mode first.");
            return;
        }

        var game = UnityEngine.Object.FindObjectOfType<HungryGuestsGame>();
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        var outdoor = GameObject.Find("Outdoor Service Area");
        if (camera == null || outdoor == null)
            throw new InvalidOperationException("The outdoor cleanup area must exist first.");
        if (game.workStart != null)
        {
            Debug.Log("The storefront and arrival are already set up.");
            return;
        }

        var facade = new GameObject("Storefront").transform;
        Undo.RegisterCreatedObjectUndo(facade.gameObject, "Add storefront");
        Undo.RecordObject(game, "Connect outside work start");
        Undo.RecordObject(camera, "Connect storefront camera");
        camera.game = game;
        camera.storefront = facade.gameObject;
        camera.doorHinge = BuildFacade(facade);
        ExtendPath(outdoor.transform);
        game.workStart = Point(outdoor.transform, "Work Arrival Start", new Vector3(-.37f, 0f, -7.09f));
        camera.workView = Point(outdoor.transform, "Work Arrival Camera", new Vector3(3.25f, 5.30f, -13.50f));
        camera.workView.LookAt(new Vector3(0f, 1.12f, -4.40f));
        facade.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("The storefront could not be saved.");
        Debug.Log("Hungry Guests storefront and work arrival saved.");
    }

    private static Transform BuildFacade(Transform facade)
    {
        var walls = Material("Wall");
        var paint = Material("Trim");
        var roof = Material("Floor");
        var light = Material("BreadStation");
        const float front = -3.40f;

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 2.94f;
            Block(facade, "Front Wall", new Vector3(x, 1.34f, front), new Vector3(4.16f, 2.68f, .24f), walls);
            Block(facade, "Side Wall", new Vector3(side * 4.93f, 1.34f, -.06f), new Vector3(.20f, 2.68f, 6.74f), walls);
            Block(facade, "Base Trim", new Vector3(x, .16f, front - .14f), new Vector3(4.16f, .32f, .065f), paint);
            Block(facade, "Window Frame", new Vector3(x, 1.39f, front - .15f), new Vector3(2.35f, 1.36f, .085f), paint);
            Block(facade, "Lit Window", new Vector3(x, 1.39f, front - .20f), new Vector3(2.17f, 1.16f, .040f), light);
            Block(facade, "Window Mullion", new Vector3(x, 1.39f, front - .23f), new Vector3(.075f, 1.18f, .025f), paint);
            Block(facade, "Window Sill", new Vector3(x, .75f, front - .23f), new Vector3(2.51f, .12f, .17f), paint);
            Block(facade, "Door Frame", new Vector3(side * .82f, 1.14f, front), new Vector3(.13f, 2.28f, .32f), paint);
        }

        Block(facade, "Roof", new Vector3(0f, 2.78f, -.04f), new Vector3(10.34f, .30f, 7.17f), roof);
        Block(facade, "Roof Fascia", new Vector3(0f, 2.62f, front - .24f), new Vector3(10.40f, .25f, .29f), paint);
        Block(facade, "Door Header", new Vector3(0f, 2.29f, front), new Vector3(1.76f, .20f, .38f), paint);
        Block(facade, "Sign Board", new Vector3(0f, 2.65f, front - .43f), new Vector3(4.56f, .50f, .13f), paint);
        AddSign(facade, new Vector3(0f, 2.65f, front - .52f));

        var hinge = Point(facade, "Entrance Door Hinge", new Vector3(-.72f, 0f, front + .06f));
        Block(hinge, "Door", new Vector3(.70f, 1.04f, 0f), new Vector3(1.40f, 2.05f, .11f), paint);
        Block(hinge, "Door Window", new Vector3(.70f, 1.42f, -.072f), new Vector3(.95f, .80f, .038f), light);
        Block(hinge, "Handle", new Vector3(1.18f, .99f, -.09f), new Vector3(.12f, .10f, .105f), light);
        return hinge;
    }

    private static void AddSign(Transform facade, Vector3 position)
    {
        var sign = Point(facade, "Shop Sign", position).gameObject.AddComponent<TextMesh>();
        sign.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        sign.GetComponent<Renderer>().sharedMaterial = sign.font.material;
        sign.anchor = TextAnchor.MiddleCenter;
        sign.fontStyle = FontStyle.Bold;
        sign.fontSize = 88;
        sign.characterSize = .040f;
        sign.color = new Color32(250, 237, 212, 255);
        sign.text = "손님이 식탁을 먹어요";
    }

    private static void ExtendPath(Transform outdoor)
    {
        foreach (Transform part in outdoor)
        {
            if (part.name == "Outdoor Floor" || part.name == "Side Wall" || part.name == "Side Wall Cap")
            {
                Undo.RecordObject(part, "Extend the arrival path");
                Vector3 size = part.localScale;
                size.z += .90f;
                part.localScale = size;
                part.position += Vector3.back * .45f;
            }
            else if (part.name == "Back Boundary")
            {
                Undo.RecordObject(part, "Move the edge of the arrival path");
                part.position += Vector3.back * .90f;
            }
        }
    }

    private static Material Material(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>("Assets/03.Art/Restaurant/" + name + ".mat");
    }

    private static Transform Point(Transform parent, string name, Vector3 position)
    {
        var item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.localPosition = position;
        return item;
    }

    private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
    }
}
