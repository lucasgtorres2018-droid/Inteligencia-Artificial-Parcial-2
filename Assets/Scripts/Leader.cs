using UnityEngine;


public enum LeaderState { Idle, MoveToPoint, Chase, Attack }


[RequireComponent(typeof(VistaNpc))]
[RequireComponent(typeof(Unit))]
public class Leader : MonoBehaviour
{
    [Header("Control")]
    [Tooltip("Si esta activo, este lider va al punto donde hagas click.")]
    public bool controlledByUser = true;
    public Camera cam;

    [Header("Movimiento")]
    public float speed = 5f;
    public float chaseSpeed = 5.5f;
    public float arriveDistance = 0.3f;
    public float turnSpeed = 10f;

    [Header("Obstacle Avoidance")]
    public ObstacleAvoidance avoidance = new ObstacleAvoidance();
    [Tooltip("Distancia de seguridad a las paredes al esquivar.")]
    public float wallMargin = 0.5f;

    [Header("Click")]
    [Tooltip("Capa de las paredes (Paredes). Se usa para ignorar clicks dentro de una pared.")]
    public LayerMask obstacleMask;
    public float clickClearRadius = 0.4f;
    [Tooltip("Despues de un click ignora enemigos este tiempo, para poder retirarse.")]
    public float orderGraceTime = 1.5f;

    [Header("Persecucion")]
    public float repathInterval = 0.25f;
    public float searchTime = 2f;
    public float searchTurnSpeed = 180f;

    [Header("Lider IA (sin control del usuario)")]
    public bool wanderWhenIdle = true;
    public float wanderWaitTime = 3f;

    public LeaderState currentState = LeaderState.Idle;

    private FSM<LeaderState> fsm;
    private Unit unit;
    private VistaNpc fov;
    private PathMover mover;

    // Lo que usan los estados
    public Unit Unit => unit;
    public PathMover Mover => mover;
    public Vector3 LastKnownPos { get; set; }
    public float GraceUntil { get; set; }

    private void Awake()
    {
        unit = GetComponent<Unit>();
        fov = GetComponent<VistaNpc>();
        mover = new PathMover(transform, fov, arriveDistance);
        if (cam == null) cam = Camera.main;

        unit.autoAttack = false;
        unit.OnDamaged += HandleDamaged;

        fsm = new FSM<LeaderState>();
        fsm.AddState(LeaderState.Idle, new LeaderIdle(this));
        fsm.AddState(LeaderState.MoveToPoint, new LeaderMove(this));
        fsm.AddState(LeaderState.Chase, new LeaderChase(this));
        fsm.AddState(LeaderState.Attack, new LeaderAttack(this));
    }

    private void Start()
    {
        SetState(LeaderState.Idle);
    }

    private void OnDestroy()
    {
        if (unit != null) unit.OnDamaged -= HandleDamaged;
    }

    private void Update()
    {
        if (unit.IsDead) return;

        if (controlledByUser && Input.GetMouseButtonDown(0))
            HandleClick();

        fsm.StateUpdate();
    }

    public void SetState(LeaderState newState)
    {
        currentState = newState;
        fsm.SetState(newState);
    }

    // ---------- Eventos / ordenes ----------

    private void HandleDamaged(Unit attacker)
    {
        if (attacker == null || attacker.IsDead) return;
        if (currentState == LeaderState.Chase || currentState == LeaderState.Attack) return;
        if (Time.time < GraceUntil) return;
        if (unit.FindVisibleEnemy() != null) return; // el estado se encarga

        // Me pegaron y no veo a nadie: voy hacia donde esta el agresor
        LastKnownPos = attacker.transform.position;
        SetState(LeaderState.Chase);
    }

    private void HandleClick()
    {
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));

        if (!plane.Raycast(ray, out float enter)) return;

        Vector3 point = ray.GetPoint(enter);

        // Ignorar clicks dentro de una pared
        if (Physics.CheckSphere(point, clickClearRadius, obstacleMask)) return;

        // Sin camino posible: no me muevo
        if (!mover.GoTo(point)) return;

        GraceUntil = Time.time + orderGraceTime;
        SetState(LeaderState.MoveToPoint);
    }

    /// Va a un nodo al azar. Devuelve false si no pudo.
    public bool Wander()
    {
        NodeScript node = NodosManager.Instance.GetRandomNode();
        if (node == null) return false;
        if (!mover.GoTo(node.transform.position)) return false;

        GraceUntil = 0f;
        SetState(LeaderState.MoveToPoint);
        return true;
    }

    // ---------- Movimiento ----------

    public void Move(Vector3 direction, float moveSpeed)
    {
        // Obstacle Avoidance: corrijo la direccion para esquivar obstaculos chicos
        Vector3 adjusted = avoidance.Adjust(transform.position, direction);

        // Si el desvio me tira contra una pared, sigo con la direccion original
        if (Blocked(adjusted, moveSpeed))
            adjusted = direction;

        Face(transform.position + adjusted);
        transform.position += adjusted * moveSpeed * Time.deltaTime;
    }

    private bool Blocked(Vector3 direction, float moveSpeed)
    {
        if (direction.sqrMagnitude < 0.0001f) return false;
        float distance = direction.magnitude * moveSpeed * Time.deltaTime + wallMargin;
        return Physics.Raycast(transform.position, direction.normalized, distance, fov.obstacleMask);
    }

    public void Face(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion look = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, avoidance.lookAhead);

        if (mover == null) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < mover.Path.Count; i++)
        {
            Vector3 from = i == 0 ? transform.position : mover.Path[i - 1];
            Gizmos.DrawLine(from, mover.Path[i]);
        }
    }
}