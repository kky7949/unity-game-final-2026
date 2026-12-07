using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// 가구의 모델과 상호작용 지점을 하나의 이동 루트 아래에 묶고, 배치 검사에 필요한 경계를 기록한다.
internal static class HungryGuestsFurnitureAuthoring
{
    private const string AnchorName = "Movable ";

    [MenuItem("Tools/HungryGuests/Apply Movable Cleanup Furniture")]
    internal static void ApplyCleanupScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        for (int day = 2; day <= HungryGuestsJourney.PlayableDays; day++)
        {
            var scene = EditorSceneManager.OpenScene(HungryGuestsBuildTools.CampaignScenes[day]);
            var game = Object.FindObjectOfType<HungryGuestsGame>();
            var pieces = new List<HungryGuestsGame.Furniture>(game.movableFurniture);
            pieces.RemoveAll(piece => piece.id == "dishwasher" || piece.id == "kitchen-bin");
            AddCleanupFurniture(pieces, game);
            game.movableFurniture = pieces.ToArray();
            EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.IO.IOException("Could not save " + scene.path);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Saved movable dishwashers and kitchen bins in Days 2–7.");
    }

    private static void AddCleanupFurniture(List<HungryGuestsGame.Furniture> pieces, HungryGuestsGame game)
    {
        AddStation(pieces, "dishwasher", game.dishwasherPoint);
        AddStation(pieces, "kitchen-bin", game.kitchenBinPoint);
    }

    internal static void Apply(HungryGuestsCanvas ui)
    {
        var game = ui.game;
        var pieces = new List<HungryGuestsGame.Furniture>();
        for (int index = 0; index < game.tables.Length; index++)
        {
            var table = game.tables[index];
            var collider = Find(table.intact.name + " collider");
            Add(pieces, "table-" + index, table.guestPoint, collider == null ? table.intact.transform : collider,
                table.intact.transform, table.bitten.transform, table.chair, table.dirtyDish.transform,
                table.dishPoint, table.guestPoint, table.interactionPoint, table.seatPoint, collider);
        }

        if (game.hasKitchen)
        {
            if (game.pickupPoints.Length > 0)
                Add(pieces, "cook-0", game.pickupPoints[0], Find("Bread Oven"), Find("Bread Oven"),
                    Find("Oven Door"), Find("Oven Handle"), Find("Oven Worktop"), Find("Oven Flue"),
                    game.pickupPoints[0], game.dishes[0].transform);
            if (game.pickupPoints.Length > 1)
                Add(pieces, "cook-1", game.pickupPoints[1], Find("Soup Counter"), Find("Soup Counter"),
                    Find("Soup Worktop"), Find("Soup Pot"), Find("Pot Lid"), Find("Pot Handle"),
                    game.pickupPoints[1], game.dishes[1].transform);
            for (int index = 2; index < game.pickupPoints.Length; index++)
                AddStation(pieces, "cook-" + index, game.pickupPoints[index]);
            AddStations(pieces, "ingredient-", game.ingredientPoints);
            AddStations(pieces, "finish-", game.recipeFinishingPoints);
            AddCleanupFurniture(pieces, game);
        }
        else
        {
            var counter = Find("Serving counter");
            var parts = new List<Transform> { counter, Find("bread station"), Find("bowl-soup station") };
            parts.AddRange(game.pickupPoints);
            foreach (var dish in game.dishes)
                parts.Add(dish.transform);
            Add(pieces, "serving-counter", game.pickupPoints[0], counter, parts.ToArray());
        }

        AddStation(pieces, "shelf-0", game.foodShelf);
        if (game.extraFoodShelves != null)
            for (int index = 0; index < game.extraFoodShelves.Length; index++)
                AddStation(pieces, "shelf-" + (index + 1), game.extraFoodShelves[index]);

        var floors = new List<Collider>();
        foreach (string name in new[] { "Floor", "Kitchen Floor", "Dining Wing Floor", "Wash Room Floor",
            "Prep Wing Floor", "Grand Dining Floor", "Lounge Floor" })
        {
            var floor = Find(name);
            if (floor != null && floor.GetComponent<Collider>() != null)
            {
                floors.Add(floor.GetComponent<Collider>());
                SetNavigationStatic(floor.gameObject);
            }
        }
        var kitchen = Find("Stage 2 Kitchen");
        if (kitchen != null)
            foreach (Transform part in kitchen)
                if (part.name == "Pass Partition")
                {
                    SetNavigationStatic(part.gameObject);
                    GameObjectUtility.SetNavMeshArea(part.gameObject, NavMesh.GetAreaFromName("Not Walkable"));
                }
        game.movableFurniture = pieces.ToArray();
        game.furnitureFloors = floors.ToArray();
        EditorUtility.SetDirty(game);
    }

    private static void AddStations(List<HungryGuestsGame.Furniture> pieces, string prefix, Transform[] points)
    {
        if (points != null)
            for (int index = 0; index < points.Length; index++)
                AddStation(pieces, prefix + index, points[index]);
    }

    private static void AddStation(List<HungryGuestsGame.Furniture> pieces, string id, Transform point)
    {
        if (point == null || point.parent == null)
            return;
        var root = point.parent;
        if (root.name == AnchorName + id)
        {
            foreach (Transform child in root)
                if (child != point)
                {
                    root = child;
                    break;
                }
        }
        Add(pieces, id, point, root, root, point);
    }

    private static void Add(List<HungryGuestsGame.Furniture> pieces, string id, Transform servicePoint,
        Transform obstaclePart, params Transform[] parts)
    {
        if (obstaclePart == null)
            return;
        Bounds footprint;
        if (!TryBounds(parts, false, out footprint))
            return;
        Bounds obstacleBounds;
        if (!TryBounds(new[] { obstaclePart }, true, out obstacleBounds))
            obstacleBounds = footprint;
        string name = AnchorName + id;
        var anchor = Find(name);
        if (anchor == null)
        {
            var center = footprint.center;
            center.y = 0f;
            anchor = new GameObject(name).transform;
            anchor.SetParent(obstaclePart.parent, true);
            anchor.position = center;
        }
        foreach (var part in parts)
            if (part != null && part != anchor && !part.IsChildOf(anchor))
                part.SetParent(anchor, true);

        // 이동한 가구의 충돌 범위는 NavMeshObstacle이 갱신하므로 자식들을 정적 굽기 대상에서 뺀다.
        foreach (var child in anchor.GetComponentsInChildren<Transform>(true))
        {
            var oldFlags = GameObjectUtility.GetStaticEditorFlags(child.gameObject);
            var dynamic = StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic |
                StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic;
            if ((oldFlags & dynamic) != 0)
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, oldFlags & ~dynamic);
        }

        var obstacle = anchor.GetComponent<NavMeshObstacle>();
        if (obstacle == null)
            obstacle = anchor.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = obstacleBounds.center - anchor.position;
        obstacle.size = new Vector3(obstacleBounds.size.x, Mathf.Max(1f, obstacleBounds.size.y), obstacleBounds.size.z);
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;
        obstacle.carvingMoveThreshold = .02f;

        // 배치 검사에서 루트를 중심으로 사용하므로, 루트와 실제 경계 중심 사이의 거리도 포함한다.
        var extents = footprint.extents + (footprint.center - anchor.position).Abs();
        pieces.Add(new HungryGuestsGame.Furniture
        {
            id = id,
            root = anchor,
            footprint = new Vector3(extents.x * 2f, 1f, extents.z * 2f),
            servicePoint = servicePoint
        });
    }

    private static bool TryBounds(IEnumerable<Transform> parts, bool preferCollider, out Bounds bounds)
    {
        bounds = new Bounds();
        bool hasBounds = false;
        foreach (var part in parts)
        {
            if (part == null || !part.gameObject.activeInHierarchy)
                continue;
            foreach (var collider in part.GetComponentsInChildren<Collider>())
                if (collider.enabled && !collider.isTrigger)
                    Include(ref bounds, ref hasBounds, collider.bounds);
            if (!preferCollider)
                foreach (var renderer in part.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.enabled)
                        Include(ref bounds, ref hasBounds, renderer.bounds);
        }
        return hasBounds;
    }

    private static void Include(ref Bounds bounds, ref bool hasBounds, Bounds addition)
    {
        if (hasBounds)
            bounds.Encapsulate(addition);
        else
        {
            bounds = addition;
            hasBounds = true;
        }
    }

    private static Vector3 Abs(this Vector3 value)
    {
        return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
    }

    private static Transform Find(string name)
    {
        var item = GameObject.Find(name);
        return item == null ? null : item.transform;
    }

    private static void SetNavigationStatic(GameObject item)
    {
        GameObjectUtility.SetStaticEditorFlags(item, GameObjectUtility.GetStaticEditorFlags(item) | StaticEditorFlags.NavigationStatic);
    }
}
