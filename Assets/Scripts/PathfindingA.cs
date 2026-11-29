using System.Collections.Generic;
using UnityEngine;


public static class PathfindingA
{
    public static List<NodeScript> FindPath(NodeScript start, NodeScript goal)
    {
        List<NodeScript> emptyPath = new List<NodeScript>();
        if (start == null || goal == null) return emptyPath;

        List<NodeScript> openList = new List<NodeScript> { start };
        HashSet<NodeScript> closedSet = new HashSet<NodeScript>();
        Dictionary<NodeScript, NodeScript> cameFrom = new Dictionary<NodeScript, NodeScript>();
        Dictionary<NodeScript, float> gScore = new Dictionary<NodeScript, float>();
        Dictionary<NodeScript, float> fScore = new Dictionary<NodeScript, float>();

        gScore[start] = 0f;
        fScore[start] = Heuristic(start, goal);

        while (openList.Count > 0)
        {
            // 1. El nodo de Open con menor f
            NodeScript current = openList[0];
            foreach (NodeScript node in openList)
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

            foreach (NodeScript neighbor in current.neighbors)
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

        return emptyPath;
    }

    private static float Heuristic(NodeScript a, NodeScript b)
    {
        return Distance(a, b);
    }

    private static float Distance(NodeScript a, NodeScript b)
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