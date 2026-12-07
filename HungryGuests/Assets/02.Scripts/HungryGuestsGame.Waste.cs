using System.Collections.Generic;
using UnityEngine;

public sealed partial class HungryGuestsGame
{
    private const float LitterSlowRadius = .95f;
    private const float LitterFloorOffset = .055f;
    // 이 목록의 인덱스는 RestaurantWaste의 슬롯 번호 및 줍기 상호작용 번호와 대응한다.
    private readonly List<GameObject> floorWaste = new List<GameObject>();
    private readonly Collider[] litterObstructions = new Collider[16];
    private FurniturePlayerRoutes litterRoutes;
    private Transform wasteDisplay;
    private GameObject carriedScraps;
    private GameObject carriedShards;
    private GameObject readyGarbageBag;
    private GameObject carriedGarbageBag;
    private Material bagMaterial;
    private Material shardsMaterial;
    private bool dirtPressureShown;

    private bool HasKitchenCleanup { get { return dishwasherPoint != null && kitchenBinPoint != null; } }
    private int DishwasherStation { get { return ShelfStation + 1; } }
    private int KitchenBinStation { get { return ShelfStation + 2; } }
    private int OutsideBagStation { get { return ShelfStation + 3; } }
    private int FirstLitterStation { get { return ShelfStation + 4; } }
    private bool CanReachDirtyPlate(int table) { return round.NeedsCoursePlate(table) || GuestHasLeft(table); }

    private void InitializeWaste()
    {
        if (!HasKitchenCleanup)
            return;
        wasteDisplay = new GameObject("Restaurant Waste Displays").transform;
        wasteDisplay.SetParent(transform, false);
        bagMaterial = new Material(Shader.Find("Standard"));
        bagMaterial.color = new Color32(35, 67, 56, 255);
        shardsMaterial = new Material(Shader.Find("Standard"));
        shardsMaterial.color = new Color32(239, 229, 208, 255);
        carriedScraps = CopyDish(litterModel, wasteDisplay);
        carriedShards = MakeShards();
        readyGarbageBag = MakeBag("Bag at the kitchen bin");
        carriedGarbageBag = MakeBag("Carried garbage bag");
        carriedScraps.transform.localScale *= .67f;
        carriedShards.transform.localScale *= .67f;
        carriedGarbageBag.transform.localScale *= .85f;
    }

    private void OnDestroy()
    {
        DisposeFurnitureOutline();
        if (bagMaterial != null)
            Destroy(bagMaterial);
        if (shardsMaterial != null)
            Destroy(shardsMaterial);
    }

    private void ResetWaste()
    {
        foreach (var piece in floorWaste)
        {
            piece.SetActive(false);
            Destroy(piece);
        }
        floorWaste.Clear();
        litterRoutes = null;
        dirtPressureShown = false;
    }

    private float WasteMovementMultiplier()
    {
        // 실내의 쓰레기 근처에서는 미끄러운 바닥에 따른 감속을 먼저 적용한다.
        if (!sceneCamera.IsOutside)
            for (int slot = 0; slot < floorWaste.Count; slot++)
                if (round.Waste.OnFloor(slot) && FlatDistanceSquared(player.transform.position, floorWaste[slot].transform.position) <
                    LitterSlowRadius * LitterSlowRadius)
                    return .78f + .08f * PerkLevel(RestaurantPerk.SureFooted);
        return round.Waste.HoldingBag ? Mathf.Min(1f, .88f + .06f * PerkLevel(RestaurantPerk.LightLoad)) : 1f;
    }

    private void ShowWastePressure()
    {
        bool dirtPressure = round.Waste.PatienceMultiplier > 1f;
        if (dirtPressure && !dirtPressureShown)
            ShowNotice("바닥이 지저분해서 손님들이 조급해졌어요.", 2.8f);
        dirtPressureShown = dirtPressure;
    }

    private void CheckCleanupStations(ref int result, ref float nearest)
    {
        // 손에 든 물건이나 준비된 봉투에 따라 현재 사용할 수 있는 정리 위치만 후보로 둔다.
        if (!HasKitchenCleanup)
            return;
        if (round.HeldDirtyTable >= 0)
            CheckStation(dishwasherPoint, DishwasherStation, ref result, ref nearest);
        if (round.HoldingLitter || round.Held != RestaurantFood.None || round.HasFreeHands && round.Waste.BagsReady > 0)
            CheckStation(kitchenBinPoint, KitchenBinStation, ref result, ref nearest);
        if (!round.HasFreeHands)
            return;
        for (int slot = 0; slot < floorWaste.Count; slot++)
            if (round.Waste.OnFloor(slot))
                CheckStation(floorWaste[slot].transform.position, FirstLitterStation + slot, ref result, ref nearest);
    }

    private bool IsCleanupStation(int station)
    {
        return HasKitchenCleanup && station >= DishwasherStation && station < FirstLitterStation + floorWaste.Count;
    }

    private bool UseCleanupStation()
    {
        if (!IsCleanupStation(nearby))
            return false;
        if (nearby == DishwasherStation)
            EmptyDish();
        else if (nearby == KitchenBinStation)
            UseKitchenBin();
        else if (nearby == OutsideBagStation)
        {
            if (sceneCamera.IsOutside && round.TryDiscardTrashBag())
            {
                effects.PlayTrash();
                ShowNotice("쓰레기봉투를 밖에 버렸어요.", 1.8f);
            }
        }
        else if (round.TryCollectLitter(nearby - FirstLitterStation))
            effects.PlayTrash();
        return true;
    }

    private void UseKitchenBin()
    {
        if (round.TryDiscardFood())
        {
            effects.PlayTrash();
            ShowNotice("음식을 버렸어요.", 1.5f);
        }
        else if (round.TryDiscardLitter())
        {
            effects.PlayTrash();
            string message = round.Waste.BinFill == 0 ? "봉투가 찼어요. 밖에 있는 쓰레기통에 버려요." :
                "통에 쓰레기를 모았어요  ·  " + round.Waste.BinFill + "/" + RestaurantWaste.BagCapacity;
            ShowNotice(message, 2.4f);
        }
        else if (round.TryTakeTrashBag())
        {
            effects.PlayTrash();
            ShowNotice("봉투를 들었어요. 밖에 있는 통으로 가요.", 2.4f);
        }
    }

    private bool CleanupHint(out Vector3 target, out string label)
    {
        if (nearby == DishwasherStation)
        {
            target = dishwasherPoint.position + Vector3.up * .42f;
            label = "접시 넣기";
        }
        else if (nearby == OutsideBagStation)
        {
            target = trashPoint.position + Vector3.up * .7f;
            label = "봉투 버리기";
        }
        else if (nearby == KitchenBinStation)
        {
            target = kitchenBinPoint.position + Vector3.up * .42f;
            label = round.HoldingLitter ? "쓰레기 넣기" : round.Held != RestaurantFood.None ? "음식 버리기" : "봉투 들기";
        }
        else
        {
            target = floorWaste[nearby - FirstLitterStation].transform.position + Vector3.up * .18f;
            label = "쓰레기 줍기";
        }
        return true;
    }

    private bool SpawnLitter(int table, RestaurantLitterKind kind)
    {
        if (!HasKitchenCleanup || kind == RestaurantLitterKind.None ||
            round.State != RestaurantRoundState.Playing && round.State != RestaurantRoundState.Closing)
            return false;
        Vector3 spot;
        // 실제 모델을 놓을 위치가 있어야 라운드에도 새 쓰레기 슬롯을 등록한다.
        if (!TryFindLitterSpot(tables[table], out spot) || round.TryDropLitter(kind) < 0)
            return false;
        var piece = kind == RestaurantLitterKind.Shards ? MakeShards() : CopyDish(litterModel, wasteDisplay);
        piece.transform.localScale *= 1.2f;
        piece.transform.position = spot;
        piece.SetActive(!sceneCamera.IsOutside);
        floorWaste.Add(piece);
        return true;
    }

    private bool TryFindLitterSpot(Table table, out Vector3 spot)
    {
        // 손님이 쓰레기를 떨어뜨릴 때 직원이 실제로 갈 수 있는 바닥 칸을 사용한다.
        if (litterRoutes == null && furnitureFloors != null && furnitureFloors.Length > 0)
            litterRoutes = new FurniturePlayerRoutes(this);

        Vector3 aisle = Vector3.ProjectOnPlane(table.interactionPoint.position - table.seatPoint.position, Vector3.up).normalized;
        if (aisle.sqrMagnitude < .01f)
            aisle = Vector3.back;
        Vector3 side = Vector3.Cross(Vector3.up, aisle);
        Vector3 center = table.interactionPoint.position + aisle * 1.34f + side * .42f;
        if (SearchLitterArea(center, aisle, side, out spot) ||
            SearchLitterArea(entranceInside.position + Vector3.forward * 1.20f, Vector3.forward, Vector3.right, out spot))
            return true;
        if (litterRoutes != null)
            foreach (Vector3 reached in litterRoutes.ReachedPositions)
                if (TryLitterFloorSpot(reached, out spot, true))
                    return true;
        return false;
    }

    private bool SearchLitterArea(Vector3 center, Vector3 forward, Vector3 side, out Vector3 spot)
    {
        if (TryLitterFloorSpot(center, out spot))
            return true;
        const float spacing = .48f;
        for (int ring = 1; ring <= 5; ring++)
            for (int x = -ring; x <= ring; x++)
                for (int z = -ring; z <= ring; z++)
                {
                    if (Mathf.Abs(x) != ring && Mathf.Abs(z) != ring)
                        continue;
                    if (TryLitterFloorSpot(center + spacing * (side * x + forward * z), out spot))
                        return true;
                }
        return false;
    }

    private bool TryLitterFloorSpot(Vector3 candidate, out Vector3 spot, bool onKnownRoute = false)
    {
        candidate.y = 0f;
        spot = candidate;
        if (sceneCamera.IsBeyondDoor(candidate - Vector3.forward * .35f))
            return false;
        for (int slot = 0; slot < floorWaste.Count; slot++)
            if (round.Waste.OnFloor(slot) && FlatDistanceSquared(candidate, floorWaste[slot].transform.position) < .18f)
                return false;

        // 수평에 가까운 실내 바닥을 맞혀야 하며, 바닥 가장자리와 주변 장애물도 피한다.
        RaycastHit floor;
        if (!Physics.Raycast(candidate + Vector3.up * .5f, Vector3.down, out floor, .8f, ~0, QueryTriggerInteraction.Ignore) ||
            !IsLitterFloor(floor.collider) || floor.normal.y < .9f ||
            !LitterHasFloorRoom(floor.collider, floor.point) || !LitterSpaceClear(floor.point))
            return false;
        if (!onKnownRoute && litterRoutes != null && !litterRoutes.Reaches(candidate, .24f))
            return false;
        spot = floor.point + Vector3.up * LitterFloorOffset;
        return true;
    }

    private bool IsLitterFloor(Collider candidate)
    {
        if (furnitureFloors != null && furnitureFloors.Length > 0)
            return System.Array.IndexOf(furnitureFloors, candidate) >= 0;
        return candidate.name == "Floor" || candidate.name == "Dining Wing Floor" ||
            candidate.name == "Grand Dining Floor" || candidate.name == "Lounge Floor";
    }

    private bool LitterHasFloorRoom(Collider floor, Vector3 point)
    {
        const float inset = .30f;
        if (furnitureFloors != null && furnitureFloors.Length > 0)
            return FurnitureFloorAt(point + Vector3.right * inset) && FurnitureFloorAt(point - Vector3.right * inset) &&
                FurnitureFloorAt(point + Vector3.forward * inset) && FurnitureFloorAt(point - Vector3.forward * inset);
        Bounds bounds = floor.bounds;
        return point.x - bounds.min.x >= inset && bounds.max.x - point.x >= inset &&
            point.z - bounds.min.z >= inset && bounds.max.z - point.z >= inset;
    }

    private bool LitterSpaceClear(Vector3 floor)
    {
        Vector3 scale = player.transform.lossyScale;
        float radius = Mathf.Max(.32f, player.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
        Vector3 sole = floor + Vector3.up * (radius + .045f);
        Vector3 head = floor + Vector3.up * Mathf.Max(sole.y - floor.y, player.height * Mathf.Abs(scale.y) - radius);
        int count = Physics.OverlapCapsuleNonAlloc(sole, head, radius, litterObstructions, ~0, QueryTriggerInteraction.Ignore);
        if (count == litterObstructions.Length)
            return false;
        for (int index = 0; index < count; index++)
        {
            var obstruction = litterObstructions[index];
            if (obstruction != player && !obstruction.transform.IsChildOf(player.transform))
                return false;
        }
        // 콜라이더가 없는 장식용 의자에는 렌더러 경계를 사용해 쓰레기가 가려지는지 확인한다.
        foreach (var table in tables)
            if (table.chair.gameObject.activeInHierarchy)
                foreach (var renderer in table.chair.GetComponentsInChildren<Renderer>())
                {
                    Bounds bounds = renderer.bounds;
                    Vector3 nearest = bounds.ClosestPoint(new Vector3(floor.x, bounds.center.y, floor.z));
                    if (FlatDistanceSquared(nearest, floor) < radius * radius)
                        return false;
                }
        return true;
    }

    private void SyncLitter()
    {
        // 라운드의 바닥 슬롯과 손에 든 상태를 모델 표시 여부에 반영한다.
        if (!HasKitchenCleanup)
            return;
        bool indoors = !sceneCamera.IsOutside;
        for (int slot = 0; slot < floorWaste.Count; slot++)
            floorWaste[slot].SetActive(indoors && round.Waste.OnFloor(slot));
        DisplayDish(carriedScraps, round.Waste.HeldLitter == RestaurantLitterKind.Scraps, heldPoint.position);
        DisplayDish(carriedShards, round.Waste.HeldLitter == RestaurantLitterKind.Shards, heldPoint.position);
        DisplayDish(carriedGarbageBag, round.Waste.HoldingBag, heldPoint.position + Vector3.down * .16f);
        Vector3 bagSpot = kitchenBinPoint.position + kitchenBinPoint.TransformDirection(new Vector3(.22f, 0f, .18f));
        bagSpot.y = .02f;
        DisplayDish(readyGarbageBag, indoors && round.Waste.BagsReady > 0, bagSpot);
    }

    private GameObject MakeBag(string name)
    {
        var bag = MakeWasteRoot(name);
        WasteShape(bag, PrimitiveType.Sphere, Vector3.up * .22f, new Vector3(.39f, .43f, .37f), Vector3.zero, bagMaterial);
        WasteShape(bag, PrimitiveType.Sphere, Vector3.up * .44f, new Vector3(.14f, .10f, .15f), new Vector3(14f, 0f, -12f), bagMaterial);
        WasteShape(bag, PrimitiveType.Cube, Vector3.up * .464f, new Vector3(.094f, .025f, .088f), Vector3.zero, shardsMaterial);
        return bag.gameObject;
    }

    private GameObject MakeShards()
    {
        var pieces = MakeWasteRoot("Broken ceramic plate");
        WasteShape(pieces, PrimitiveType.Cube, new Vector3(-.12f, .012f, .02f), new Vector3(.20f, .029f, .11f), new Vector3(4f, 28f, 9f), shardsMaterial);
        WasteShape(pieces, PrimitiveType.Cube, new Vector3(.09f, .034f, .025f), new Vector3(.17f, .032f, .12f), new Vector3(13f, -43f, 6f), shardsMaterial);
        WasteShape(pieces, PrimitiveType.Cube, new Vector3(.18f, .012f, -.09f), new Vector3(.09f, .024f, .067f), new Vector3(0f, 54f, 0f), shardsMaterial);
        return pieces.gameObject;
    }

    private Transform MakeWasteRoot(string name)
    {
        var item = new GameObject(name);
        item.transform.SetParent(wasteDisplay, false);
        item.SetActive(false);
        return item.transform;
    }

    private static void WasteShape(Transform root, PrimitiveType shape, Vector3 position, Vector3 scale, Vector3 angles, Material material)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.transform.SetParent(root, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localEulerAngles = angles;
        part.GetComponent<Collider>().enabled = false;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }
}
