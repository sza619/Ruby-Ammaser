using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public bool isGrounded = false;

    void FixedUpdate()
    {
        Jump();
    }

    void Jump()
    {
        if(Input.GetButtonDown("Jump") && isGrounded== true)
        {
            SFXscript.PlaySound("jumpsound");
<<<<<<< HEAD
            gameObject.GetComponent<Rigidbody2D>().AddForce(new Vector2(0, 11f), ForceMode2D.Impulse);
=======
            gameObject.GetComponent<Rigidbody2D>().AddForce(new Vector2(0, 10.5f), ForceMode2D.Impulse);
>>>>>>> 015c0688e53adee06731dabd1f2bf62dceb8d145
        }
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("CorrectRuby"))
        {
            Destroy(other.gameObject);
        }
    }
}
