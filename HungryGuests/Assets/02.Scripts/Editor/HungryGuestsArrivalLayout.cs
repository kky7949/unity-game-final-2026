using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// 첫 식당 씬에서 손님이 문을 지나 의자에 앉을 때까지의 이동 지점과 착석 위치를 연결한다.
internal static class HungryGuestsArrivalLayout
{
    [MenuItem("Tools/HungryGuests/Set Up Entrance and Seats")]
    private static void SetUpEntranceAndSeats()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != HungryGuestsBuildTools.RestaurantPath || scene.isDirty)
        {
            Debug.LogWarning("Open and save HungryGuests.unity in Edit Mode first.");
            return;
        }

        var game = UnityEngine.Object.FindObjectOfType<HungryGuestsGame>();
        if (game.entranceStart != null)
        {
            Debug.Log("Entrance and seat points are already installed.", game);
            return;
        }

        // 배치를 저장하기 전에 기존 NavMesh에서 입구와 두 의자 사이가 연결됐는지 확인한다.
        var chairs = new[] { GameObject.Find("Chair left"), GameObject.Find("Chair right") };
        Vector3 inside = OnNavMesh(new Vector3(0f, 0f, -2.53f));
        var approaches = new[] { OnNavMesh(new Vector3(-3.50f, 0f, -.48f)), OnNavMesh(new Vector3(3.50f, 0f, -.48f)) };
        foreach (var approach in approaches)
        {
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(inside, approach, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("No baked NavMesh route from the doorway to a chair.");
        }

        var entry = new GameObject("Guest Entrance").transform;
        Undo.RegisterCreatedObjectUndo(entry.gameObject, "Add guest entrance");
        Undo.RecordObject(game, "Connect guest entrance");
        game.entranceStart = Point(entry, "Outside", new Vector3(0f, 0f, -3.37f));
        game.entranceInside = Point(entry, "Inside", inside);
        BuildEntrance(entry);

        var seatGroup = new GameObject("Guest Seats").transform;
        Undo.RegisterCreatedObjectUndo(seatGroup.gameObject, "Add guest seats");
        for (int i = 0; i < chairs.Length; i++)
        {
            string name = i == 0 ? "Slime" : "Skeleton";
            game.tables[i].guestPoint = Point(seatGroup, name + " Chair Approach", approaches[i]);
            game.tables[i].seatPoint = Point(seatGroup, name + " Seat", Vector3.zero);
            AlignChair(chairs[i].transform, game.tables[i]);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("The restaurant layout was not saved.");
        Selection.activeGameObject = entry.gameObject;
        Debug.Log("Guest entrance and two NavMesh routes saved to HungryGuests.unity.");
    }

    [MenuItem("Tools/HungryGuests/Align Chairs With Tables")]
    private static void AlignExistingChairs()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != HungryGuestsBuildTools.RestaurantPath || scene.isDirty)
        {
            Debug.LogWarning("Open and save HungryGuests.unity before aligning chairs.");
            return;
        }
        var game = UnityEngine.Object.FindObjectOfType<HungryGuestsGame>();
        Undo.RecordObject(game, "Connect dining chairs");
        AlignChair(GameObject.Find("Chair left").transform, game.tables[0]);
        AlignChair(GameObject.Find("Chair right").transform, game.tables[1]);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Chair changes could not be saved.");
        Selection.activeGameObject = game.tables[1].chair.gameObject;
        Debug.Log("Chairs aligned and the seat markers attached to their chairs.");
    }

    private static void AlignChair(Transform chair, HungryGuestsGame.Table table)
    {
        var mesh = chair.GetComponentInChildren<MeshFilter>();
        var renderer = mesh.GetComponent<Renderer>();
        Bounds original = renderer.bounds;
        Vector3 back = Vector3.zero;
        int count = 0;
        foreach (var vertex in mesh.sharedMesh.vertices)
        {
            Vector3 position = mesh.transform.TransformPoint(vertex);
            if (position.y > original.min.y + original.size.y * .70f)
            {
                back += position;
                count++;
            }
        }
        if (count == 0)
            throw new InvalidOperationException("Could not identify the back of " + chair.name);
        Vector3 front = original.center - back / count;
        front.y = 0f;
        Vector3 towardTable = table.dishPoint.position - original.center;
        towardTable.y = 0f;
        towardTable.Normalize();

        Undo.RecordObject(chair, "Face the chair toward the table");
        chair.rotation = Quaternion.FromToRotation(front, towardTable) * chair.rotation;
        if (table.chair == null)
        {
            Vector3 scale = chair.localScale;
            scale.y *= .86f;
            chair.localScale = scale;
        }
        Bounds adjusted = renderer.bounds;
        chair.position += new Vector3(original.center.x - adjusted.center.x, original.min.y - adjusted.min.y,
            original.center.z - adjusted.center.z);
        adjusted = renderer.bounds;
        float seatHeight = adjusted.min.y + adjusted.size.y * (2.4f / 4.7f);
        Vector3 seat = new Vector3(adjusted.center.x, seatHeight, adjusted.center.z) + towardTable * .10f;
        Undo.SetTransformParent(table.seatPoint, chair, "Attach seat anchor to its chair");
        Undo.RecordObject(table.seatPoint, "Place anchor on the seat");
        table.seatPoint.position = seat;
        table.seatPoint.rotation = Quaternion.LookRotation(towardTable);
        table.chair = chair;
    }

    private static Vector3 OnNavMesh(Vector3 position)
    {
        NavMeshHit hit;
        if (!NavMesh.SamplePosition(position, out hit, .55f, NavMesh.AllAreas))
            throw new InvalidOperationException("Missing NavMesh near " + position);
        return hit.position;
    }

    private static void BuildEntrance(Transform parent)
    {
        var trim = LoadMaterial("Trim");
        var floor = LoadMaterial("Floor");
        var gold = LoadMaterial("BreadStation");
        var teal = LoadMaterial("SoupStation");

        Block(parent, "Entry Landing", new Vector3(0f, -.055f, -3.22f), new Vector3(2.55f, .10f, 1.05f), floor);
        Block(parent, "Entry Mat", new Vector3(0f, .008f, -2.86f), new Vector3(1.45f, .02f, .63f), teal);
        Block(parent, "Threshold", new Vector3(0f, .023f, -3.18f), new Vector3(1.45f, .04f, .075f), gold);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * .86f;
            Block(parent, "Door Post", new Vector3(x, .44f, -3.12f), new Vector3(.17f, .88f, .18f), trim);
            Block(parent, "Post Cap", new Vector3(x, .88f, -3.12f), new Vector3(.24f, .10f, .25f), gold);
        }
    }

    private static Material LoadMaterial(string name)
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

    private static void Block(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.position = position;
        block.transform.localScale = scale;
        block.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());
    }
}
