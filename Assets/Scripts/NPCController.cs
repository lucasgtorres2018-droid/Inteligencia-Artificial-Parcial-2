using System.Collections.Generic;
using UnityEngine;

public enum NPCState { Patrolling, Chasing, Searching, ReturningToPatrol }


public class NPCController : MonoBehaviour
{
    public Transform[] waypoints;
    public Transform player;

    public float VelocidadDePatrulleo = 3f;
    public float VelocidadDePersecucion = 5f;
    public float arriveDistance = 0.2f;
    public float turnSpeed = 10f;

    public float intervalo = 0.5f;
    public float minAlertChange = 2f;

    public float searchWaitTime = 2f;
    public float searchTurnSpeed = 180f;

    public NPCState currentState = NPCState.Patrolling; 

    private VistaNpc fov;
    private int Index = 0;
    private readonly List<Vector3> path = new List<Vector3>();
    private Vector3 destination;
    private Vector3 lastKnownPosition;
    private float alertTimer;
    private float searchTimer;
    private bool PathfindingA;

    private void Start()
    {
        fov = GetComponent<VistaNpc>();
        Alertador.Instance.add(this);
        ChangeState(NPCState.Patrolling);
    }

    private void Update()
    {
        if (currentState != NPCState.Chasing && fov.IsInFOV(player.position))
            ChangeState(NPCState.Chasing);

        switch (currentState)
        {
            case NPCState.Patrolling: UpdatePatrolling(); break;
            case NPCState.Chasing: UpdateChasing(); break;
            case NPCState.Searching: UpdateSearching(); break;
            case NPCState.ReturningToPatrol: UpdateReturning(); break;
        }
    }

    private void ChangeState(NPCState newState)
    {
        currentState = newState;

        switch (newState)
        {
            case NPCState.Patrolling:
            case NPCState.ReturningToPatrol:
                SetDestination(waypoints[Index].position);
                break;

            case NPCState.Chasing:
                lastKnownPosition = player.position;
                path.Clear();
                alertTimer = 0f;
                break;

            case NPCState.Searching:
                searchTimer = 0f;
                SetDestination(lastKnownPosition);
                break;
        }
    }

    private void UpdatePatrolling()
    {
        if (FollowPath(VelocidadDePatrulleo))
        {
            Index = (Index + 1) % waypoints.Length;
            SetDestination(waypoints[Index].position);
        }
    }

    private void UpdateChasing()
    {
        if (fov.IsInFOV(player.position))
        {
            lastKnownPosition = player.position;
            MoveTowards(player.position, VelocidadDePersecucion);

            alertTimer -= Time.deltaTime;
            if (alertTimer <= 0f)
            {
                Alertador.Instance.AlertAll(lastKnownPosition, this);
                alertTimer = intervalo;
            }
        }
        else ChangeState(NPCState.Searching);
    }

    private void UpdateSearching()
    {
      
        if (!FollowPath(VelocidadDePersecucion)) return;

        searchTimer += Time.deltaTime;
        transform.Rotate(0f, searchTurnSpeed * Time.deltaTime, 0f);

        if (searchTimer >= searchWaitTime)
            ChangeState(NPCState.ReturningToPatrol);
    }

    private void UpdateReturning()
    {
        if (FollowPath(VelocidadDePatrulleo))
        {
            Index = (Index + 1) % waypoints.Length;
            ChangeState(NPCState.Patrolling);
        }
    }


    public void ReceiveAlert(Vector3 playerPosition)
    {
        if (currentState == NPCState.Chasing) return;

        if (currentState == NPCState.Searching &&
            Vector3.Distance(playerPosition, lastKnownPosition) < minAlertChange)
            return;
        lastKnownPosition = playerPosition;
        ChangeState(NPCState.Searching);
    }

    private void SetDestination(Vector3 target)
    {
        target.y = transform.position.y;
        destination = target;
        path.Clear();

        if (fov.CanSeePosition(target))
        {
            PathfindingA = false;
            path.Add(target);
            return;
        }
        PathfindingA = true;
        NodeScript startNode = NodosManager.Instance.GetClosestNode(transform.position);
        NodeScript endNode = NodosManager.Instance.GetClosestNode(target);

        foreach (NodeScript node in global::PathfindingA.FindPath(startNode, endNode))
        {
            Vector3 point = node.transform.position;
            point.y = transform.position.y;
            path.Add(point);
        }
        path.Add(target);


        while (path.Count >= 2 && fov.HasLineOfSight(path[1]))
            path.RemoveAt(0);
    }

    private bool FollowPath(float speed)
    {
        if (path.Count == 0) return true;

 
        if (PathfindingA && fov.CanSeePosition(destination))
        {
            PathfindingA = false;
            path.Clear();
            path.Add(destination);
        }

        Vector3 next = path[0];
        MoveTowards(next, speed);

        if (Vector3.Distance(transform.position, next) <= arriveDistance)
            path.RemoveAt(0);

        return path.Count == 0;
    }

    private void MoveTowards(Vector3 target, float speed)
    {
        target.y = transform.position.y;
        Vector3 direction = target - transform.position;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion look = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        }

        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }


 
}