using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 기존 마감 배치를 실외로 확장해 쓰레기통 위치, 손님 입구와 실외 카메라를 함께 맞춘다.
internal static class HungryGuestsOutsideLayout
{
    [MenuItem("Tools/HungryGuests/Set Up Outdoor Cleanup")]
    private static void SetUpOutdoorCleanup()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != HungryGuestsBuildTools.RestaurantPath || scene.isDirty)
        {
            Debug.LogWarning("Open and save HungryGuests.unity before adding the outdoor area.");
            return;
        }

        var game = UnityEngine.Object.FindObjectOfType<HungryGuestsGame>();
        if (game.gameCamera.GetComponent<HungryGuestsCamera>() != null)
        {
            Debug.Log("The outdoor area is already installed.", game);
            return;
        }

        var boundary = GameObject.Find("Front boundary");
        var trash = GameObject.Find("Trash Can");
        var plate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Art/Food/plate.obj");
        if (boundary == null || trash == null || plate == null || game.trashPoint == null)
            throw new InvalidOperationException("The restaurant must have its front boundary and closing stations.");

        var outside = new GameObject("Outdoor Service Area").transform;
        Undo.RegisterCreatedObjectUndo(outside.gameObject, "Add outdoor service area");
        Undo.RecordObject(boundary, "Open the doorway");
        boundary.SetActive(false);
        AddFloorAndWalls(outside);

        Undo.RecordObject(trash.transform, "Place trash can outside");
        Vector3 trashPosition = new Vector3(1.49f, 0f, -5.64f);
        var trashBounds = trash.GetComponentInChildren<Renderer>().bounds;
        trash.transform.position += trashPosition - new Vector3(trashBounds.center.x, trashBounds.min.y, trashBounds.center.z);
        Undo.RecordObject(game.trashPoint, "Move the bin interaction point");
        game.trashPoint.position = trashPosition + new Vector3(-.45f, 0f, .46f);
        HideIfPresent("Trash Label");
        HideIfPresent("bread plate");
        HideIfPresent("bowl-soup plate");
        AddServingPlate(game.dishes[0], plate);

        Undo.RecordObject(game.entranceStart, "Extend the guest route past the doorway");
        game.entranceStart.position = new Vector3(0f, 0f, -4.10f);
        var camera = Undo.AddComponent<HungryGuestsCamera>(game.gameCamera.gameObject);
        camera.player = game.player.transform;
        camera.doorway = Point(outside, "Doorway Threshold", new Vector3(0f, 0f, -3.46f));
        camera.outsideCenter = Point(outside, "Outdoor Camera Center", new Vector3(.05f, 0f, -5.13f));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("The outdoor area could not be saved.");
        Selection.activeGameObject = outside.gameObject;
        Debug.Log("Outdoor cleanup, camera and food plate are saved.");
    }

    private static void AddFloorAndWalls(Transform outside)
    {
        var trim = Material("Trim");
        var floor = Material("Floor");
        var wall = Material("Wall");
        Block(outside, "Outdoor Floor", new Vector3(0f, -.13f, -5.10f), new Vector3(4.7f, .26f, 3.30f), trim);
        Block(outside, "Doorstep", new Vector3(0f, -.02f, -3.52f), new Vector3(1.56f, .05f, .33f), floor);
        for (int side = -1; side <= 1; side += 2)
        {
            Block(outside, "Front Wall", new Vector3(side * 2.91f, .28f, -3.46f), new Vector3(4.18f, .56f, .12f), wall);
            Block(outside, "Side Wall", new Vector3(side * 2.32f, .28f, -5.09f), new Vector3(.13f, .56f, 3.24f), wall);
            Block(outside, "Side Wall Cap", new Vector3(side * 2.32f, .58f, -5.09f), new Vector3(.19f, .055f, 3.24f), floor);
        }
        Block(outside, "Back Boundary", new Vector3(0f, .25f, -6.71f), new Vector3(4.70f, .50f, .14f), wall);
    }

    private static void AddServingPlate(GameObject bread, GameObject plate)
    {
        Bounds food = bread.GetComponentInChildren<Renderer>().bounds;
        var servingPlate = (GameObject)PrefabUtility.InstantiatePrefab(plate);
        servingPlate.name = "Serving Plate";
        Undo.RegisterCreatedObjectUndo(servingPlate, "Add a serving plate to the bread");
        servingPlate.transform.SetParent(bread.transform, false);
        var renderer = servingPlate.GetComponentInChildren<Renderer>();
        var bounds = renderer.bounds;
        servingPlate.transform.localScale *= (Mathf.Max(food.size.x, food.size.z) + .14f) /
            Mathf.Max(bounds.size.x, bounds.size.z);
        bounds = renderer.bounds;
        servingPlate.transform.position += new Vector3(food.center.x - bounds.center.x,
            food.min.y - bounds.max.y, food.center.z - bounds.center.z);
    }

    private static void HideIfPresent(string name)
    {
        var item = GameObject.Find(name);
        if (item == null)
            return;
        Undo.RecordObject(item, "Hide " + name);
        item.SetActive(false);
    }

    private static Material Material(string name)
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
