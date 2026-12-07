using UnityEngine;
using UnityEngine.AI;

public sealed class RestaurantGuest : MonoBehaviour
{
    public RestaurantFood order;
    public NavMeshAgent agent;
    public Animator animator;
    public string guestName;
    public GameObject alternativeModel;
    [SerializeField] private float chairPullDistance = .34f;
    [SerializeField] private float streetWalkSpeed = 2.10f;
    [SerializeField] private float entranceWalkSpeed = 1.5f;

    // 대기열, 착석, 습격, 퇴장 중 어느 이동과 애니메이션을 실행할지 나타낸다.
    private enum Arrival
    {
        Outside, ApproachingQueue, WaitingInLine, Entering, WalkingToChair, SittingDown, Seated,
        Raiding, ReturningToDoor, ReturningOutside, StandingUp, WalkingToExit, Leaving, Departed
    }
    private Arrival arrival;
    private Vector3 sitStart;
    private Quaternion sitStartRotation;
    private float sitProgress;
    private Vector3 modelScale;
    private Quaternion modelRotation;
    private Quaternion modelToTable;
    private Transform chair;
    private Transform seat;
    private Vector3 chairRest;
    private Vector3 tableDirection;
    private Transform hips;
    private Vector3 hipOffset;
    private Transform leftThigh;
    private Transform rightThigh;
    private Transform skeletonHead;
    private Vector3 headForward;
    private Renderer[] modelRenderers;
    private int arrivalWaypoint;
    private bool modelVisible = true;
    private Vector3 currentTarget;
    private bool movingToTarget;
    private bool walking;

    // 인도를 걷기 시작한 손님부터 퇴장하기 전까지 화면과 출입문 연출의 대상으로 삼는다.
    public bool HasEntered { get { return arrival != Arrival.Outside && !HasDeparted; } }
    public bool HasDeparted { get { return arrival == Arrival.Departed; } }
    public bool HasLeftTable { get { return arrival == Arrival.WalkingToExit || IsWalkingOut || HasDeparted; } }
    public bool IsSeated { get { return arrival == Arrival.Seated; } }
    public bool IsSittingDown { get { return arrival == Arrival.SittingDown; } }
    public string GuestName { get { return string.IsNullOrEmpty(guestName) ? (order == RestaurantFood.Bread ? "슬라임" : "해골") : guestName; } }
    internal bool IsWaitingInLine { get { return arrival == Arrival.WaitingInLine; } }
    internal bool IsWalkingIn { get { return arrival == Arrival.Entering || arrival == Arrival.ApproachingQueue; } }
    internal bool IsWalkingOut { get { return arrival == Arrival.Leaving; } }

    public void RememberSeat(Transform assignedChair, Transform assignedSeat, Transform dish)
    {
        AssignSeat(assignedChair, assignedSeat, dish);
        modelScale = animator.transform.localScale;
        modelRotation = animator.transform.localRotation;
        modelRenderers = alternativeModel == null ? animator.GetComponentsInChildren<Renderer>(true) :
            alternativeModel.GetComponentsInChildren<Renderer>(true);
        Vector3 modelForward;
        if (order == RestaurantFood.Soup)
        {
            hips = animator.transform.Find("SkeletonArmature/Hips");
            leftThigh = hips.Find("L.UpperLeg");
            rightThigh = hips.Find("R.UpperLeg");
            hipOffset = transform.InverseTransformPoint(hips.position);
            // FBX 모델의 앞쪽은 모델 루트의 축을 따르지만, 골반 뼈는 좌우가 반전된 축을 쓴다.
            modelForward = animator.transform.forward;
            foreach (var joint in hips.GetComponentsInChildren<Transform>(true))
                if (joint.name == "Head")
                {
                    skeletonHead = joint;
                    headForward = joint.InverseTransformDirection(modelForward);
                    break;
                }
        }
        else
        {
            var head = animator.transform.Find("Armature/Root/Body/Neck/Head");
            var eyes = (head.Find("LeftEye").position + head.Find("RightEye").position) * .5f;
            modelForward = eyes - head.position;
        }
        modelForward = transform.InverseTransformDirection(modelForward);
        modelForward.y = 0f;
        modelToTable = Quaternion.Inverse(Quaternion.LookRotation(modelForward)) * modelRotation;
    }

    internal void AssignSeat(Transform assignedChair, Transform assignedSeat, Transform dish)
    {
        // 가구를 옮긴 뒤에도 의자의 기준 위치와 식탁을 향하는 방향을 다시 계산한다.
        chair = assignedChair;
        seat = assignedSeat;
        chairRest = chair.position;
        tableDirection = dish.position - seat.position;
        tableDirection.y = 0f;
        tableDirection.Normalize();
    }

    public void LeaveRestaurant(Transform approach, Transform entranceInside, Transform[] outdoorRoute)
    {
        switch (arrival)
        {
            case Arrival.Seated:
                sitStart = transform.position;
                arrival = Arrival.StandingUp;
                break;
            case Arrival.StandingUp:
                sitProgress = Mathf.Clamp01(sitProgress - Time.deltaTime / 1.05f);
                float rise = Mathf.SmoothStep(0f, 1f, 1f - sitProgress);
                chair.position = chairRest - tableDirection * (.65f * chairPullDistance * Mathf.Sin(Mathf.PI * rise));
                transform.position = Vector3.Lerp(sitStart, approach.position, rise);
                if (sitProgress <= 0f)
                {
                    chair.position = chairRest;
                    animator.transform.localRotation = modelRotation;
                    animator.transform.localScale = modelScale;
                    agent.enabled = true;
                    agent.Warp(approach.position);
                    arrival = Arrival.WalkingToExit;
                }
                break;
            case Arrival.WalkingToExit:
                if (IsNear(entranceInside.position))
                {
                    // 실내 경로를 끝내면 에이전트를 끄고 실외 경유점을 직접 따라간다.
                    Stop();
                    agent.enabled = false;
                    animator.Play("Walk", 0, 0f);
                    arrivalWaypoint = 0;
                    arrival = Arrival.Leaving;
                }
                else
                    GoTo(entranceInside.position);
                break;
            case Arrival.Leaving:
                Vector3 destination = outdoorRoute[arrivalWaypoint].position;
                Face(destination);
                float speed = arrivalWaypoint == 0 ? entranceWalkSpeed : streetWalkSpeed;
                transform.position = Vector3.MoveTowards(transform.position, destination, Time.deltaTime * speed);
                if (transform.position != destination)
                    break;
                arrivalWaypoint++;
                if (arrivalWaypoint == outdoorRoute.Length)
                {
                    animator.gameObject.SetActive(false);
                    arrival = Arrival.Departed;
                }
                break;
        }
    }

    public void ResetGuest(Transform entranceStart)
    {
        Stop();
        agent.enabled = false;
        chair.position = chairRest;
        arrival = Arrival.Outside;
        arrivalWaypoint = 0;
        sitProgress = 0f;
        ShowMealMotion(0f);
        transform.position = entranceStart.position;
        transform.rotation = entranceStart.rotation;
        animator.transform.localScale = modelScale;
        animator.transform.localRotation = modelRotation;
        animator.gameObject.SetActive(false);
    }

    public void MoveToSeat(bool mayEnter, Transform[] entrancePath, Transform approach)
    {
        switch (arrival)
        {
            case Arrival.Outside:
                if (mayEnter)
                {
                    animator.gameObject.SetActive(true);
                    animator.Play("Walk", 0, 0f);
                    arrival = Arrival.Entering;
                }
                break;
            case Arrival.WaitingInLine:
                arrivalWaypoint = 1;
                arrival = Arrival.Entering;
                animator.Play("Walk", 0, 0f);
                break;
            case Arrival.Entering:
                Vector3 destination = entrancePath[arrivalWaypoint].position;
                Face(destination);
                float speed = arrivalWaypoint == 0 ? streetWalkSpeed : entranceWalkSpeed;
                transform.position = Vector3.MoveTowards(transform.position, destination, Time.deltaTime * speed);
                if (transform.position != destination)
                    break;
                arrivalWaypoint++;
                if (arrivalWaypoint == entrancePath.Length)
                {
                    // 입구 마지막 경유점에서만 NavMesh 이동으로 넘긴다.
                    agent.enabled = true;
                    agent.Warp(destination);
                    arrival = Arrival.WalkingToChair;
                }
                break;
            case Arrival.WalkingToChair:
                if (IsNear(approach.position))
                {
                    Stop();
                    agent.enabled = false;
                    sitStart = transform.position;
                    sitStartRotation = transform.rotation;
                    arrival = Arrival.SittingDown;
                }
                else
                    GoTo(approach.position);
                break;
            case Arrival.SittingDown:
                SitDown();
                break;
        }
    }

    internal void MoveToQueue(bool mayEnter, Transform streetTurn, Transform outsideDoor, Transform insideDoor, Vector3 waitingPoint)
    {
        switch (arrival)
        {
            case Arrival.Outside:
                if (!mayEnter)
                    return;
                animator.gameObject.SetActive(true);
                animator.Play("Walk", 0, 0f);
                arrival = Arrival.ApproachingQueue;
                break;
            case Arrival.ApproachingQueue:
                if (arrivalWaypoint == 0)
                {
                    if (WalkOutside(streetTurn.position, streetWalkSpeed * .74f))
                        arrivalWaypoint++;
                }
                else if (WalkOutside(waitingPoint, entranceWalkSpeed))
                    WaitAtDoor(outsideDoor);
                break;
            case Arrival.ReturningToDoor:
                if (WalkInside(insideDoor.position))
                {
                    agent.enabled = false;
                    animator.Play("Walk", 0, 0f);
                    arrivalWaypoint = 0;
                    arrival = Arrival.ReturningOutside;
                }
                break;
            case Arrival.ReturningOutside:
                if (arrivalWaypoint == 0)
                {
                    if (WalkOutside(outsideDoor.position, entranceWalkSpeed))
                        arrivalWaypoint++;
                }
                else if (WalkOutside(waitingPoint, entranceWalkSpeed))
                    WaitAtDoor(outsideDoor);
                break;
            case Arrival.WaitingInLine:
                if (!WalkOutside(waitingPoint, entranceWalkSpeed))
                    UpdateAnimation(true);
                else
                    WaitAtDoor(outsideDoor);
                break;
        }
    }

    private void WaitAtDoor(Transform door)
    {
        bool justArrived = arrival != Arrival.WaitingInLine;
        arrival = Arrival.WaitingInLine;
        Face(door.position);
        UpdateAnimation(false);
        if (justArrived)
            ReturnToIdle();
    }

    private bool WalkOutside(Vector3 destination, float speed)
    {
        Face(destination);
        transform.position = Vector3.MoveTowards(transform.position, destination, Time.deltaTime * speed);
        return transform.position == destination;
    }

    internal bool WalkInside(Vector3 destination)
    {
        if (!IsNear(destination))
        {
            GoTo(destination);
            return false;
        }
        Stop();
        return true;
    }

    internal void LeaveSeat(Transform approach)
    {
        Stop();
        chair.position = chairRest;
        animator.transform.localScale = modelScale;
        animator.transform.localRotation = modelRotation;
        sitProgress = 0f;
        agent.enabled = true;
        agent.Warp(approach.position);
        arrival = Arrival.Raiding;
    }

    internal bool EnterForRaid(Transform outsideDoor, Transform insideDoor)
    {
        // 줄을 이탈한 손님도 문 안쪽에 도착한 뒤에 실내 NavMesh를 사용한다.
        if (arrival == Arrival.Raiding)
            return true;
        if (arrival == Arrival.WaitingInLine)
        {
            arrivalWaypoint = 0;
            arrival = Arrival.Entering;
            animator.Play("Walk", 0, 0f);
        }
        if (arrivalWaypoint == 0)
        {
            if (WalkOutside(outsideDoor.position, entranceWalkSpeed))
                arrivalWaypoint++;
            return false;
        }
        if (!WalkOutside(insideDoor.position, entranceWalkSpeed))
            return false;
        agent.enabled = true;
        agent.Warp(insideDoor.position);
        arrival = Arrival.Raiding;
        return true;
    }

    internal void ReturnToQueue()
    {
        arrival = agent.enabled && agent.isOnNavMesh ? Arrival.ReturningToDoor : Arrival.ReturningOutside;
        arrivalWaypoint = 0;
    }
    internal void ReturnToSeat() { arrival = Arrival.WalkingToChair; }

    private void SitDown()
    {
        // 의자를 먼저 빼고 손님이 앉은 뒤 다시 밀어 넣는다.
        sitProgress = Mathf.Clamp01(sitProgress + Time.deltaTime / .95f);
        float pull = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .3f, sitProgress));
        float push = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1f, sitProgress));
        chair.position = chairRest - tableDirection * (chairPullDistance * (pull - push));
        float progress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .75f, sitProgress));
        Quaternion facing = Quaternion.LookRotation(tableDirection);
        var restingPosition = seat.position + Vector3.up * .035f - facing * hipOffset;
        transform.rotation = Quaternion.Slerp(sitStartRotation, facing, progress);
        transform.position = Vector3.Lerp(sitStart, restingPosition, progress);
        if (order == RestaurantFood.Bread)
            transform.position += Vector3.up * (.16f * Mathf.Sin(Mathf.PI * progress));
        if (sitProgress >= 1f)
            arrival = Arrival.Seated;
    }

    private void LateUpdate()
    {
        // Animator가 갱신한 뒤 뼈 자세와 엉덩이 위치를 의자에 맞춰 보정한다.
        if (!IsSittingDown && !IsSeated && arrival != Arrival.StandingUp)
            return;
        float bend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .75f, sitProgress));
        animator.transform.localRotation = Quaternion.Slerp(modelRotation, modelToTable, bend);
        if (IsSeated && mealNod > 0f)
            animator.transform.rotation = Quaternion.AngleAxis(mealNod * 10f, transform.right) * animator.transform.rotation;
        if (order == RestaurantFood.Soup)
        {
            AlignSeatedHead(bend);
            BendLeg(leftThigh, bend);
            BendLeg(rightThigh, bend);
            if (IsSeated)
                transform.position += seat.position + Vector3.up * .06f - hips.position;
        }
        else
            animator.transform.localScale = Vector3.Scale(modelScale,
                Vector3.Lerp(Vector3.one, new Vector3(.92f, .72f, .92f), bend));
    }

    internal void SetModelVisible(bool visible)
    {
        if (modelVisible == visible)
            return;
        modelVisible = visible;
        foreach (var renderer in modelRenderers)
            renderer.enabled = visible;
    }

    private void AlignSeatedHead(float bend)
    {
        if (skeletonHead == null)
            return;
        Vector3 facing = skeletonHead.TransformDirection(headForward);
        facing.y = 0f;
        if (facing.sqrMagnitude > .001f)
        {
            float turn = Mathf.Atan2(Vector3.Cross(facing, tableDirection).y,
                Vector3.Dot(facing, tableDirection)) * Mathf.Rad2Deg;
            skeletonHead.rotation = Quaternion.AngleAxis(turn * bend, Vector3.up) * skeletonHead.rotation;
        }
    }

    private void BendLeg(Transform thigh, float bend)
    {
        Transform shin = thigh.GetChild(0);
        Transform foot = shin.GetChild(0);
        Quaternion turn = Quaternion.FromToRotation(shin.position - thigh.position, transform.forward);
        thigh.rotation = Quaternion.Slerp(Quaternion.identity, turn, bend) * thigh.rotation;
        turn = Quaternion.FromToRotation(foot.position - shin.position, Vector3.down);
        shin.rotation = Quaternion.Slerp(Quaternion.identity, turn, bend) * shin.rotation;
    }

    private float mealNod;

    public void ShowMealMotion(float seconds)
    {
        float nod = Mathf.Sin(seconds * 14f);
        mealNod = nod * nod;
    }

    public void GoTo(Vector3 destination)
    {
        // 같은 목적지로 걷는 동안에는 에이전트에 새 경로를 계속 요청하지 않는다.
        if (!agent.isOnNavMesh)
            return;
        if (!movingToTarget || (currentTarget - destination).sqrMagnitude > .01f)
        {
            movingToTarget = agent.SetDestination(destination);
            currentTarget = destination;
        }
        UpdateAnimation(agent.velocity.sqrMagnitude > .03f);
    }

    public bool IsNear(Vector3 target)
    {
        var offset = transform.position - target;
        offset.y = 0;
        return offset.sqrMagnitude < .42f * .42f;
    }

    public void Face(Vector3 target)
    {
        var direction = target - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > .001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    public void Stop()
    {
        if (agent.enabled && agent.isOnNavMesh)
            agent.ResetPath();
        movingToTarget = false;
        UpdateAnimation(false);
    }

    public void BiteTable()
    {
        ShowMealMotion(0f);
        Stop();
        animator.Play("Bite", 0, 0f);
    }

    public void ReturnToIdle()
    {
        animator.Play("Idle", 0, 0f);
    }

    private void UpdateAnimation(bool shouldWalk)
    {
        if (walking == shouldWalk)
            return;
        walking = shouldWalk;
        animator.CrossFade(walking ? "Walk" : "Idle", .12f);
    }
}
