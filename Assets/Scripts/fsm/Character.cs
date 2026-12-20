using UnityEngine;

public class Character : CharacterABS
{
    FSM<CharacterState> fsm;

    public static Transform cazador;
    //public Arma arma;
    public float radioDisparo;

    private void Awake()
    {
        cazador = gameObject.transform;
        fsm = new FSM<CharacterState>();

        //fsm.AddState(CharacterState.walk, new walk());
        //fsm.AddState(CharacterState.hunt, new hunt());

    }

    //pueba
    void Start()
    {
        fsm.SetState(CharacterState.hunt);
    }
    protected override void Update()
    {
        base.Update();
        fsm.StateUpdate();

        if (Input.GetKeyDown(KeyCode.W)) fsm.SetState(CharacterState.walk);
        if (Input.GetKeyDown(KeyCode.H)) fsm.SetState(CharacterState.hunt);
            
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioDisparo);
    }

}


enum CharacterState
{
    walk,
    hunt,
}