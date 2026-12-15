using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerControls : MonoBehaviour
{
    public Rigidbody2D rigidBody2D;
    // Movement speed multiplier for the character
    public float speed = 5f;
    public float vspeed = 2f;

    [Header("Input")]
    // Reference to the PlayerInput component handling input actions
    public PlayerInput playerInput;

    // Reference to the 2D physics body
    private Rigidbody2D rb;

    // Stores the horizontal movement value (-1 for left, 1 for right)
    private float horizontalInput;

    //Vertical input
    private float verticalInput;

    bool isFloatActive;

    // Runs once when the script instance is being loaded
    void Awake()
    {
        // Cache the Rigidbody2D component for better performance
        rb = GetComponent<Rigidbody2D>();
    }

    // Runs at a fixed time interval
    void FixedUpdate()
    {
        // Apply vertical speed
        //rb.linearVelocity = new Vector2(verticalInput * vspeed, rb.linearVelocity.x);
        // Apply horizontal speed
        rb.linearVelocity = new Vector2(horizontalInput * speed, rb.linearVelocity.y);

        if (isFloatActive)
        {
            rb.AddForce(transform.up * vspeed);
        }
    }

    public void OnMove(InputValue value)
    {
        // Read the 2D input vector and extract only the X axis
        horizontalInput = value.Get<Vector2>().x;
    }

    private IEnumerator FloatingCoroutine(float duration)
    {
        isFloatActive = true;
        rigidBody2D.mass = 0;
        yield return new WaitForSeconds(duration);
        rigidBody2D.mass = 10;
        isFloatActive = false;
        //StartCoroutine(Coroutine(5f));

    }

    public void BatButtonPressed()
    {

        StartCoroutine(FloatingCoroutine(2f));

    }

}

