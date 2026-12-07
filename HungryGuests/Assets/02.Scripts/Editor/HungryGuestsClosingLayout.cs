using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 첫 식당의 마감 상호작용 지점과 각 식탁에 표시할 빈 그릇을 연결한다.
internal static class HungryGuestsClosingLayout
{
    [MenuItem("Tools/HungryGuests/Set Up Closing Stations")]
    private static void SetUpClosingStations()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != HungryGuestsBuildTools.RestaurantPath || scene.isDirty)
        {
            Debug.LogWarning("Open and save HungryGuests.unity in Edit Mode first.");
            return;
        }
        var game = UnityEngine.Object.FindObjectOfType<HungryGuestsGame>();
        if (game.trashPoint != null)
        {
            Debug.Log("The closing stations are already installed.", game);
            return;
        }

        const string art = "Assets/03.Art/";
        var trashModel = Load(art + "Furniture/trashcan.obj");
        var plateModel = Load(art + "Food/plate.obj");
        var bowlModel = Load(art + "Food/bowl.obj");
        var closing = new GameObject("Closing Stations").transform;
        Undo.RegisterCreatedObjectUndo(closing.gameObject, "Add closing stations");
        Undo.RecordObject(game, "Connect closing stations");

        var position = new Vector3(2.15f, 0f, -2.77f);
        var trash = Place(trashModel, closing, "Trash Can", position, .68f);
        var bounds = trash.GetComponentInChildren<Renderer>().bounds;
        var collider = trash.AddComponent<BoxCollider>();
        collider.center = trash.transform.InverseTransformPoint(bounds.center);
        collider.size = trash.transform.InverseTransformVector(bounds.size);
        game.trashPoint = Point(closing, "Empty Dish Here", position + Vector3.forward * .54f);
        var counter = (game.pickupPoints[0].position + game.pickupPoints[1].position) * .5f;
        counter.y = 0f;
        game.closePoint = Point(closing, "Close at Counter", counter + Vector3.back * .83f);

        for (int table = 0; table < game.tables.Length; table++)
        {
            var settings = game.tables[table];
            settings.dirtyDish = Place(table == 0 ? plateModel : bowlModel, closing,
                table == 0 ? "Used Bread Plate" : "Empty Soup Bowl", settings.dishPoint.position, .42f);
            settings.dirtyDish.SetActive(false);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Closing stations could not be saved.");
        Selection.activeGameObject = closing.gameObject;
        Debug.Log("Closing stations, dirty dishes and the trash can are saved.");
    }

    private static GameObject Load(string path)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null)
            throw new InvalidOperationException("Import the required model at " + path);
        return model;
    }

    private static GameObject Place(GameObject model, Transform parent, string name, Vector3 position, float width)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = name;
        instance.transform.SetParent(parent, false);
        var renderer = instance.GetComponentInChildren<Renderer>();
        var bounds = renderer.bounds;
        instance.transform.localScale *= width / Mathf.Max(bounds.size.x, bounds.size.z);
        bounds = renderer.bounds;
        instance.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return instance;
    }

    private static Transform Point(Transform parent, string name, Vector3 position)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.position = position;
        return point;
    }
}
