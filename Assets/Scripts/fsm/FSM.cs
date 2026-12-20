using System.Collections.Generic;


public class FSM <T>
{
    Dictionary<T, states> Dic_state = new();

    states currentstate;

    public void AddState(T newstate, states state)
    {
        if (Dic_state.ContainsKey(newstate)) return;
        Dic_state.Add(newstate, state);
    }

    public void SetState(T newstate)
    {
        if (!Dic_state.ContainsKey(newstate)) return;
        if (currentstate == Dic_state[newstate]) return;

        if (currentstate != null)
        {
            currentstate.OnExit();
        }
        currentstate = Dic_state[newstate];
        currentstate.OnEnter();
    }

    public void StateUpdate()
    {
        if (currentstate != null)
        {
            currentstate.OnUpdate();
        }
    }
}
