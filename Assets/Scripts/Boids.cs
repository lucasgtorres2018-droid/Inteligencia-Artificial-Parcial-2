using System.Collections.Generic;
using UnityEngine;

public enum BoidState { Follow, Chase, Attack, Flee }


public class Boid : MonoBehaviour
{
    public static readonly List<Boid> All = new List<Boid>();
    public Leader leader;

    public float speed = 6f;
    [SerializeField] float turnSpeed = 10f;
    public float arriveDistance = 0.3f;
    public float stopDistance = 2.5f;
    public float slowDistance = 6f;

    public float separationRadius = 1.5f;
    [Range(0f, 3f)] public float separationWeight = 1.5f;
    public ObstacleAvoidance avoidance = new ObstacleAvoidance();
    

    public BoidState currentState = BoidState.Follow;
    public float chaseSpeed = 6.5f;

    [Range(0f, 1f)] public float fleeHealthPercent = 0.3f;
    [Range(0f, 1f)] public float recoverHealthPercent = 0.6f;

    [HideInInspector] public float chaseLeash = 15f;
    [HideInInspector] public float leashCooldown = 2f;
    [HideInInspector] public float fleeSpeed = 7f;
    [HideInInspector] public float fleeSearchRadius = 25f;
    [HideInInspector] public float hiddenBonus = 8f;
    [HideInInspector] public float minSafeDistance = 8f;
    [HideInInspector] public float fleeRepickInterval = 1f;
    [HideInInspector] public float repathIntervalo = 0.5f;
    [HideInInspector] public float repathMinMove = 1f;
    [HideInInspector] public float Margen = 0.5f;

    private FSM<BoidState> fsm;
    private Unit unit;
    private VistaNpc fov;
    private PathMover mover;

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

    

    private void Update()
    {
        if (unit.IsDead) return;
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
        if (Time.time < IgnoreEnemiesUntil || !Correa()) return;

        LastKnownPos = attacker.transform.position;
        SetState(BoidState.Chase);
    }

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

    public bool TryPickFleeNode(Vector3 threat, out Vector3 point)
    {
        point = Vector3.zero;

        NodeScript node = NodosManager.Instance.GetFleeNode(transform.position, threat, fleeSearchRadius, hiddenBonus);
        if (node == null) return false;

        point = node.transform.position;
        return mover.GoTo(point);
    }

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
            Vector2 random = Random.insideUnitCircle.normalized;
            force += new Vector3(random.x, 0f, random.y);
            return;
        }

        force += away.normalized * (1f - distance / separationRadius);
    }

    public bool Correa()
    {
        if (leader == null) return true;
        return FlatDistance(transform.position, leader.transform.position) <= chaseLeash;
    }

    public void Move(Vector3 steer, float moveSpeed)
    {
        Vector3 desired = Avoid(steer + Separation() * separationWeight);
        if (Blocked(desired, moveSpeed))
        {
            desired = Avoid(steer);
            if (Blocked(desired, moveSpeed))
                desired = steer;
        }

        if (desired.sqrMagnitude < 0.0001f || Blocked(desired, moveSpeed)) return;

        Vector3 direction = desired.normalized;
        float step = desired.magnitude * moveSpeed * Time.deltaTime;

        Face(transform.position + direction);
        transform.position += direction * step;
    }
    private Vector3 Avoid(Vector3 desired)
    {
        desired.y = 0f;
        if (desired.magnitude > 1f) desired.Normalize();
        return avoidance.Adjust(transform.position, desired);
    }

    private bool Blocked(Vector3 desired, float moveSpeed)
    {
        if (desired.sqrMagnitude < 0.0001f) return false;
        float distance = desired.magnitude * moveSpeed * Time.deltaTime + Margen;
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

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void OnDestroy()
    {
        if (unit != null) unit.OnDamaged -= HandleDamaged;
    }
}