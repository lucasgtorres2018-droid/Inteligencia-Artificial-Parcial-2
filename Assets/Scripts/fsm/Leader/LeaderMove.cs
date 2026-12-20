using UnityEngine;

public class LeaderMove : states
{
    private readonly Leader leader;

    public LeaderMove(Leader leader)
    {
        this.leader = leader;
    }

    public void OnEnter()
    {
    }

    public void OnExit()
    {
    }

    public void OnUpdate()
    {
        if (Time.time >= leader.PioPiohasta)
        {
            Unit enemy = leader.Unit.FindVisibleEnemy();
            if (enemy != null)
            {
                leader.LastKnownPos = enemy.transform.position;
                leader.SetState(LeaderState.Chase);
                return;
            }
        }

        Vector3 direction = leader.Mover.NextDirection();
        if (direction.sqrMagnitude < 0.0001f)
        {
            leader.SetState(LeaderState.Idle);
            return;
        }

        leader.Move(direction, leader.speed);
    }
}