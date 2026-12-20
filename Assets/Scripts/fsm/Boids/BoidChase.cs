using UnityEngine;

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
        repathTimer = boid.repathIntervalo;
        boid.Mover.GoTo(boid.LastKnownPos);
    }

    public void OnExit()
    {
    }

    public void OnUpdate()
    {
        if (!boid.Correa())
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
                repathTimer = boid.repathIntervalo;
                boid.Mover.GoTo(boid.LastKnownPos);
            }
        }
        Vector3 direction = boid.Mover.NextDirection();
        if (direction.sqrMagnitude < 0.0001f)
        {
            if (visible == null) boid.SetState(BoidState.Follow);
            return;
        }
        boid.Move(direction, boid.chaseSpeed);
    }
}