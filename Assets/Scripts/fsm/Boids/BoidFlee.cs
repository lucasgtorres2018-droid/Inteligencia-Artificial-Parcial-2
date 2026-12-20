using UnityEngine;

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