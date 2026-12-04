using UnityEngine;
using UnityEngine.AI;

public sealed class RestaurantGuest : MonoBehaviour
{
    public RestaurantFood order;
    public NavMeshAgent agent;
    public Animator animator;

    private Vector3 startingPoint;
    private Quaternion startingRotation;
    private Vector3 currentTarget;
    private bool movingToTarget;
    private bool walking;

    public void RememberStart()
    {
        startingPoint = transform.position;
        startingRotation = transform.rotation;
    }

    public void ResetGuest()
    {
        agent.Warp(startingPoint);
        transform.rotation = startingRotation;
        Stop();
        animator.Play("Idle", 0, 0f);
    }

    public void GoTo(Vector3 destination)
    {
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

    public void Stop()
    {
        if (agent.isOnNavMesh)
            agent.ResetPath();
        movingToTarget = false;
        UpdateAnimation(false);
    }

    public void BiteTable()
    {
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
