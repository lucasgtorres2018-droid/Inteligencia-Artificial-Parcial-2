using System.Collections.Generic;
using UnityEngine;


public class NodosManager : MonoBehaviour
{
    public static NodosManager Instance { get; private set; }

    
    public LayerMask obstacleMask;
    public float maxConnectionDistance = 16f;

    private List<NodeScript> nodes = new List<NodeScript>();

    private void Awake()
    {
        Instance = this;
        nodes.AddRange(FindObjectsByType<NodeScript>(FindObjectsSortMode.None));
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


    public bool ClearPath(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        return !Physics.Raycast(from, direction.normalized, direction.magnitude, obstacleMask);
    }
}