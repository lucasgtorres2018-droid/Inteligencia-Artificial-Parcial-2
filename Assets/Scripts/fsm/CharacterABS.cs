using UnityEngine;


public abstract class CharacterABS : MonoBehaviour
{
    [SerializeField]public float maxVel;
    [SerializeField]public float maxforce;
    public Vector3 vel;
    public Vector3 velocity { get { return vel; } }

    public virtual void Addforce (Vector3 dir)
    {
        vel = Vector3.ClampMagnitude(vel + dir, maxVel);
    }

    protected virtual void Update()
    {
        transform.position += vel * Time.deltaTime;
        transform.forward = vel;
    }
}
