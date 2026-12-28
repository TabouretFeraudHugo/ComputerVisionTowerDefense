using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovementManager : MonoBehaviour
{
    public InputActionReference Move;
    private Vector2 direction;
    public float speed = 2f;

    public GameObject player;

    void OnEnable()
    {
        Move.action.performed += OnMoveActionPerformed;
        Move.action.canceled += OnMoveActionCanceled;
        Move.action.Enable();
    }

    void OnDisable()
    {
        Move.action.performed -= OnMoveActionPerformed;
        Move.action.canceled -= OnMoveActionCanceled;
        Move.action.Disable();
    }
   
    private void OnMoveActionPerformed(InputAction.CallbackContext context)
    {
        direction = context.ReadValue<Vector2>();
    }

    private void OnMoveActionCanceled(InputAction.CallbackContext context)
    {
        direction = Vector2.zero;
    }

    // Update is called once per frame
    void Update()
    {
        player.transform.Translate(direction * speed * Time.deltaTime);
    }


}
