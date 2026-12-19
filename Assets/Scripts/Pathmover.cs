using System.Collections.Generic;
using UnityEngine;


/// Logica de caminos compartida: voy derecho si tengo Line of Sight, si no uso Theta*.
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

    /// Arma el camino hacia target. Devuelve false si no hay camino (y deja el anterior como estaba).
    public bool GoTo(Vector3 target)
    {
        target.y = self.position.y;

        // Line of Sight directo
        if (fov.HasLineOfSight(target))
        {
            destination = target;
            usingPathfinding = false;
            path.Clear();
            path.Add(target);
            return true;
        }

        // Hay una pared en el medio: Theta*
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

    /// Direccion (plana y normalizada) hacia el proximo punto. Vector3.zero si no hay camino o ya llegue.
    public Vector3 NextDirection()
    {
        if (path.Count == 0) return Vector3.zero;

        // Si en el camino ya veo el destino final, voy directo
        if (usingPathfinding && fov.HasLineOfSight(destination))
        {
            usingPathfinding = false;
            path.Clear();
            path.Add(destination);
        }

        // Saco los puntos del principio que ya no hacen falta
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