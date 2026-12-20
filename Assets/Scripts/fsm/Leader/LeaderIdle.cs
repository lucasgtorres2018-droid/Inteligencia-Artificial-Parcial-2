using UnityEngine;

public class LeaderIdle : states
{
    private readonly Leader leader;
    private float idleTimer;

    public LeaderIdle(Leader leader)
    {
        this.leader = leader;
    }

    public void OnEnter()
    {
        idleTimer = 0f;
        leader.Mover.Clear();
    }

    public void OnExit()
    {
    }

    public void OnUpdate()
    {
        Unit enemy = leader.Unit.FindVisibleEnemy();
        if (enemy != null)
        {
            leader.LastKnownPos = enemy.transform.position;
            leader.SetState(LeaderState.Chase);
            return;
        }

        if (!leader.controlledByUser && leader.wanderWhenIdle)
        {
            idleTimer += Time.deltaTime;
            if (idleTimer >= leader.wanderWaitTime)
            {
                idleTimer = 0f;
                leader.Wander();
            }
        }
    }
}