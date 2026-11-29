using System.Collections.Generic;
using UnityEngine;

// Implementación de A* sobre el grafo de nodos.
public static class AStar
{
    public static List<Node> FindPath(Node start, Node goal)
    {
        List<Node> emptyPath = new List<Node>();
        if (start == null || goal == null) return emptyPath;

        List<Node> openList = new List<Node> { start };
        HashSet<Node> closedSet = new HashSet<Node>();
        Dictionary<Node, Node> cameFrom = new Dictionary<Node, Node>();
        Dictionary<Node, float> gScore = new Dictionary<Node, float>();
        Dictionary<Node, float> fScore = new Dictionary<Node, float>();

        gScore[start] = 0f;
        fScore[start] = Heuristic(start, goal);

        while (openList.Count > 0)
        {
            // 1. El nodo de Open con menor f
            Node current = openList[0];
            foreach (Node node in openList)
            {
                if (fScore[node] < fScore[current])
                    current = node;
            }

            // 2. ¿Llegamos?
            if (current == goal)
                return ReconstructPath(cameFrom, current);

            // 3. Lo pasamos a Closed y revisamos sus vecinos
            openList.Remove(current);
            closedSet.Add(current);

            foreach (Node neighbor in current.neighbors)
            {
                if (neighbor == null || closedSet.Contains(neighbor)) continue;

                float tentativeG = gScore[current] + Distance(current, neighbor);

                if (!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor])
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    fScore[neighbor] = tentativeG + Heuristic(neighbor, goal);

                    if (!openList.Contains(neighbor))
                        openList.Add(neighbor);
                }
            }
        }

        // 4. Open vacía: no hay camino
        return emptyPath;
    }

    private static float Heuristic(Node a, Node b)
    {
        return Distance(a, b);
    }

    private static float Distance(Node a, Node b)
    {
        return Vector3.Distance(a.transform.position, b.transform.position);
    }

    private static List<Node> ReconstructPath(Dictionary<Node, Node> cameFrom, Node current)
    {
        List<Node> path = new List<Node> { current };
        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Add(current);
        }
        path.Reverse(); // estaba de destino a inicio, lo damos vuelta
        return path;
    }
}