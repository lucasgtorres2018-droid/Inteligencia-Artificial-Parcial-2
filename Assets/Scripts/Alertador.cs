using System.Collections.Generic;
using UnityEngine;


public class Alertador : MonoBehaviour
{
    public static Alertador Instance { get; private set; }

    private readonly List<NPC> npcs = new List<NPC>();

    private void Awake()
    {
        Instance = this;
    }

    public void add(NPC npc)
    {
        if (!npcs.Contains(npc))
            npcs.Add(npc);
    }

   
    public void AlertAll(Vector3 playerPosition, NPC alerter)
    {
        foreach (NPC npc in npcs)
        {
            if (npc != alerter)
                npc.ReceiveAlert(playerPosition);
        }
    }
}