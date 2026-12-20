using UnityEngine;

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
        if (!boid.Correa())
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