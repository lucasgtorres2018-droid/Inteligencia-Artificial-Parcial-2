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
        if (Time.time >= boid.IgnoreEnemiesUntil && boid.Correa())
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
            boid.Mover.Clear();
            steer = Arrive(leaderPos);
        }
        else
        {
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

        repathTimer = boid.repathIntervalo;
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