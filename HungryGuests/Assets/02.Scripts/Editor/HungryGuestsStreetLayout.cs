using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 출근 시작점을 서쪽 인도로 옮기고, 골목에서 가게 정면이 보이기 시작하는 구간을 지정한다.
internal static class HungryGuestsStreetLayout
{
    [MenuItem("Tools/HungryGuests/Set Up the Arrival Street")]
    private static void SetUpStreet()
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
        if (camera.streetView != null)
            return;
        var outside = GameObject.Find("Outdoor Service Area").transform;
        var street = new GameObject("Arrival Street").transform;
        Undo.RegisterCreatedObjectUndo(street.gameObject, "Add arrival street");
        Undo.RecordObject(game.workStart, "Move arrival start to sidewalk");
        Undo.RecordObject(camera, "Connect storefront reveal cameras");

        OpenWestSide(outside, "Side Wall");
        OpenWestSide(outside, "Side Wall Cap");
        BuildStreet(street);

        game.workStart.position = new Vector3(-10.05f, 0f, -6.61f);
        game.workStart.rotation = Quaternion.LookRotation(Vector3.right);
        camera.streetView = Point(street, "Street Tracking Camera", new Vector3(-8.72f, 4.05f, -12.0f));
        camera.streetView.LookAt(new Vector3(-9.22f, .65f, -6.34f));
        camera.revealFrom = Point(street, "Reveal Start", new Vector3(-7.00f, 0f, -6.61f));
        camera.revealTo = Point(street, "Reveal End", new Vector3(-2.10f, 0f, -6.61f));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("The arrival street could not be saved.");
        Debug.Log("Arrival street and storefront reveal saved.");
    }

    private static void OpenWestSide(Transform outside, string name)
    {
        foreach (Transform part in outside)
        {
            if (part.name != name || part.position.x > 0f)
                continue;
            Undo.RecordObject(part, "Open sidewalk access to the courtyard");
            float northEnd = part.position.z + part.localScale.z * .5f;
            const float openingEdge = -5.75f;
            Vector3 size = part.localScale;
            size.z = northEnd - openingEdge;
            part.localScale = size;
            Vector3 position = part.position;
            position.z = (northEnd + openingEdge) * .5f;
            part.position = position;
            return;
        }
        throw new InvalidOperationException("Could not locate the courtyard's west " + name);
    }

    private static void BuildStreet(Transform street)
    {
        var pavement = Load("Floor");
        var paint = Load("Trim");
        var brick = Load("Wall");
        var warm = Load("BreadStation");
        Block(street, "Sidewalk", new Vector3(-6.62f, -.13f, -6.62f), new Vector3(8.76f, .26f, 1.78f), pavement);
        Block(street, "North Curb", new Vector3(-6.61f, .10f, -5.75f), new Vector3(8.77f, .20f, .12f), brick);
        Block(street, "South Curb", new Vector3(-6.61f, .10f, -7.48f), new Vector3(8.77f, .20f, .12f), brick);
        Block(street, "Street End", new Vector3(-10.94f, .17f, -6.61f), new Vector3(.15f, .34f, 1.82f), paint);
        Block(street, "Neighbor Wall", new Vector3(-8.68f, 1.10f, -5.10f), new Vector3(4.52f, 2.22f, 1.04f), brick);
        Block(street, "Neighbor Wall Cap", new Vector3(-8.68f, 2.24f, -5.12f), new Vector3(4.60f, .12f, 1.12f), paint);
        Block(street, "Doorway Paving", new Vector3(-2.40f, .005f, -6.61f), new Vector3(.68f, .012f, 1.30f), paint);
        foreach (float x in new[] { -9.33f, -7.17f, -4.64f })
        {
            Block(street, "Lamp Post", new Vector3(x, .60f, -5.79f), new Vector3(.075f, 1.20f, .075f), paint);
            Block(street, "Lamp", new Vector3(x, 1.24f, -5.79f), new Vector3(.18f, .20f, .18f), warm);
            Block(street, "Lamp Cap", new Vector3(x, 1.36f, -5.79f), new Vector3(.24f, .055f, .24f), paint);
        }
    }

    private static Material Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>("Assets/03.Art/Restaurant/" + name + ".mat");
    }

    private static Transform Point(Transform parent, string name, Vector3 position)
    {
        var item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.position = position;
        return item;
    }

    private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.position = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }
}
