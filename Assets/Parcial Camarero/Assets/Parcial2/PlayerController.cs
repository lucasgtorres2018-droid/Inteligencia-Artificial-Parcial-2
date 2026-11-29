using UnityEngine;



public class PlayerController : MonoBehaviour
{
    public float speed = 6f;


    public Transform startPoint;

    private CharacterController controller;

    private void Start()
    {
        controller = GetComponent<CharacterController>();

        if (startPoint != null)
        {
            controller.enabled = false;
            transform.position = new Vector3(startPoint.position.x, transform.position.y, startPoint.position.z);
            controller.enabled = true;
        }
    }

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 move = new Vector3(horizontal, 0f, vertical).normalized;
        controller.Move(move * speed * Time.deltaTime);

        if (move != Vector3.zero)
            transform.forward = move; 
    }
}