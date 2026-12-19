using UnityEngine;


public class Player : MonoBehaviour
{
    public float Velocidad = 6f;
    [SerializeField] CharacterController controller;

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");    
        Vector3 move = new Vector3(horizontal, 0f, vertical).normalized;
        controller.Move(-move * Velocidad * Time.deltaTime);
        if (move != Vector3.zero)
            transform.forward = move;
    }
}