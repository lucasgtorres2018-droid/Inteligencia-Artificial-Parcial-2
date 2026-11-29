using System.Collections.Generic;
using UnityEngine;

public enum NPCState { Patrolling, Chasing, Searching, ReturningToPatrol }

// NPC patrullero con FSM, FOV, A* y alertas.
[RequireComponent(typeof(FieldOfView))]
public class NPCController : MonoBehaviour
{
    [Header("Movimiento")]
    public float patrolSpeed = 3f;
    public float chaseSpeed = 5f;
    public float arriveDistance = 0.2f;
    public float turnSpeed = 10f;

    [Header("Patrulla")]
    public Transform[] waypoints;

    [Header("Referencias")]
    public Transform player;

    [Header("Alertas")]
    [Tooltip("Cada cuántos segundos re-avisa mientras persigue")]
    public float alertInterval = 0.5f;
    [Tooltip("Si la nueva alerta está a menos de esta distancia de la anterior, se ignora")]
    public float minAlertChange = 2f;

    [Header("Búsqueda")]
    [Tooltip("Segundos que mira alrededor al llegar a la posición alertada")]
    public float searchWaitTime = 2f;
    public float searchTurnSpeed = 180f;

    [Header("Debug")]
    public Color pathColor = Color.white;
    public NPCState currentState = NPCState.Patrolling; // se ve en el Inspector durante el Play

    private FieldOfView fov;
    private int waypointIndex = 0;
    private readonly List<Vector3> path = new List<Vector3>();
    private Vector3 destination;
    private Vector3 lastKnownPosition;
    private float alertTimer;
    private float searchTimer;
    private bool usingAStar;

    private void Start()
    {
        fov = GetComponent<FieldOfView>();
        AlertManager.Instance.Register(this);
        ChangeState(NPCState.Patrolling);
    }

    private void Update()
    {
        // Desde cualquier estado: si veo al jugador, lo persigo.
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

    // ---------- FSM ----------

    // Lo que pasa UNA vez al entrar a cada estado.
    private void ChangeState(NPCState newState)
    {
        currentState = newState;

        switch (newState)
        {
            case NPCState.Patrolling:
            case NPCState.ReturningToPatrol:
                SetDestination(waypoints[waypointIndex].position);
                break;

            case NPCState.Chasing:
                lastKnownPosition = player.position;
                path.Clear();
                alertTimer = 0f; // avisa a los demas en el primer frame
                break;

            case NPCState.Searching:
                searchTimer = 0f;
                SetDestination(lastKnownPosition);
                break;
        }
    }

    private void UpdatePatrolling()
    {
        if (FollowPath(patrolSpeed))
        {
            // Llegue al waypoint: paso al siguiente (vuelve a 0 al final)
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
            SetDestination(waypoints[waypointIndex].position);
        }
    }

    private void UpdateChasing()
    {
        if (fov.IsInFOV(player.position))
        {
            lastKnownPosition = player.position;
            MoveTowards(player.position, chaseSpeed);

            alertTimer -= Time.deltaTime;
            if (alertTimer <= 0f)
            {
                AlertManager.Instance.AlertAll(lastKnownPosition, this);
                alertTimer = alertInterval;
            }
        }
        else
        {
            // Lo perdí: voy a donde lo vi por última vez
            ChangeState(NPCState.Searching);
        }
    }

    private void UpdateSearching()
    {
        // Todavía estoy yendo a la posición alertada
        if (!FollowPath(chaseSpeed)) return;

        // Llegué: giro mirando alrededor un rato.
        // Si lo veo, Update() me pasa a Chasing.
        searchTimer += Time.deltaTime;
        transform.Rotate(0f, searchTurnSpeed * Time.deltaTime, 0f);

        if (searchTimer >= searchWaitTime)
            ChangeState(NPCState.ReturningToPatrol);
    }

    private void UpdateReturning()
    {
        if (FollowPath(patrolSpeed))
        {
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
            ChangeState(NPCState.Patrolling);
        }
    }

    // Lo llama el AlertManager cuando otro NPC vio al jugador.
    public void ReceiveAlert(Vector3 playerPosition)
    {
        if (currentState == NPCState.Chasing) return; // ya lo estoy viendo yo

        // Si ya lo estoy buscando y la posición casi no cambió, sigo con mi camino
        if (currentState == NPCState.Searching &&
            Vector3.Distance(playerPosition, lastKnownPosition) < minAlertChange)
            return;

        lastKnownPosition = playerPosition;
        ChangeState(NPCState.Searching);
    }

    // ---------- Movimiento ----------

    // Arma el camino: directo si veo el punto, con A* si no.
    private void SetDestination(Vector3 target)
    {
        target.y = transform.position.y;
        destination = target;
        path.Clear();

        if (fov.CanSeePosition(target))
        {
            usingAStar = false;
            path.Add(target);
            return;
        }

        usingAStar = true;
        Node startNode = NodeGraph.Instance.GetClosestNode(transform.position);
        Node endNode = NodeGraph.Instance.GetClosestNode(target);

        foreach (Node node in AStar.FindPath(startNode, endNode))
        {
            Vector3 point = node.transform.position;
            point.y = transform.position.y;
            path.Add(point);
        }
        path.Add(target); // del último nodo, al punto exacto

        // Si ya veo el segundo punto, me salteo el primero (así no vuelvo para atrás)
        while (path.Count >= 2 && fov.HasLineOfSight(path[1]))
            path.RemoveAt(0);
    }

    // Camina por el camino. Devuelve true cuando llegó al final.
    private bool FollowPath(float speed)
    {
        if (path.Count == 0) return true;

        // Si voy por A* y ya veo el destino, corto camino.
        if (usingAStar && fov.CanSeePosition(destination))
        {
            usingAStar = false;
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

    // ---------- Visualización ----------

    private void OnDrawGizmos()
    {
        // Camino que está siguiendo
        Gizmos.color = pathColor;
        Vector3 previous = transform.position;
        foreach (Vector3 point in path)
        {
            Gizmos.DrawLine(previous, point);
            Gizmos.DrawWireSphere(point, 0.2f);
            previous = point;
        }

        // Línea roja al jugador mientras lo persigue
        if (currentState == NPCState.Chasing && player != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, player.position);
        }
    }
}