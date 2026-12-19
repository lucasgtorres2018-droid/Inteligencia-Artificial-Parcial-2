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

    private Unit unit;
    private VistaNpc fov;
    private PathMover mover;

    private Vector3 lastKnownPos;
    private Vector3 lastPathTarget;
    private Vector3 fleeTarget;
    private bool haveFleeTarget;
    private float repathTimer;
    private float fleeRepickTimer;
    private float ignoreEnemiesUntil;

    private void Awake()
    {
        unit = GetComponent<Unit>();
        fov = GetComponent<VistaNpc>();
        mover = new PathMover(transform, fov, arriveDistance);

        unit.autoAttack = false;
        unit.OnDamaged += HandleDamaged;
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
            ChangeState(BoidState.Flee);

        switch (currentState)
        {
            case BoidState.Follow: UpdateFollow(); break;
            case BoidState.Chase: UpdateChase(); break;
            case BoidState.Attack: UpdateAttack(); break;
            case BoidState.Flee: UpdateFlee(); break;
        }
    }

    // ---------- FSM ----------

    private void ChangeState(BoidState newState)
    {
        currentState = newState;

        switch (newState)
        {
            case BoidState.Follow:
                mover.Clear();
                repathTimer = 0f;
                break;

            case BoidState.Chase:
                repathTimer = repathInterval;
                mover.GoTo(lastKnownPos);
                break;

            case BoidState.Flee:
                mover.Clear();
                haveFleeTarget = false;
                fleeRepickTimer = fleeRepickInterval;
                if (TryGetThreat(out Vector3 threat, out _))
                    PickFleeNode(threat);
                break;
        }
    }

    private void UpdateFollow()
    {
        if (Time.time >= ignoreEnemiesUntil && WithinLeash())
        {
            Unit enemy = unit.FindVisibleEnemy();
            if (enemy != null)
            {
                lastKnownPos = enemy.transform.position;
                ChangeState(BoidState.Chase);
                return;
            }
        }

        FollowLeader();
    }

    private void UpdateChase()
    {
        if (!WithinLeash())
        {
            ignoreEnemiesUntil = Time.time + leashCooldown;
            ChangeState(BoidState.Follow);
            return;
        }

        Unit visible = unit.FindVisibleEnemy();

        if (visible != null)
        {
            lastKnownPos = visible.transform.position;

            if (unit.InAttackRange(visible))
            {
                ChangeState(BoidState.Attack);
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
            // Llegue a donde lo vi y no hay nadie: vuelvo con el lider
            if (visible == null) ChangeState(BoidState.Follow);
            return;
        }

        Move(direction, chaseSpeed);
    }

    private void UpdateAttack()
    {
        if (!WithinLeash())
        {
            ignoreEnemiesUntil = Time.time + leashCooldown;
            ChangeState(BoidState.Follow);
            return;
        }

        Unit enemy = unit.FindVisibleEnemy();

        if (enemy == null)
        {
            ChangeState(BoidState.Chase);
            return;
        }

        lastKnownPos = enemy.transform.position;

        if (!unit.InAttackRange(enemy))
        {
            ChangeState(BoidState.Chase);
            return;
        }

        Face(enemy.transform.position);
        unit.TryAttack(enemy);
    }

    private void UpdateFlee()
    {
        // Ya me recupere: vuelvo con el lider
        if (unit.HealthPercent >= recoverHealthPercent)
        {
            ChangeState(BoidState.Follow);
            return;
        }

        bool hasThreat = TryGetThreat(out Vector3 threat, out Unit visible);
        fleeRepickTimer -= Time.deltaTime;

        Vector3 direction = mover.NextDirection();
        bool arrived = direction.sqrMagnitude < 0.0001f;

        if (hasThreat && fleeRepickTimer <= 0f)
        {
            bool unsafeSpot = !haveFleeTarget || FlatDistance(fleeTarget, threat) < minSafeDistance;

            if (arrived || unsafeSpot)
            {
                fleeRepickTimer = fleeRepickInterval;
                PickFleeNode(threat);
                direction = mover.NextDirection();
            }
        }

        if (direction.sqrMagnitude < 0.0001f)
        {
            // A salvo, o acorralado: si tengo al enemigo encima, me defiendo
            if (visible != null)
            {
                Face(visible.transform.position);
                unit.TryAttack(visible);
            }
            return;
        }

        Move(direction, fleeSpeed);
    }

    private void HandleDamaged(Unit attacker)
    {
        if (attacker == null || attacker.IsDead) return;
        if (currentState != BoidState.Follow) return;
        if (Time.time < ignoreEnemiesUntil || !WithinLeash()) return;

        // Me pegaron y no lo veia: voy hacia el agresor
        lastKnownPos = attacker.transform.position;
        ChangeState(BoidState.Chase);
    }

    // ---------- Huida ----------

    /// Amenaza = enemigo visible, o si no el ultimo que me pego hace poco.
    private bool TryGetThreat(out Vector3 position, out Unit visible)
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

    private void PickFleeNode(Vector3 threat)
    {
        NodeScript node = NodosManager.Instance.GetFleeNode(transform.position, threat, fleeSearchRadius, hiddenBonus);
        if (node == null) return;

        Vector3 point = node.transform.position;
        if (mover.GoTo(point))
        {
            fleeTarget = point;
            haveFleeTarget = true;
        }
    }

    // ---------- Follow (Arrive + Separation) ----------

    private void FollowLeader()
    {
        if (leader == null) return;

        Vector3 leaderPos = leader.transform.position;
        leaderPos.y = transform.position.y;

        Vector3 steer;

        if (fov.HasLineOfSight(leaderPos))
        {
            // Lo veo: Leader Following directo
            mover.Clear();
            steer = Arrive(leaderPos);
        }
        else
        {
            // Hay una pared en el medio: Theta*
            RepathToLeader(leaderPos);
            steer = mover.NextDirection();
        }

        Move(steer, speed);
    }

    private void RepathToLeader(Vector3 leaderPos)
    {
        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f) return;

        bool leaderMoved = Vector3.Distance(leaderPos, lastPathTarget) > repathMinMove;
        if (mover.HasPath && !leaderMoved) return;

        repathTimer = repathInterval;
        lastPathTarget = leaderPos;
        mover.GoTo(leaderPos);
    }

    private Vector3 Arrive(Vector3 target)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance <= stopDistance) return Vector3.zero;

        float range = Mathf.Max(0.01f, slowDistance - stopDistance);
        float t = Mathf.Clamp01((distance - stopDistance) / range);
        return toTarget.normalized * t;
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
            // Estan justo encima: empujo en una direccion al azar
            Vector2 random = Random.insideUnitCircle.normalized;
            force += new Vector3(random.x, 0f, random.y);
            return;
        }

        force += away.normalized * (1f - distance / separationRadius);
    }

    // ---------- Movimiento ----------

    private bool WithinLeash()
    {
        if (leader == null) return true;
        return FlatDistance(transform.position, leader.transform.position) <= chaseLeash;
    }

    private void Move(Vector3 steer, float moveSpeed)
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

    private void Face(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion look = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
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