using UnityEngine;
public enum LeaderState { Idle, MoveToPoint, Chase, Attack }

public class Leader : MonoBehaviour
{
    public bool controlledByUser = true;
    public Camera cam;

    public float speed = 5f;
    public float chaseSpeed = 5.5f;
    [SerializeField] float arriveDistance = 0.3f;
    public float turnSpeed = 10f;

    public ObstacleAvoidance avoidance = new ObstacleAvoidance();
    [SerializeField] float Margen = 0.5f;
    [SerializeField] LayerMask obstacleMask;
    [SerializeField] float clickClearRadius = 0.4f;

    [SerializeField] float PioPio = 1.5f;
    public float repathIntervalo = 0.25f;
    public float searchTime = 2f;
    public float searchTurnSpeed = 180f;

    public bool wanderWhenIdle = true;
    public float wanderWaitTime = 3f;

    public LeaderState currentState = LeaderState.Idle;

    private FSM<LeaderState> fsm;
    private Unit unit;
    private VistaNpc fov;
    private PathMover mover;

    public Unit Unit => unit;
    public PathMover Mover => mover;
    public Vector3 LastKnownPos { get; set; }
    public float PioPiohasta { get; set; }

    private void Awake()
    {
        unit = GetComponent<Unit>();
        fov = GetComponent<VistaNpc>();
        mover = new PathMover(transform, fov, arriveDistance);
        if (cam == null) cam = Camera.main;
        unit.OnDamaged += HandleDamaged;
        fsm = new FSM<LeaderState>();
        fsm.AddState(LeaderState.Idle, new LeaderIdle(this));
        fsm.AddState(LeaderState.MoveToPoint, new LeaderMove(this));
        fsm.AddState(LeaderState.Chase, new LeaderChase(this));
        fsm.AddState(LeaderState.Attack, new LeaderAttack(this));
    }

    private void Start()
    {
        SetState(LeaderState.Idle);
    }


    private void Update()
    {
        if (unit.IsDead) return;

        if (controlledByUser && Input.GetMouseButtonDown(0))
            HandleClick();

        fsm.StateUpdate();
    }

    public void SetState(LeaderState newState)
    {
        currentState = newState;
        fsm.SetState(newState);
    }


    private void HandleDamaged(Unit attacker)
    {
        if (attacker == null || attacker.IsDead) return;
        if (currentState == LeaderState.Chase || currentState == LeaderState.Attack) return;
        if (Time.time < PioPiohasta) return;
        if (unit.FindVisibleEnemy() != null) return;

        LastKnownPos = attacker.transform.position;
        SetState(LeaderState.Chase);
    }

    private void HandleClick()
    {
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));

        if (!plane.Raycast(ray, out float enter)) return;
        Vector3 point = ray.GetPoint(enter);
        if (Physics.CheckSphere(point, clickClearRadius, obstacleMask)) return;
        if (!mover.GoTo(point)) return;

        PioPiohasta = Time.time + PioPio;
        SetState(LeaderState.MoveToPoint);
    }

    public bool Wander()
    {
        NodeScript node = NodosManager.Instance.GetRandomNode();
        if (node == null) return false;
        if (!mover.GoTo(node.transform.position)) return false;

        PioPiohasta = 0f;
        SetState(LeaderState.MoveToPoint);
        return true;
    }

    public void Move(Vector3 direction, float moveSpeed)
    {
        Vector3 adjusted = avoidance.Adjust(transform.position, direction);
        if (Blocked(adjusted, moveSpeed))
            adjusted = direction;

        Face(transform.position + adjusted);
        transform.position += adjusted * moveSpeed * Time.deltaTime;
    }

    private bool Blocked(Vector3 direction, float moveSpeed)
    {
        if (direction.sqrMagnitude < 0.0001f) return false;
        float distance = direction.magnitude * moveSpeed * Time.deltaTime + Margen;
        return Physics.Raycast(transform.position, direction.normalized, distance, fov.obstacleMask);
    }

    public void Face(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;
        Quaternion look = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, avoidance.lookAhead);

        if (mover == null) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < mover.Path.Count; i++)
        {
            Vector3 from = i == 0 ? transform.position : mover.Path[i - 1];
            Gizmos.DrawLine(from, mover.Path[i]);
        }
    }

    private void OnDestroy()
    {
        if (unit != null) unit.OnDamaged -= HandleDamaged;
    }
}