using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed partial class HungryGuestsGame
{
    // 가구의 루트 아래에 상호작용 지점을 두어 이동과 회전을 함께 적용한다.
    [System.Serializable]
    public sealed class Furniture
    {
        public string id;
        public Transform root;
        public Vector3 footprint;
        public Transform servicePoint;
    }

    private struct FurniturePose
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        public FurniturePose(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        public FurniturePose(Transform source) : this(source.position, source.rotation) { }

        public bool Matches(Transform target)
        {
            return target.position == Position && Quaternion.Angle(target.rotation, Rotation) < .1f;
        }

        public void Apply(Transform target)
        {
            bool turned = Quaternion.Angle(target.rotation, Rotation) >= .1f;
            target.position = Position;
            target.rotation = Rotation;
            if (!turned)
                return;
            // 제자리 회전은 이동 임곗값에 걸리지 않아 NavMesh 장애물을 다시 활성화한다.
            var obstacle = target.GetComponent<NavMeshObstacle>();
            if (obstacle != null && obstacle.enabled)
            {
                obstacle.enabled = false;
                obstacle.enabled = true;
            }
        }
    }

    public Furniture[] movableFurniture;
    public Collider[] furnitureFloors;

    private const KeyCode FurnitureKey = KeyCode.Tab;
    private const KeyCode RotateFurnitureKey = KeyCode.F2;
    // 같은 실행에서 다음 영업일 씬으로 넘어가도 확정한 배치를 가구 ID로 불러온다.
    private static readonly Dictionary<string, FurniturePose> furnitureLayout = new Dictionary<string, FurniturePose>();
    private Furniture furniturePreview;
    private Vector3 furnitureDestination;
    private Quaternion furnitureRotation;
    private GameObject furnitureOutline;
    private Transform furnitureFrontEdge;
    private Material furnitureOutlineMaterial;
    private Material furnitureEdgeMaterial;
    private Coroutine furnitureCheck;
    private string furnitureMessage;
    private float furnitureMessageUntil;

    internal bool FurniturePlacementActive { get { return furniturePreview != null || furnitureCheck != null; } }
    internal string FurnitureStatus { get { return Time.time < furnitureMessageUntil ? furnitureMessage : null; } }

    public static void ClearFurnitureLayout() { furnitureLayout.Clear(); }

    private void RestoreFurnitureLayout()
    {
        if (movableFurniture != null && furnitureLayout.Count > 0)
            furnitureCheck = StartCoroutine(ApplySavedFurniture());
    }

    private IEnumerator ApplySavedFurniture()
    {
        // 자리를 맞바꾼 가구가 원래 위치에 막히지 않도록 저장 위치를 먼저 한꺼번에 적용한다.
        var pending = new List<Furniture>();
        var original = new Dictionary<Furniture, FurniturePose>();
        foreach (var piece in movableFurniture)
        {
            FurniturePose destination;
            if (!furnitureLayout.TryGetValue(piece.id, out destination) || destination.Matches(piece.root))
                continue;
            pending.Add(piece);
            original.Add(piece, new FurniturePose(piece.root));
            destination.Apply(piece.root);
        }
        yield return null;
        yield return null;

        // 원래 위치로 돌린 가구가 남은 배치와 새로 겹칠 수 있으므로 안정될 때까지 다시 검사한다.
        var group = new List<Furniture>(pending);
        int restored;
        do
        {
            restored = 0;
            for (int index = group.Count - 1; index >= 0; index--)
            {
                var piece = group[index];
                if (FurnitureFits(piece, piece.root.position, piece.root.rotation))
                    continue;
                original[piece].Apply(piece.root);
                group.RemoveAt(index);
                restored++;
            }
            if (restored > 0)
            {
                yield return null;
                yield return null;
            }
        }
        while (restored > 0 && group.Count > 0);

        if (group.Count > 0 && FurnitureRoutesReachable())
        {
            foreach (var piece in group)
                pending.Remove(piece);
        }
        else if (group.Count > 0)
        {
            foreach (var piece in group)
                original[piece].Apply(piece.root);
            yield return null;
            yield return null;
        }

        if (pending.Count > 0)
        {
            // 식당 확장으로 일괄 복원이 막혔다면 새 구조에 맞는 가구부터 개별 복원한다.
            bool moved;
            do
            {
                moved = false;
                for (int index = 0; index < pending.Count;)
                {
                    var piece = pending[index];
                    var destination = furnitureLayout[piece.id];
                    if (FurnitureFits(piece, destination.Position, destination.Rotation))
                    {
                        destination.Apply(piece.root);
                        yield return null;
                        yield return null;
                        if (FurnitureRoutesReachable())
                        {
                            pending.RemoveAt(index);
                            moved = true;
                            continue;
                        }
                        original[piece].Apply(piece.root);
                        yield return null;
                        yield return null;
                    }
                    index++;
                }
            }
            while (moved && pending.Count > 0);
        }
        RefreshFurniturePositions();
        furnitureCheck = null;
    }

    private bool UpdateFurniturePlacement()
    {
        // Tab을 누른 동안에는 윤곽만 움직이고, 상호작용 키를 눌러야 실제 배치를 검사한다.
        if (furniturePreview != null)
        {
            if (!Input.GetKey(FurnitureKey) || sceneCamera.IsOutside || !round.HasFreeHands)
            {
                CancelFurniturePreview();
                return true;
            }

            var direction = new Vector3(Axis(RestaurantAction.Right, RestaurantAction.Left), 0f,
                Axis(RestaurantAction.Up, RestaurantAction.Down));
            furnitureDestination += Vector3.ClampMagnitude(direction, 1f) * (2.2f * Time.deltaTime);
            if (Input.GetKeyDown(RotateFurnitureKey))
                furnitureRotation = Quaternion.AngleAxis(90f, Vector3.up) * furnitureRotation;
            var fits = FurnitureFits(furniturePreview, furnitureDestination, furnitureRotation);
            ShowFurnitureOutline(furniturePreview, furnitureDestination, furnitureRotation, fits);
            ShowFurnitureMessage(fits ? "F2 회전 · " + HungryGuestsSettings.KeyName(RestaurantAction.Interact) + " 배치 · Tab 놓아서 취소" :
                "겹치지 않는 실내 바닥으로 옮기자. · F2 회전 · Tab 놓아서 취소", .2f);
            if (fits && HungryGuestsSettings.Pressed(RestaurantAction.Interact))
            {
                var piece = furniturePreview;
                CancelFurniturePreview();
                TryPlaceFurniture(piece, furnitureDestination, furnitureRotation);
            }
            return true;
        }

        if (!Input.GetKeyDown(FurnitureKey) || !round.HasFreeHands || sceneCamera.IsOutside || movableFurniture == null)
            return false;
        furniturePreview = NearbyFurniture();
        if (furniturePreview == null)
            return false;
        if (hasKitchen)
            UpdateCooking(false, false, 0f);
        nearby = -1;
        furnitureDestination = furniturePreview.root.position;
        furnitureRotation = furniturePreview.root.rotation;
        ShowFurnitureOutline(furniturePreview, furnitureDestination, furnitureRotation, true);
        ShowFurnitureMessage("이동 키로 옮기기 · F2 회전 · " + HungryGuestsSettings.KeyName(RestaurantAction.Interact) + " 배치", .2f);
        return true;
    }

    private bool TryPlaceFurniture(Furniture piece, Vector3 destination, Quaternion rotation)
    {
        if (piece == null || furnitureCheck != null || round.State != RestaurantRoundState.Waiting ||
            sceneCamera.IsOutside || !round.HasFreeHands || !FurnitureFits(piece, destination, rotation))
            return false;
        ShowFurnitureMessage("통로를 확인하는 중…", 1.5f);
        furnitureCheck = StartCoroutine(ConfirmFurniture(piece, new FurniturePose(destination, rotation)));
        return true;
    }

    private Furniture NearbyFurniture()
    {
        Furniture closest = null;
        float nearest = 1.35f * 1.35f;
        var position = player.transform.position;
        foreach (var piece in movableFurniture)
        {
            var bounds = new Bounds(piece.root.position, FurnitureFootprint(piece, piece.root.rotation));
            var distance = FlatDistanceSquared(position, bounds.ClosestPoint(position));
            if (distance >= nearest)
                continue;
            nearest = distance;
            closest = piece;
        }
        return closest;
    }

    private IEnumerator ConfirmFurniture(Furniture piece, FurniturePose destination)
    {
        var original = new FurniturePose(piece.root);
        destination.Apply(piece.root);
        // Unity 5.6에서 장애물 이동이 NavMesh에 반영될 때까지 두 프레임 기다린다.
        yield return null;
        yield return null;
        if (FurnitureRoutesReachable())
        {
            furnitureLayout[piece.id] = destination;
            ShowFurnitureMessage("가구를 옮겼다.", 1.5f);
        }
        else
        {
            original.Apply(piece.root);
            ShowFurnitureMessage("손님이나 직원의 통로를 비워 두자.", 2f);
            yield return null;
            yield return null;
        }
        RefreshFurniturePositions();
        furnitureCheck = null;
    }

    private void RefreshFurniturePositions()
    {
        for (int index = 0; index < guests.Length; index++)
        {
            var table = tables[index % tables.Length];
            guests[index].AssignSeat(table.chair, table.seatPoint, table.dishPoint);
        }
        nearby = FindNearbyStation();
        SyncDishes();
    }

    private static Vector3 FurnitureFootprint(Furniture piece, Quaternion rotation)
    {
        // 회전한 가구의 가로와 세로를 월드 X/Z 축에 투영해 바닥 검사 범위를 구한다.
        var width = rotation * (Vector3.right * piece.footprint.x);
        var depth = rotation * (Vector3.forward * piece.footprint.z);
        return new Vector3(Mathf.Abs(width.x) + Mathf.Abs(depth.x), piece.footprint.y,
            Mathf.Abs(width.z) + Mathf.Abs(depth.z));
    }

    private bool FurnitureFits(Furniture piece, Vector3 destination, Quaternion rotation)
    {
        var half = FurnitureFootprint(piece, rotation) * .5f;
        if (furnitureFloors == null)
            return false;
        var doorway = entranceInside.position - destination;
        if (Mathf.Abs(doorway.x) < half.x + .50f && Mathf.Abs(doorway.z) < half.z + .48f)
            return false;
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                if (!FurnitureFloorAt(destination + new Vector3(x * (half.x + .06f), 0f, z * (half.z + .06f))))
                    return false;

        // 겹침 검사를 바닥보다 위에서 수행해 이웃한 바닥 콜라이더가 걸리지 않게 한다.
        foreach (var hit in Physics.OverlapBox(destination + Vector3.up * .58f,
            new Vector3(piece.footprint.x * .5f + .035f, .45f, piece.footprint.z * .5f + .035f), rotation, ~0,
            QueryTriggerInteraction.Ignore))
            if (hit.transform != piece.root && !hit.transform.IsChildOf(piece.root))
                return false;

        // 콜라이더가 없는 의자와 가구도 가구별 바닥 점유 범위로 겹침을 검사한다.
        foreach (var other in movableFurniture)
        {
            if (other == piece)
                continue;
            var span = half + FurnitureFootprint(other, other.root.rotation) * .5f;
            var difference = other.root.position - destination;
            if (Mathf.Abs(difference.x) < span.x + .05f && Mathf.Abs(difference.z) < span.z + .05f)
                return false;
        }
        return true;
    }

    private bool FurnitureFloorAt(Vector3 position)
    {
        foreach (var floor in furnitureFloors)
        {
            var bounds = floor.bounds;
            if (position.x >= bounds.min.x && position.x <= bounds.max.x &&
                position.z >= bounds.min.z && position.z <= bounds.max.z)
                return true;
        }
        return false;
    }

    private bool FurnitureRoutesReachable()
    {
        // 손님 경로는 입구부터 각 식탁의 접근점까지 NavMesh에서 이어져야 한다.
        NavMeshHit entrance;
        if (!NavMesh.SamplePosition(entranceInside.position, out entrance, .42f, NavMesh.AllAreas))
            return false;
        var route = new NavMeshPath();
        foreach (var table in tables)
            if (!FurnitureRoute(entrance.position, table.guestPoint.position, .38f, route))
                return false;
        var playerRoutes = new FurniturePlayerRoutes(this);
        foreach (var table in tables)
            if (!playerRoutes.Reaches(table.interactionPoint))
                return false;
        foreach (var stations in new[] { pickupPoints, ingredientPoints, recipeFinishingPoints, extraFoodShelves })
            if (stations != null)
                foreach (var point in stations)
                    if (!playerRoutes.Reaches(point))
                        return false;
        return playerRoutes.Reaches(foodShelf) && playerRoutes.Reaches(closePoint) &&
            playerRoutes.Reaches(dishwasherPoint) && playerRoutes.Reaches(kitchenBinPoint) &&
            (sceneCamera.IsOutside || playerRoutes.Reaches(player.transform.position, .50f));
    }

    private static bool FurnitureRoute(Vector3 entrance, Vector3 destination, float radius, NavMeshPath route)
    {
        destination.y = entrance.y;
        NavMeshHit target;
        return NavMesh.SamplePosition(destination, out target, radius, NavMesh.AllAreas) &&
            NavMesh.CalculatePath(entrance, target.position, NavMesh.AllAreas, route) &&
            route.status == NavMeshPathStatus.PathComplete;
    }

    // 직원은 손님보다 좁은 CharacterController로 이동하므로 별도의 캡슐 검사로 통로를 확인한다.
    private sealed class FurniturePlayerRoutes
    {
        private const float Spacing = .22f;
        private readonly HungryGuestsGame game;
        private readonly List<Vector3> reached = new List<Vector3>();
        private readonly Collider[] hits = new Collider[12];
        private readonly Vector3 origin;
        private readonly int width;
        private readonly int depth;
        private readonly float radius;
        private readonly float bottom;
        private readonly float top;

        internal FurniturePlayerRoutes(HungryGuestsGame game)
        {
            this.game = game;
            if (game.furnitureFloors.Length == 0)
                return;
            Bounds bounds = game.furnitureFloors[0].bounds;
            foreach (var floor in game.furnitureFloors)
                bounds.Encapsulate(floor.bounds);
            origin = bounds.min + new Vector3(Spacing * .5f, 0f, Spacing * .5f);
            width = Mathf.CeilToInt(bounds.size.x / Spacing);
            depth = Mathf.CeilToInt(bounds.size.z / Spacing);

            var controller = game.player;
            var scale = controller.transform.lossyScale;
            float verticalScale = Mathf.Abs(scale.y);
            float horizontalScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float skin = controller.skinWidth * horizontalScale;
            radius = Mathf.Max(.10f, controller.radius * horizontalScale - skin * .5f);
            float halfHeight = controller.height * verticalScale * .5f;
            float center = game.entranceInside.position.y + controller.center.y * verticalScale;
            bottom = Mathf.Max(.07f, center - halfHeight + .06f) + radius;
            top = Mathf.Max(bottom, center + halfHeight - radius - .035f);
            Explore(game.entranceInside.position);
        }

        internal IEnumerable<Vector3> ReachedPositions { get { return reached; } }

        internal bool Reaches(Transform point)
        {
            return point == null || Reaches(point.position, 1.25f);
        }

        internal bool Reaches(Vector3 point, float range)
        {
            foreach (var position in reached)
                if (FlatDistanceSquared(position, point) <= range * range)
                    return true;
            return false;
        }

        private void Explore(Vector3 entrance)
        {
            // 입구에 가장 가까운 통과 가능 칸에서 시작해 상하좌우로 이어진 바닥 칸을 찾는다.
            var frontier = new Queue<int>();
            var visited = new bool[width * depth];
            int startX = Mathf.RoundToInt((entrance.x - origin.x) / Spacing);
            int startZ = Mathf.RoundToInt((entrance.z - origin.z) / Spacing);
            int seed = -1;
            float nearest = .50f * .50f;
            for (int z = Mathf.Max(0, startZ - 3); z <= Mathf.Min(depth - 1, startZ + 3); z++)
                for (int x = Mathf.Max(0, startX - 3); x <= Mathf.Min(width - 1, startX + 3); x++)
                {
                    Vector3 position = Position(x, z);
                    float distance = FlatDistanceSquared(position, entrance);
                    if (distance >= nearest || !CanStand(position))
                        continue;
                    nearest = distance;
                    seed = z * width + x;
                }
            if (seed < 0)
                return;
            visited[seed] = true;
            frontier.Enqueue(seed);
            while (frontier.Count > 0)
            {
                int current = frontier.Dequeue();
                int x = current % width;
                int z = current / width;
                reached.Add(Position(x, z));
                Visit(x + 1, z, visited, frontier);
                Visit(x - 1, z, visited, frontier);
                Visit(x, z + 1, visited, frontier);
                Visit(x, z - 1, visited, frontier);
            }
        }

        private void Visit(int x, int z, bool[] visited, Queue<int> frontier)
        {
            if (x < 0 || x >= width || z < 0 || z >= depth)
                return;
            int index = z * width + x;
            if (visited[index])
                return;
            visited[index] = true;
            if (CanStand(Position(x, z)))
                frontier.Enqueue(index);
        }

        private Vector3 Position(int x, int z)
        {
            return new Vector3(origin.x + x * Spacing, 0f, origin.z + z * Spacing);
        }

        private bool CanStand(Vector3 position)
        {
            if (!game.FurnitureFloorAt(position))
                return false;
            int count = Physics.OverlapCapsuleNonAlloc(position + Vector3.up * bottom, position + Vector3.up * top,
                radius, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int index = 0; index < count; index++)
            {
                var hit = hits[index];
                if (hit != game.player && !hit.transform.IsChildOf(game.player.transform) &&
                    !Physics.GetIgnoreLayerCollision(game.player.gameObject.layer, hit.gameObject.layer))
                    return false;
            }
            return true;
        }
    }

    private void ShowFurnitureOutline(Furniture piece, Vector3 position, Quaternion rotation, bool fits)
    {
        if (furnitureOutline == null)
        {
            furnitureOutline = GameObject.CreatePrimitive(PrimitiveType.Cube);
            furnitureOutline.name = "Furniture placement marker";
            furnitureOutline.GetComponent<Collider>().enabled = false;
            var shader = Shader.Find("Standard");
            furnitureOutlineMaterial = new Material(shader);
            furnitureOutline.GetComponent<Renderer>().sharedMaterial = furnitureOutlineMaterial;

            var front = GameObject.CreatePrimitive(PrimitiveType.Cube);
            front.name = "Furniture service edge";
            front.GetComponent<Collider>().enabled = false;
            furnitureEdgeMaterial = new Material(shader) { color = new Color(.98f, .80f, .43f) };
            front.GetComponent<Renderer>().sharedMaterial = furnitureEdgeMaterial;
            furnitureFrontEdge = front.transform;
            furnitureFrontEdge.SetParent(furnitureOutline.transform, false);
            furnitureFrontEdge.localScale = new Vector3(.76f, .48f, .075f);
        }
        furnitureOutline.SetActive(true);
        furnitureOutline.transform.position = position + Vector3.up * .025f;
        furnitureOutline.transform.rotation = rotation;
        furnitureOutline.transform.localScale = new Vector3(piece.footprint.x, .025f, piece.footprint.z);
        furnitureOutlineMaterial.color = fits ? new Color(.34f, .68f, .39f) : new Color(.72f, .29f, .24f);

        var direction = piece.servicePoint == null ? Vector3.forward :
            piece.root.InverseTransformPoint(piece.servicePoint.position);
        bool sideEdge = Mathf.Abs(direction.x) / piece.footprint.x > Mathf.Abs(direction.z) / piece.footprint.z;
        furnitureFrontEdge.localPosition = sideEdge ? new Vector3(.44f * Mathf.Sign(direction.x), .67f, 0f) :
            new Vector3(0f, .67f, .44f * Mathf.Sign(direction.z));
        furnitureFrontEdge.localRotation = sideEdge ? Quaternion.AngleAxis(90f, Vector3.up) : Quaternion.identity;
    }

    private void CancelFurniturePreview()
    {
        furniturePreview = null;
        furnitureMessageUntil = 0f;
        if (furnitureOutline != null)
            furnitureOutline.SetActive(false);
    }

    private void ShowFurnitureMessage(string text, float duration)
    {
        furnitureMessage = text;
        furnitureMessageUntil = Time.time + duration;
    }

    private void DisposeFurnitureOutline()
    {
        if (furnitureOutline != null)
            Destroy(furnitureOutline);
        if (furnitureOutlineMaterial != null)
            Destroy(furnitureOutlineMaterial);
        if (furnitureEdgeMaterial != null)
            Destroy(furnitureEdgeMaterial);
    }
}
