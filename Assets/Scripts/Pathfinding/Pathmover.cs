using System.Collections.Generic;
using UnityEngine;

public class PathMover
{
    private readonly Transform self;
    private readonly VistaNpc fov;
    private readonly float arriveDistance;
    private readonly List<Vector3> path = new List<Vector3>();
    private Vector3 destination;
    private bool usingPathfinding;

    public bool HasPath => path.Count > 0;
    public IReadOnlyList<Vector3> Path => path;

    public PathMover(Transform self, VistaNpc fov, float arriveDistance)
    {
        this.self = self;
        this.fov = fov;
        this.arriveDistance = arriveDistance;
    }

    public void Clear()
    {
        path.Clear();
        usingPathfinding = false;
    }

    public bool GoTo(Vector3 target)
    {
        target.y = self.position.y;
        if (fov.HasLineOfSight(target))
        {
            destination = target;
            usingPathfinding = false;
            path.Clear();
            path.Add(target);
            return true;
        }

        NodeScript startNode = NodosManager.Instance.GetClosestNode(self.position);
        NodeScript endNode = NodosManager.Instance.GetClosestNode(target);
        List<NodeScript> nodePath = PathfindingTheta.FindPath(startNode, endNode);

        if (nodePath.Count == 0) return false;

        destination = target;
        usingPathfinding = true;
        path.Clear();

        foreach (NodeScript node in nodePath)
        {
            Vector3 point = node.transform.position;
            point.y = self.position.y;
            path.Add(point);
        }
        path.Add(target);
        while (path.Count >= 2 && fov.HasLineOfSight(path[1]))
            path.RemoveAt(0);
        return true;
    }

    public Vector3 NextDirection()
    {
        if (path.Count == 0) return Vector3.zero;

        if (usingPathfinding && fov.HasLineOfSight(destination))
        {
            usingPathfinding = false;
            path.Clear();
            path.Add(destination);
        }

        while (path.Count >= 2 && fov.HasLineOfSight(path[1]))
            path.RemoveAt(0);

        while (path.Count > 0)
        {
            Vector3 next = path[0];
            next.y = self.position.y;
            Vector3 direction = next - self.position;

            if (direction.magnitude <= arriveDistance)
            {
                path.RemoveAt(0);
                continue;
            }
            return direction.normalized;
        }
        return Vector3.zero;
    }
}