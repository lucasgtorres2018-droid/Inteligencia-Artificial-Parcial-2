using UnityEngine;


public class VistaNpc : MonoBehaviour
{
    public float viewRange = 10f;
    public float viewAngle = 90f;


    public LayerMask obstacleMask;
    public Color gizmoColor;

    public bool IsInFOV(Vector3 target)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude > viewRange) return false;
        if (Vector3.Angle(transform.forward, toTarget) > viewAngle / 2f) return false;

        return HasLineOfSight(target);
    }

    public bool CanSeePosition(Vector3 target)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude > viewRange) return false;

        return HasLineOfSight(target);
    }

    public bool HasLineOfSight(Vector3 target)
    {
        Vector3 origin = transform.position;
        target.y = origin.y; 
        Vector3 direction = target - origin;
        Debug.DrawRay(origin, direction, Color.red);
        return !Physics.Raycast(origin, direction.normalized, direction.magnitude, obstacleMask);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Vector3 origin = transform.position;
        int segments = 20;

        Vector3 previous = origin + Quaternion.Euler(0f, -viewAngle / 2f, 0f) * transform.forward * viewRange;
        Gizmos.DrawLine(origin, previous);

        for (int i = 1; i <= segments; i++)
        {
            float angle = -viewAngle / 2f + viewAngle * i / segments;
            Vector3 next = origin + Quaternion.Euler(0f, angle, 0f) * transform.forward * viewRange;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }

        Gizmos.DrawLine(origin, previous);
    }
}