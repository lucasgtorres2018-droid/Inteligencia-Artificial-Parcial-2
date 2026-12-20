using UnityEngine;

public class Camara : MonoBehaviour
{
    private void Update()
    {
        if (Input.GetKey(KeyCode.W)) transform.position += transform.up/2;
        if (Input.GetKey(KeyCode.A)) transform.position -= transform.right/2;
        if (Input.GetKey(KeyCode.S)) transform.position -= transform.up/2;
        if (Input.GetKey(KeyCode.D)) transform.position += transform.right/2;
        if (Input.mouseScrollDelta.y > 0) GetComponent<Camera>().fieldOfView -= 2;
        if (Input.mouseScrollDelta.y < 0) GetComponent<Camera>().fieldOfView += 2;
    }
}
