using System.Collections.Generic;
using UnityEngine;


public class Alertador : MonoBehaviour
{
    public static Alertador Instance { get; private set; }

    private readonly List<NPCController> npcs = new List<NPCController>();

    private void Awake()
    {
        Instance = this;
    }

    public void add(NPCController npc)
    {
        if (!npcs.Contains(npc))
            npcs.Add(npc);
    }

   
    public void AlertAll(Vector3 playerPosition, NPCController alerter)
    {
        foreach (NPCController npc in npcs)
        {
            if (npc != alerter)
                npc.ReceiveAlert(playerPosition);
        }
    }
}