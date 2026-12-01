using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerPaddle : Paddle
{
    private float moveInput;
    private bool isTwoPlayerMode;

    public void SetTwoPlayerMode(bool twoPlayer)
    {
        isTwoPlayerMode = twoPlayer;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        bool moveUp;
        bool moveDown;

        if (isTwoPlayerMode)
        {
            // Left paddle uses W/S; Right paddle uses Up/Down arrows
            bool isLeftPaddle = rb.position.x < 0f;
            moveUp = isLeftPaddle ? keyboard.wKey.isPressed : keyboard.upArrowKey.isPressed;
            moveDown = isLeftPaddle ? keyboard.sKey.isPressed : keyboard.downArrowKey.isPressed;
        }
        else
        {
            moveUp = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            moveDown = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
        }

        if (moveUp && !moveDown)
            moveInput = 1f;
        else if (moveDown && !moveUp)
            moveInput = -1f;
        else
            moveInput = 0f;
    }

    protected override void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(0f, moveInput * speed);
        base.FixedUpdate();
    }
}