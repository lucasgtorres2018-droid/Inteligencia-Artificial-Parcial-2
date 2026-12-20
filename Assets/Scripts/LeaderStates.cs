using UnityEngine;
using static UnityEditor.VersionControl.Asset;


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
        if (Time.time >= leader.GraceUntil)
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


public class LeaderChase : states
{
    private readonly Leader leader;
    private float searchTimer;
    private float repathTimer;

    public LeaderChase(Leader leader)
    {
        this.leader = leader;
    }

    public void OnEnter()
    {
        searchTimer = 0f;
        repathTimer = leader.repathInterval;
        leader.Mover.GoTo(leader.LastKnownPos);
    }

    public void OnExit()
    {
    }

    public void OnUpdate()
    {
        Unit visible = leader.Unit.FindVisibleEnemy();

        if (visible != null)
        {
            leader.LastKnownPos = visible.transform.position;
            searchTimer = 0f;

            if (leader.Unit.InAttackRange(visible))
            {
                leader.SetState(LeaderState.Attack);
                return;
            }

            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                repathTimer = leader.repathInterval;
                leader.Mover.GoTo(leader.LastKnownPos);
            }
        }

        Vector3 direction = leader.Mover.NextDirection();

        if (direction.sqrMagnitude < 0.0001f)
        {
            if (visible != null) return;

            // Llegue a donde lo vi por ultima vez y no hay nadie: miro alrededor y vuelvo a Idle
            searchTimer += Time.deltaTime;
            leader.transform.Rotate(0f, leader.searchTurnSpeed * Time.deltaTime, 0f);
            if (searchTimer >= leader.searchTime)
                leader.SetState(LeaderState.Idle);
            return;
        }

        leader.Move(direction, leader.chaseSpeed);
    }
}


public class LeaderAttack : states
{
    private readonly Leader leader;

    public LeaderAttack(Leader leader)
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
        Unit enemy = leader.Unit.FindVisibleEnemy();

        if (enemy == null)
        {
            leader.SetState(LeaderState.Chase);
            return;
        }

        leader.LastKnownPos = enemy.transform.position;

        if (!leader.Unit.InAttackRange(enemy))
        {
            leader.SetState(LeaderState.Chase);
            return;
        }

        leader.Face(enemy.transform.position);
        leader.Unit.TryAttack(enemy);
    }
}