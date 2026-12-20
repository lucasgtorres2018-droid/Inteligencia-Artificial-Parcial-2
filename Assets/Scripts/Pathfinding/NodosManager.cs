using System.Collections.Generic;
using UnityEngine;


public class NodosManager : MonoBehaviour
{
    public static NodosManager Instance { get; private set; }

    public LayerMask obstacleMask;
    public float maxConnectionDistance = 16f;

    [Tooltip("0 = raycast simple. Mayor a 0 = SphereCast, para que los caminos no rocen las esquinas de las paredes.")]
    public float agentRadius = 0f;

    [Tooltip("Si esta activo, los vecinos se calculan solos al iniciar (pisa los que hayas puesto a mano).")]
    public bool autoConnect = true;

    private List<NodeScript> nodes = new List<NodeScript>();

    private void Awake()
    {
        Instance = this;
        nodes.AddRange(FindObjectsByType<NodeScript>(FindObjectsSortMode.None));

        if (autoConnect)
            ConnectNodes();
    }

    private void ConnectNodes()
    {
        foreach (NodeScript node in nodes)
            node.neighbors.Clear();

        for (int i = 0; i < nodes.Count; i++)
        {
            for (int j = i + 1; j < nodes.Count; j++)
            {
                Vector3 a = nodes[i].transform.position;
                Vector3 b = nodes[j].transform.position;

                if (Vector3.Distance(a, b) > maxConnectionDistance) continue;
                if (!ClearPath(a, b)) continue;

                nodes[i].neighbors.Add(nodes[j]);
                nodes[j].neighbors.Add(nodes[i]);
            }
        }
    }

    public NodeScript GetClosestNode(Vector3 position)
    {
        NodeScript closestVisible = null;
        NodeScript closestAny = null;
        float bestVisible = Mathf.Infinity;
        float bestAny = Mathf.Infinity;

        foreach (NodeScript node in nodes)
        {
            float distance = Vector3.Distance(position, node.transform.position);

            if (distance < bestAny)
            {
                bestAny = distance;
                closestAny = node;
            }

            if (distance < bestVisible && ClearPath(position, node.transform.position))
            {
                bestVisible = distance;
                closestVisible = node;
            }
        }

        return closestVisible != null ? closestVisible : closestAny;
    }

    public NodeScript GetRandomNode()
    {
        if (nodes.Count == 0) return null;
        return nodes[Random.Range(0, nodes.Count)];
    }

    /// Nodo cercano que mas lejos queda de la amenaza (y mejor si la amenaza no lo ve).
    /// Solo considera nodos mas lejanos a la amenaza de lo que estoy yo. Devuelve null si no hay ninguno.
    public NodeScript GetFleeNode(Vector3 from, Vector3 threat, float searchRadius, float hiddenBonus, float travelPenalty = 0.3f)
    {
        NodeScript best = null;
        float bestScore = float.NegativeInfinity;
        float fromThreat = FlatDistance(from, threat);

        foreach (NodeScript node in nodes)
        {
            Vector3 p = node.transform.position;

            float travel = FlatDistance(from, p);
            if (travel > searchRadius || travel < 1f) continue;

            float threatDistance = FlatDistance(p, threat);
            if (threatDistance <= fromThreat) continue;

            float score = threatDistance - travel * travelPenalty;

            // Bonus: la amenaza no tiene linea de vista a este nodo (queda detras de una pared)
            if (!ClearPath(threat, p)) score += hiddenBonus;

            if (score > bestScore)
            {
                bestScore = score;
                best = node;
            }
        }

        return best;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    public bool ClearPath(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        float distance = direction.magnitude;
        if (distance < 0.001f) return true;

        if (agentRadius > 0f)
            return !Physics.SphereCast(from, agentRadius, direction.normalized, out _, distance, obstacleMask);

        return !Physics.Raycast(from, direction.normalized, distance, obstacleMask);
    }

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = Color.green;
        foreach (NodeScript node in nodes)
        {
            foreach (NodeScript neighbor in node.neighbors)
            {
                if (neighbor != null)
                    Gizmos.DrawLine(node.transform.position, neighbor.transform.position);
            }
        }
    }
}