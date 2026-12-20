using UnityEngine;


public class BoidFollow : states
{
    private readonly Boid boid;
    private float repathTimer;
    private Vector3 lastPathTarget;

    public BoidFollow(Boid boid)
    {
        this.boid = boid;
    }

    public void OnEnter()
    {
        boid.Mover.Clear();
        repathTimer = 0f;
    }

    public void OnExit()
    {
    }

    public void OnUpdate()
    {
        if (Time.time >= boid.IgnoreEnemiesUntil && boid.WithinLeash())
        {
            Unit enemy = boid.Unit.FindVisibleEnemy();
            if (enemy != null)
            {
                boid.LastKnownPos = enemy.transform.position;
                boid.SetState(BoidState.Chase);
                return;
            }
        }

        FollowLeader();
    }

    private void FollowLeader()
    {
        if (boid.leader == null) return;

        Vector3 leaderPos = boid.leader.transform.position;
        leaderPos.y = boid.transform.position.y;

        Vector3 steer;

        if (boid.Fov.HasLineOfSight(leaderPos))
        {
            // Lo veo: Leader Following directo (Arrive)
            boid.Mover.Clear();
            steer = Arrive(leaderPos);
        }
        else
        {
            // Hay una pared en el medio: Theta*
            RepathToLeader(leaderPos);
            steer = boid.Mover.NextDirection();
        }

        boid.Move(steer, boid.speed);
    }

    private void RepathToLeader(Vector3 leaderPos)
    {
        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f) return;

        bool leaderMoved = Vector3.Distance(leaderPos, lastPathTarget) > boid.repathMinMove;
        if (boid.Mover.HasPath && !leaderMoved) return;

        repathTimer = boid.repathInterval;
        lastPathTarget = leaderPos;
        boid.Mover.GoTo(leaderPos);
    }

    private Vector3 Arrive(Vector3 target)
    {
        Vector3 toTarget = target - boid.transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance <= boid.stopDistance) return Vector3.zero;

        float range = Mathf.Max(0.01f, boid.slowDistance - boid.stopDistance);
        float t = Mathf.Clamp01((distance - boid.stopDistance) / range);
        return toTarget.normalized * t;
    }
}


public class BoidChase : states
{
    private readonly Boid boid;
    private float repathTimer;

    public BoidChase(Boid boid)
    {
        this.boid = boid;
    }

    public void OnEnter()
    {
        repathTimer = boid.repathInterval;
        boid.Mover.GoTo(boid.LastKnownPos);
    }

    public void OnExit()
    {
    }

    public void OnUpdate()
    {
        if (!boid.WithinLeash())
        {
            boid.IgnoreEnemiesUntil = Time.time + boid.leashCooldown;
            boid.SetState(BoidState.Follow);
            return;
        }

        Unit visible = boid.Unit.FindVisibleEnemy();

        if (visible != null)
        {
            boid.LastKnownPos = visible.transform.position;

            if (boid.Unit.InAttackRange(visible))
            {
                boid.SetState(BoidState.Attack);
                return;
            }

            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                repathTimer = boid.repathInterval;
                boid.Mover.GoTo(boid.LastKnownPos);
            }
        }

        Vector3 direction = boid.Mover.NextDirection();

        if (direction.sqrMagnitude < 0.0001f)
        {
            // Llegue a donde lo vi y no hay nadie: vuelvo con el lider
            if (visible == null) boid.SetState(BoidState.Follow);
            return;
        }

        boid.Move(direction, boid.chaseSpeed);
    }
}


public class BoidAttack : states
{
    private readonly Boid boid;

    public BoidAttack(Boid boid)
    {
        this.boid = boid;
    }

    public void OnEnter()
    {
    }

    public void OnExit()
    {
    }

    public void OnUpdate()
    {
        if (!boid.WithinLeash())
        {
            boid.IgnoreEnemiesUntil = Time.time + boid.leashCooldown;
            boid.SetState(BoidState.Follow);
            return;
        }

        Unit enemy = boid.Unit.FindVisibleEnemy();

        if (enemy == null)
        {
            boid.SetState(BoidState.Chase);
            return;
        }

        boid.LastKnownPos = enemy.transform.position;

        if (!boid.Unit.InAttackRange(enemy))
        {
            boid.SetState(BoidState.Chase);
            return;
        }

        boid.Face(enemy.transform.position);
        boid.Unit.TryAttack(enemy);
    }
}


public class BoidFlee : states
{
    private readonly Boid boid;
    private Vector3 fleeTarget;
    private bool haveFleeTarget;
    private float fleeRepickTimer;

    public BoidFlee(Boid boid)
    {
        this.boid = boid;
    }

    public void OnEnter()
    {
        boid.Mover.Clear();
        haveFleeTarget = false;
        fleeRepickTimer = boid.fleeRepickInterval;

        if (boid.TryGetThreat(out Vector3 threat, out _))
            PickFleeNode(threat);
    }

    public void OnExit()
    {
    }

    public void OnUpdate()
    {
        // Ya me recupere: vuelvo con el lider
        if (boid.Unit.HealthPercent >= boid.recoverHealthPercent)
        {
            boid.SetState(BoidState.Follow);
            return;
        }

        bool hasThreat = boid.TryGetThreat(out Vector3 threat, out Unit visible);
        fleeRepickTimer -= Time.deltaTime;

        Vector3 direction = boid.Mover.NextDirection();
        bool arrived = direction.sqrMagnitude < 0.0001f;

        if (hasThreat && fleeRepickTimer <= 0f)
        {
            bool unsafeSpot = !haveFleeTarget || Boid.FlatDistance(fleeTarget, threat) < boid.minSafeDistance;

            if (arrived || unsafeSpot)
            {
                fleeRepickTimer = boid.fleeRepickInterval;
                PickFleeNode(threat);
                direction = boid.Mover.NextDirection();
            }
        }

        if (direction.sqrMagnitude < 0.0001f)
        {
            // A salvo, o acorralado: si tengo al enemigo encima, me defiendo
            if (visible != null)
            {
                boid.Face(visible.transform.position);
                boid.Unit.TryAttack(visible);
            }
            return;
        }

        boid.Move(direction, boid.fleeSpeed);
    }

    private void PickFleeNode(Vector3 threat)
    {
        if (boid.TryPickFleeNode(threat, out Vector3 point))
        {
            fleeTarget = point;
            haveFleeTarget = true;
        }
    }
}