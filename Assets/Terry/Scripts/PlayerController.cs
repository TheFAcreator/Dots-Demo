using UnityEngine;

[AddComponentMenu("Terrain/Player Controller")]
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 25f;
    public float jumpForce = 15f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        Physics.gravity *= 10;
    }

    void FixedUpdate()
    {
        Vector3 move = Vector3.zero;

        if (Input.GetKey(KeyCode.W))
            move += transform.forward;

        if (Input.GetKey(KeyCode.S))
            move += -transform.forward;

        if (Input.GetKey(KeyCode.A))
            move += -transform.right;

        if (Input.GetKey(KeyCode.D))
            move += transform.right;

        move = move.normalized;
        move *= moveSpeed;

        rb.linearVelocity = new Vector3(move.x, rb.linearVelocity.y, move.z);

        if (Input.GetKey(KeyCode.Space))
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Force);
        }
    }
}