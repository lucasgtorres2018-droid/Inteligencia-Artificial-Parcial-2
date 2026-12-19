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

    private Unit unit;
    private VistaNpc fov;
    private PathMover mover;

    private Vector3 lastKnownPos;
    private float graceUntil;
    private float searchTimer;
    private float idleTimer;
    private float repathTimer;

    private void Awake()
    {
        unit = GetComponent<Unit>();
        fov = GetComponent<VistaNpc>();
        mover = new PathMover(transform, fov, arriveDistance);
        if (cam == null) cam = Camera.main;

        unit.autoAttack = false;
        unit.OnDamaged += HandleDamaged;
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

        switch (currentState)
        {
            case LeaderState.Idle: UpdateIdle(); break;
            case LeaderState.MoveToPoint: UpdateMoveToPoint(); break;
            case LeaderState.Chase: UpdateChase(); break;
            case LeaderState.Attack: UpdateAttack(); break;
        }
    }

    // ---------- FSM ----------

    private void ChangeState(LeaderState newState)
    {
        currentState = newState;

        switch (newState)
        {
            case LeaderState.Idle:
                idleTimer = 0f;
                mover.Clear();
                break;

            case LeaderState.Chase:
                searchTimer = 0f;
                repathTimer = repathInterval;
                mover.GoTo(lastKnownPos);
                break;
        }
    }

    private void UpdateIdle()
    {
        Unit enemy = unit.FindVisibleEnemy();
        if (enemy != null)
        {
            lastKnownPos = enemy.transform.position;
            ChangeState(LeaderState.Chase);
            return;
        }

        if (!controlledByUser && wanderWhenIdle)
        {
            idleTimer += Time.deltaTime;
            if (idleTimer >= wanderWaitTime)
                Wander();
        }
    }

    private void UpdateMoveToPoint()
    {
        if (Time.time >= graceUntil)
        {
            Unit enemy = unit.FindVisibleEnemy();
            if (enemy != null)
            {
                lastKnownPos = enemy.transform.position;
                ChangeState(LeaderState.Chase);
                return;
            }
        }

        Vector3 direction = mover.NextDirection();
        if (direction.sqrMagnitude < 0.0001f)
        {
            ChangeState(LeaderState.Idle);
            return;
        }

        Move(direction, speed);
    }

    private void UpdateChase()
    {
        Unit visible = unit.FindVisibleEnemy();

        if (visible != null)
        {
            lastKnownPos = visible.transform.position;
            searchTimer = 0f;

            if (unit.InAttackRange(visible))
            {
                ChangeState(LeaderState.Attack);
                return;
            }

            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                repathTimer = repathInterval;
                mover.GoTo(lastKnownPos);
            }
        }

        Vector3 direction = mover.NextDirection();

        if (direction.sqrMagnitude < 0.0001f)
        {
            if (visible != null) return;

            // Llegue a donde lo vi por ultima vez y no hay nadie: miro alrededor y vuelvo a Idle
            searchTimer += Time.deltaTime;
            transform.Rotate(0f, searchTurnSpeed * Time.deltaTime, 0f);
            if (searchTimer >= searchTime)
                ChangeState(LeaderState.Idle);
            return;
        }

        Move(direction, chaseSpeed);
    }

    private void UpdateAttack()
    {
        Unit enemy = unit.FindVisibleEnemy();

        if (enemy == null)
        {
            ChangeState(LeaderState.Chase);
            return;
        }

        lastKnownPos = enemy.transform.position;

        if (!unit.InAttackRange(enemy))
        {
            ChangeState(LeaderState.Chase);
            return;
        }

        Face(enemy.transform.position);
        unit.TryAttack(enemy);
    }

    // ---------- Eventos / ordenes ----------

    private void HandleDamaged(Unit attacker)
    {
        if (attacker == null || attacker.IsDead) return;
        if (currentState == LeaderState.Chase || currentState == LeaderState.Attack) return;
        if (Time.time < graceUntil) return;
        if (unit.FindVisibleEnemy() != null) return; // el Update se encarga

        // Me pegaron y no veo a nadie: voy hacia donde esta el agresor
        lastKnownPos = attacker.transform.position;
        ChangeState(LeaderState.Chase);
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

        graceUntil = Time.time + orderGraceTime;
        currentState = LeaderState.MoveToPoint;
    }

    private void Wander()
    {
        idleTimer = 0f;

        NodeScript node = NodosManager.Instance.GetRandomNode();
        if (node == null) return;
        if (!mover.GoTo(node.transform.position)) return;

        graceUntil = 0f;
        currentState = LeaderState.MoveToPoint;
    }

    // ---------- Movimiento ----------

    private void Move(Vector3 direction, float moveSpeed)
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

    private void Face(Vector3 point)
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