using System.Collections.Generic;
using UnityEngine;

// Reparte las alertas entre todos los NPCs.
public class AlertManager : MonoBehaviour
{
    public static AlertManager Instance { get; private set; }

    private readonly List<NPCController> npcs = new List<NPCController>();

    private void Awake()
    {
        Instance = this;
    }

    public void Register(NPCController npc)
    {
        if (!npcs.Contains(npc))
            npcs.Add(npc);
    }

    // Avisa a todos los NPCs (menos al que aviso) donde se vio al jugador.
    public void AlertAll(Vector3 playerPosition, NPCController sender)
    {
        foreach (NPCController npc in npcs)
        {
            if (npc != sender)
                npc.ReceiveAlert(playerPosition);
        }
    }
}