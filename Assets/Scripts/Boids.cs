using System.Collections.Generic;
using UnityEngine;


public enum BoidState { Follow, Chase, Attack, Flee }


[RequireComponent(typeof(VistaNpc))]
[RequireComponent(typeof(Unit))]
public class Boid : MonoBehaviour
{
    public static readonly List<Boid> All = new List<Boid>();

    [Header("Lider")]
    public Leader leader;

    [Header("Movimiento")]
    public float speed = 6f;
    public float turnSpeed = 10f;
    public float arriveDistance = 0.3f;

    [Header("Leader Following (Arrive)")]
    [Tooltip("A esta distancia del lider el boid se frena.")]
    public float stopDistance = 2.5f;
    [Tooltip("Desde esta distancia empieza a frenar suave.")]
    public float slowDistance = 6f;

    [Header("Separation (solo aliados)")]
    public float separationRadius = 1.5f;
    [Range(0f, 3f)] public float separationWeight = 1.5f;

    [Header("Obstacle Avoidance")]
    public ObstacleAvoidance avoidance = new ObstacleAvoidance();

    [Header("Pathfinding")]
    [Tooltip("Cada cuanto puede recalcular el camino.")]
    public float repathInterval = 0.5f;
    [Tooltip("El objetivo tiene que haberse movido al menos esto para recalcular.")]
    public float repathMinMove = 1f;

    [Header("Paredes")]
    public float wallMargin = 0.5f;

    [Header("FSM")]
    public BoidState currentState = BoidState.Follow;
    public float chaseSpeed = 6.5f;
    [Tooltip("Si la vida baja de este porcentaje, huye.")]
    [Range(0f, 1f)] public float fleeHealthPercent = 0.3f;
    [Tooltip("Cuando recupera este porcentaje de vida, vuelve a seguir al lider.")]
    [Range(0f, 1f)] public float recoverHealthPercent = 0.6f;
    [Tooltip("No persigue enemigos si esta mas lejos que esto de su lider.")]
    public float chaseLeash = 15f;
    public float leashCooldown = 2f;

    [Header("Huida")]
    public float fleeSpeed = 7f;
    public float fleeSearchRadius = 25f;
    public float hiddenBonus = 8f;
    [Tooltip("Si el enemigo esta mas cerca que esto del nodo elegido, elige otro.")]
    public float minSafeDistance = 8f;
    public float fleeRepickInterval = 1f;

    private FSM<BoidState> fsm;
    private Unit unit;
    private VistaNpc fov;
    private PathMover mover;

    // Lo que usan los estados
    public Unit Unit => unit;
    public VistaNpc Fov => fov;
    public PathMover Mover => mover;
    public Vector3 LastKnownPos { get; set; }
    public float IgnoreEnemiesUntil { get; set; }

    private void Awake()
    {
        unit = GetComponent<Unit>();
        fov = GetComponent<VistaNpc>();
        mover = new PathMover(transform, fov, arriveDistance);

        unit.autoAttack = false;
        unit.OnDamaged += HandleDamaged;

        fsm = new FSM<BoidState>();
        fsm.AddState(BoidState.Follow, new BoidFollow(this));
        fsm.AddState(BoidState.Chase, new BoidChase(this));
        fsm.AddState(BoidState.Attack, new BoidAttack(this));
        fsm.AddState(BoidState.Flee, new BoidFlee(this));
    }

    private void Start()
    {
        SetState(BoidState.Follow);
    }

    private void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void OnDestroy()
    {
        if (unit != null) unit.OnDamaged -= HandleDamaged;
    }

    private void Update()
    {
        if (unit.IsDead) return;

        // Su propia vida va antes que la de su batallon
        if (currentState != BoidState.Flee && unit.HealthPercent <= fleeHealthPercent)
            SetState(BoidState.Flee);

        fsm.StateUpdate();
    }

    public void SetState(BoidState newState)
    {
        currentState = newState;
        fsm.SetState(newState);
    }

    private void HandleDamaged(Unit attacker)
    {
        if (attacker == null || attacker.IsDead) return;
        if (currentState != BoidState.Follow) return;
        if (Time.time < IgnoreEnemiesUntil || !WithinLeash()) return;

        // Me pegaron y no lo veia: voy hacia el agresor
        LastKnownPos = attacker.transform.position;
        SetState(BoidState.Chase);
    }

    // ---------- Huida ----------

    /// Amenaza = enemigo visible, o si no el ultimo que me pego hace poco.
    public bool TryGetThreat(out Vector3 position, out Unit visible)
    {
        visible = unit.FindVisibleEnemy();
        if (visible != null)
        {
            position = visible.transform.position;
            return true;
        }

        Unit attacker = unit.LastAttacker;
        if (attacker != null && !attacker.IsDead && Time.time - unit.LastDamageTime < 5f)
        {
            position = attacker.transform.position;
            return true;
        }

        position = Vector3.zero;
        return false;
    }

    /// Elige el nodo mas conveniente para huir y arma el camino. Devuelve false si no hay.
    public bool TryPickFleeNode(Vector3 threat, out Vector3 point)
    {
        point = Vector3.zero;

        NodeScript node = NodosManager.Instance.GetFleeNode(transform.position, threat, fleeSearchRadius, hiddenBonus);
        if (node == null) return false;

        point = node.transform.position;
        return mover.GoTo(point);
    }

    // ---------- Separation ----------

    private Vector3 Separation()
    {
        Vector3 force = Vector3.zero;

        foreach (Boid other in All)
        {
            if (other == this || other.unit.team != unit.team) continue;
            AddSeparation(other.transform.position, ref force);
        }

        if (leader != null)
            AddSeparation(leader.transform.position, ref force);

        return force;
    }

    private void AddSeparation(Vector3 otherPos, ref Vector3 force)
    {
        Vector3 away = transform.position - otherPos;
        away.y = 0f;
        float distance = away.magnitude;

        if (distance >= separationRadius) return;

        if (distance < 0.001f)
        {
            // Estan justo encima: empujo en una direccion al azar
            Vector2 random = Random.insideUnitCircle.normalized;
            force += new Vector3(random.x, 0f, random.y);
            return;
        }

        force += away.normalized * (1f - distance / separationRadius);
    }

    // ---------- Movimiento ----------

    public bool WithinLeash()
    {
        if (leader == null) return true;
        return FlatDistance(transform.position, leader.transform.position) <= chaseLeash;
    }

    public void Move(Vector3 steer, float moveSpeed)
    {
        // Direccion deseada = steering + separacion, esquivando obstaculos chicos
        Vector3 desired = Avoid(steer + Separation() * separationWeight);

        // Si me empuja contra una pared, pruebo sin la separacion
        if (Blocked(desired, moveSpeed))
        {
            desired = Avoid(steer);

            // Y si tambien, sigo con la direccion original sin desvio
            if (Blocked(desired, moveSpeed))
                desired = steer;
        }

        if (desired.sqrMagnitude < 0.0001f || Blocked(desired, moveSpeed)) return;

        Vector3 direction = desired.normalized;
        float step = desired.magnitude * moveSpeed * Time.deltaTime;

        Face(transform.position + direction);
        transform.position += direction * step;
    }

    /// Limita la magnitud a 1 y aplica Obstacle Avoidance.
    private Vector3 Avoid(Vector3 desired)
    {
        desired.y = 0f;
        if (desired.magnitude > 1f) desired.Normalize();
        return avoidance.Adjust(transform.position, desired);
    }

    private bool Blocked(Vector3 desired, float moveSpeed)
    {
        if (desired.sqrMagnitude < 0.0001f) return false;
        float distance = desired.magnitude * moveSpeed * Time.deltaTime + wallMargin;
        return Physics.Raycast(transform.position, desired.normalized, distance, fov.obstacleMask);
    }

    public void Face(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion look = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    public static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, avoidance.lookAhead);

        if (mover == null) return;

        Gizmos.color = currentState == BoidState.Flee ? Color.yellow : Color.cyan;
        for (int i = 0; i < mover.Path.Count; i++)
        {
            Vector3 from = i == 0 ? transform.position : mover.Path[i - 1];
            Gizmos.DrawLine(from, mover.Path[i]);
        }
    }
}