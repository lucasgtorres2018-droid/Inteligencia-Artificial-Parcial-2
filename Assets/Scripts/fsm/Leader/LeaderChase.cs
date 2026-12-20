using UnityEngine;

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
        repathTimer = leader.repathIntervalo;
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
                repathTimer = leader.repathIntervalo;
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