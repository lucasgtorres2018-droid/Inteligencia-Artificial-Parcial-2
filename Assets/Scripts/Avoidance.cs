using UnityEngine;


/// Obstacle Avoidance por steering: empuja lateralmente al agente lejos de obstaculos chicos que tiene adelante.
[System.Serializable]
public class ObstacleAvoidance
{
    [Tooltip("Capa de los obstaculos chicos. NO pongas aca las paredes ni la capa de los agentes.")]
    public LayerMask mask;
    [Tooltip("Radio aproximado del agente.")]
    public float agentRadius = 0.5f;
    [Tooltip("Hasta que distancia hacia adelante mira.")]
    public float lookAhead = 3f;
    [Tooltip("Espacio extra a dejar entre el agente y el obstaculo.")]
    public float margin = 0.3f;
    [Tooltip("Que tanto pesa el desvio frente a la direccion original.")]
    public float weight = 3f;

    private static readonly Collider[] buffer = new Collider[16];

    /// Devuelve la direccion deseada corregida para esquivar. Conserva la magnitud original.
    public Vector3 Adjust(Vector3 position, Vector3 desired)
    {
        desired.y = 0f;
        float magnitude = desired.magnitude;
        if (mask.value == 0 || magnitude < 0.0001f) return desired;

        Vector3 direction = desired / magnitude;
        float clearance = agentRadius + margin;

        int count = Physics.OverlapSphereNonAlloc(position, lookAhead + agentRadius, buffer, mask, QueryTriggerInteraction.Ignore);
        Vector3 avoid = Vector3.zero;

        for (int i = 0; i < count; i++)
        {
            Collider col = buffer[i];

            Vector3 closest = col.ClosestPoint(position);
            Vector3 toObstacle = closest - position;
            toObstacle.y = 0f;

            // Estoy pegado o adentro del collider: me alejo de su centro
            if (toObstacle.sqrMagnitude < 0.0001f)
            {
                Vector3 outward = position - col.bounds.center;
                outward.y = 0f;
                if (outward.sqrMagnitude > 0.0001f) avoid += outward.normalized;
                continue;
            }

            // Solo me importan los que estan adelante y dentro del alcance
            float along = Vector3.Dot(toObstacle, direction);
            if (along <= 0f || along > lookAhead) continue;

            // Y solo si caen en mi camino (a menos de "clearance" de mi linea de avance)
            Vector3 lateral = toObstacle - direction * along;
            float lateralDistance = lateral.magnitude;
            if (lateralDistance >= clearance) continue;

            // Empujo hacia el lado contrario al obstaculo (si esta justo de frente, esquivo por la derecha)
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