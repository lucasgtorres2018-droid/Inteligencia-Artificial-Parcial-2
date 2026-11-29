using UnityEngine;

// Campo de vision del NPC: rango + angulo + paredes.
public class FieldOfView : MonoBehaviour
{
    public float viewRange = 10f;

    [Range(0f, 360f)]
    public float viewAngle = 90f;

    [Tooltip("Layer de las paredes (Obstacle)")]
    public LayerMask obstacleMask;

    public Color gizmoColor = Color.yellow;

    // Rango + angulo + linea de vision. Para detectar al jugador.
    public bool IsInFOV(Vector3 target)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude > viewRange) return false;
        if (Vector3.Angle(transform.forward, toTarget) > viewAngle / 2f) return false;

        return HasLineOfSight(target);
    }

    // Rango + linea de vision (sin angulo). Para waypoints y posiciones alertadas.
    public bool CanSeePosition(Vector3 target)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude > viewRange) return false;

        return HasLineOfSight(target);
    }

    // true si ninguna pared corta el rayo entre el NPC y el punto.
    public bool HasLineOfSight(Vector3 target)
    {
        Vector3 origin = transform.position;
        target.y = origin.y; // el rayo va horizontal, a la altura de los ojos
        Vector3 direction = target - origin;

        return !Physics.Raycast(origin, direction.normalized, direction.magnitude, obstacleMask);
    }

    // Dibuja el cono de vision en la vista Scene (y en Game si activas Gizmos).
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