using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ComputerPaddle : Paddle
{
    [SerializeField] private float slowingDistance = 0.6f;

    private float baseSpeed;
    private float baseSlowingDistance;
    private bool isTwoPlayerMode;
    private float humanMoveInput;

    protected override void Awake()
    {
        base.Awake();
        baseSpeed = speed;
        baseSlowingDistance = slowingDistance;
    }

    public void SetTwoPlayerMode(bool twoPlayer)
    {
        isTwoPlayerMode = twoPlayer;
        if (twoPlayer)
            speed = baseSpeed;
    }

    // difficulty: 0 = Easy, 1 = Normal, 2 = Hard
    public void SetDifficulty(float speedMultiplier, int difficulty)
    {
        if (isTwoPlayerMode)
            return;

        speed = baseSpeed * speedMultiplier;

        if (difficulty == 0)
            slowingDistance = baseSlowingDistance * 1.25f;
        else if (difficulty == 2)
            slowingDistance = baseSlowingDistance * 0.80f;
        else
            slowingDistance = baseSlowingDistance;
    }

    private void Update()
    {
        if (!isTwoPlayerMode)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        // Left paddle uses W/S; Right paddle uses Up/Down arrows
        bool isLeftPaddle = rb.position.x < 0f;
        bool moveUp = isLeftPaddle ? keyboard.wKey.isPressed : keyboard.upArrowKey.isPressed;
        bool moveDown = isLeftPaddle ? keyboard.sKey.isPressed : keyboard.downArrowKey.isPressed;

        if (moveUp && !moveDown)
            humanMoveInput = 1f;
        else if (moveDown && !moveUp)
            humanMoveInput = -1f;
        else
            humanMoveInput = 0f;
    }

    protected override void FixedUpdate()
    {
        if (isTwoPlayerMode)
        {
            rb.linearVelocity = new Vector2(0f, humanMoveInput * speed);
            base.FixedUpdate();
            return;
        }

        Rigidbody2D targetBall = FindBestTargetBall();

        float targetY = targetBall != null ? targetBall.position.y : 0f;
        float distanceY = targetY - rb.position.y;

        float speedFactor = Mathf.Clamp(distanceY / slowingDistance, -1f, 1f);
        rb.linearVelocity = new Vector2(0f, speedFactor * speed);

        base.FixedUpdate();
    }

    private Rigidbody2D FindBestTargetBall()
    {
        if (GameManager.Instance == null)
            return null;

        IReadOnlyList<Ball> balls = GameManager.Instance.ActiveBalls;
        bool computerIsOnLeft = rb.position.x < 0f;

        Rigidbody2D earliestBall = null;
        float earliestArrivalTime = float.MaxValue;

        for (int i = 0; i < balls.Count; i++)
        {
            Ball b = balls[i];
            if (b == null || b.Rb == null || b.Rb.linearVelocity.sqrMagnitude < 0.01f)
                continue;

            float vx = b.Rb.linearVelocity.x;
            bool movingTowardComputer = computerIsOnLeft ? vx < -0.05f : vx > 0.05f;
            if (!movingTowardComputer)
                continue;

            // Ignore balls that have already passed behind the paddle's X line
            float signedDistanceX = computerIsOnLeft
                ? (b.Rb.position.x - rb.position.x)
                : (rb.position.x - b.Rb.position.x);

            if (signedDistanceX < -0.1f)
                continue;

            float arrivalTime = Mathf.Max(0f, signedDistanceX) / Mathf.Abs(vx);
            if (arrivalTime < earliestArrivalTime)
            {
                earliestArrivalTime = arrivalTime;
                earliestBall = b.Rb;
            }
        }

        return earliestBall;
    }
}