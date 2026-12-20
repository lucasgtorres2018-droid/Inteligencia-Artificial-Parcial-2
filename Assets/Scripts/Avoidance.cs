using UnityEngine;

[System.Serializable]
public class ObstacleAvoidance
{

    public LayerMask mask;
    public float agentRadius = 0.5f;
    public float lookAhead = 3f;
    public float Margen = 0.3f;
    public float weight = 3f;

    private static readonly Collider[] buffer = new Collider[16];

    public Vector3 Adjust(Vector3 position, Vector3 desired)
    {
        desired.y = 0f;
        float magnitude = desired.magnitude;
        if (mask.value == 0 || magnitude < 0.0001f) return desired;

        Vector3 direction = desired / magnitude;
        float clearance = agentRadius + Margen;

        int count = Physics.OverlapSphereNonAlloc(position, lookAhead + agentRadius, buffer, mask, QueryTriggerInteraction.Ignore);
        Vector3 avoid = Vector3.zero;

        for (int i = 0; i < count; i++)
        {
            Collider col = buffer[i];

            Vector3 closest = col.ClosestPoint(position);
            Vector3 toObstacle = closest - position;
            toObstacle.y = 0f;

            if (toObstacle.sqrMagnitude < 0.0001f)
            {
                Vector3 outward = position - col.bounds.center;
                outward.y = 0f;
                if (outward.sqrMagnitude > 0.0001f) avoid += outward.normalized;
                continue;
            }

            float along = Vector3.Dot(toObstacle, direction);
            if (along <= 0f || along > lookAhead) continue;

            Vector3 lateral = toObstacle - direction * along;
            float lateralDistance = lateral.magnitude;
            if (lateralDistance >= clearance) continue;

            Vector3 side = lateralDistance > 0.01f
                ? -lateral / lateralDistance
                : Vector3.Cross(Vector3.up, direction);

            float urgency = Mathf.Clamp01(1f - along / lookAhead);
            avoid += side * urgency;
        }

        if (avoid.sqrMagnitude < 0.0001f) return desired;

        Vector3 result = direction + avoid * weight;
        result.y = 0f;
        return result.normalized * magnitude;
    }
}