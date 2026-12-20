using System.Collections.Generic;
using UnityEngine;


public static class PathfindingTheta
{
    public static List<NodeScript> FindPath(NodeScript start, NodeScript goal)
    {
        List<NodeScript> Vacio = new List<NodeScript>();

        if (start == null || goal == null) return Vacio;

        List<NodeScript> openList = new List<NodeScript> { start };
        HashSet<NodeScript> closedSet = new HashSet<NodeScript>();
        Dictionary<NodeScript, NodeScript> cameFrom = new Dictionary<NodeScript, NodeScript>();
        Dictionary<NodeScript, float> PuntosA = new Dictionary<NodeScript, float>();
        Dictionary<NodeScript, float> PuntosB = new Dictionary<NodeScript, float>();

        PuntosA[start] = 0f;
        PuntosB[start] = funcion(start, goal);

        while (openList.Count > 0)
        {
            NodeScript current = openList[0];
            foreach (NodeScript node in openList)
            {
                if (PuntosB[node] < PuntosB[current])
                    current = node;
            }

            if (current == goal)
                return ReconstructPath(cameFrom, current);

            openList.Remove(current);
            closedSet.Add(current);

            
            NodeScript parent = cameFrom.ContainsKey(current) ? cameFrom[current] : null;

            foreach (NodeScript neighbor in current.neighbors)
            {
                if (neighbor == null || closedSet.Contains(neighbor)) continue;

                NodeScript newParent;
                float tentativeG;

                if (parent != null && NodosManager.Instance.ClearPath(parent.transform.position, neighbor.transform.position))
                {
                    newParent = parent;
                    tentativeG = PuntosA[parent] + Distancia(parent, neighbor);
                }
                else
                {
                    newParent = current;
                    tentativeG = PuntosA[current] + Distancia(current, neighbor);
                }

                if (!PuntosA.ContainsKey(neighbor) || tentativeG < PuntosA[neighbor])
                {
                    cameFrom[neighbor] = newParent;
                    PuntosA[neighbor] = tentativeG;
                    PuntosB[neighbor] = tentativeG + funcion(neighbor, goal);

                    if (!openList.Contains(neighbor))
                        openList.Add(neighbor);
                }
            }
        }

        return Vacio;
    }

    private static float funcion(NodeScript a, NodeScript b)
    {
        return Distancia(a, b);
    }

    private static float Distancia(NodeScript a, NodeScript b)
    {
        return Vector3.Distance(a.transform.position, b.transform.position);
    }

    private static List<NodeScript> ReconstructPath(Dictionary<NodeScript, NodeScript> cameFrom, NodeScript current)
    {
        List<NodeScript> path = new List<NodeScript> { current };
        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Add(current);
        }
        path.Reverse();
        return path;
    }
}