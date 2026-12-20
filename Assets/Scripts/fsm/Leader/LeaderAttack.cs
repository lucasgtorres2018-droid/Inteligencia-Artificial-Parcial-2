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