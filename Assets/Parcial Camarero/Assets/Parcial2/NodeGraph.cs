using System.Collections.Generic;
using UnityEngine;

// Junta todos los nodos hijos, los conecta al empezar el juego
// y ofrece utilidades sobre el grafo.
public class NodeGraph : MonoBehaviour
{
    public static NodeGraph Instance { get; private set; }

    [Tooltip("Layer de las paredes (Obstacle)")]
    public LayerMask obstacleMask;

    [Tooltip("Distancia máxima para conectar dos nodos")]
    public float maxConnectionDistance = 16f;

    private List<Node> nodes = new List<Node>();

    private void Awake()
    {
        Instance = this;
        nodes = new List<Node>(GetComponentsInChildren<Node>());
        ConnectNodes();
    }

    // Conecta cada nodo con los que están cerca y se ven sin paredes en el medio.
    private void ConnectNodes()
    {
        foreach (Node a in nodes)
        {
            foreach (Node b in nodes)
            {
                if (a == b || a.neighbors.Contains(b)) continue;

                float distance = Vector3.Distance(a.transform.position, b.transform.position);
                if (distance <= maxConnectionDistance &&
                    HasClearPath(a.transform.position, b.transform.position))
                {
                    a.neighbors.Add(b);
                }
            }
        }
    }

    // Devuelve el nodo más cercano que se ve desde 'position'.
    // Si ninguno se ve, devuelve el más cercano de todos.
    public Node GetClosestNode(Vector3 position)
    {
        Node closestVisible = null;
        Node closestAny = null;
        float bestVisible = Mathf.Infinity;
        float bestAny = Mathf.Infinity;

        foreach (Node node in nodes)
        {
            float distance = Vector3.Distance(position, node.transform.position);

            if (distance < bestAny)
            {
                bestAny = distance;
                closestAny = node;
            }

            if (distance < bestVisible && HasClearPath(position, node.transform.position))
            {
                bestVisible = distance;
                closestVisible = node;
            }
        }

        return closestVisible != null ? closestVisible : closestAny;
    }

    // true si no hay ninguna pared entre 'from' y 'to'.
    public bool HasClearPath(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        return !Physics.Raycast(from, direction.normalized, direction.magnitude, obstacleMask);
    }
}