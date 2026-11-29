using System.Collections.Generic;
using UnityEngine;

// Un punto del grafo de navegacion.
public class Node : MonoBehaviour
{
    // Nodos a los que se puede ir directo desde este (sin paredes en el medio).
    public List<Node> neighbors = new List<Node>();

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(transform.position, 0.3f);

        Gizmos.color = Color.cyan;
        foreach (Node neighbor in neighbors)
        {
            if (neighbor != null)
                Gizmos.DrawLine(transform.position, neighbor.transform.position);
        }
    }
}