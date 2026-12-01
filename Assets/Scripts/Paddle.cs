using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class Paddle : MonoBehaviour
{
    [Header("Movement & Physics")]
    [SerializeField] protected float speed = 10f;

    [Tooltip("Maximum vertical distance from center (0) the paddle can travel at normal size.")]
    [SerializeField] private float maxY = 4.25f;

    [Tooltip("Deflects the ball at sharper angles the further it strikes from the center of the paddle.")]
    [SerializeField] private bool useDynamicBounce = true;

    [Tooltip("Maximum deflection angle in degrees when hitting the very tip of the paddle.")]
    [SerializeField] private float maxBounceAngle = 48f;

    protected Rigidbody2D rb;
    private float lastBounceTime = -1f;
    private Vector3 initialScale;
    private float effectiveMaxY;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        initialScale = transform.localScale;
        effectiveMaxY = maxY;
    }

    public void SetHeightScale(float heightMultiplier)
    {
        transform.localScale = new Vector3(
            initialScale.x,
            initialScale.y * heightMultiplier,
            initialScale.z
        );

        // Allow smaller paddles to travel further toward the top/bottom walls
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            float normalHalfHeight = col.bounds.extents.y / heightMultiplier;
            float currentHalfHeight = col.bounds.extents.y;
            effectiveMaxY = maxY + (normalHalfHeight - currentHalfHeight);
        }
    }

    protected virtual void FixedUpdate()
    {
        // Stop outward velocity before the physics step moves the paddle past effectiveMaxY
        if ((rb.position.y >= effectiveMaxY && rb.linearVelocity.y > 0f) ||
            (rb.position.y <= -effectiveMaxY && rb.linearVelocity.y < 0f))
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = new Vector2(rb.position.x, Mathf.Clamp(rb.position.y, -effectiveMaxY, effectiveMaxY));
        }
    }

    public void ResetPosition()
    {
        rb.linearVelocity = Vector2.zero;
        rb.position = new Vector2(rb.position.x, 0f);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!useDynamicBounce || !collision.gameObject.CompareTag("Ball"))
            return;

        // Prevent double-collisions when the ball grazes the top or bottom front corner
        if (Time.time - lastBounceTime < 0.1f)
            return;

        Rigidbody2D ballRb = collision.rigidbody;
        Collider2D paddleCollider = collision.otherCollider;

        // Right-side paddle (X > 0) always returns left (-1); left-side paddle (X < 0) always returns right (+1)
        float horizontalDirection = rb.position.x > 0f ? -1f : 1f;

        // Ignore hits that occur once the ball has already passed the paddle's center line
        if ((horizontalDirection < 0f && ballRb.position.x > rb.position.x) ||
            (horizontalDirection > 0f && ballRb.position.x < rb.position.x))
        {
            return;
        }

        lastBounceTime = Time.time;

        // Normalize hit offset from -1 (bottom tip) to +1 (top tip)
        float halfHeight = paddleCollider.bounds.extents.y;
        float normalizedOffset = Mathf.Clamp(
            (ballRb.transform.position.y - paddleCollider.bounds.center.y) / halfHeight,
            -1f,
            1f
        );

        // Apply a subtle curve so center hits stay steady while edge-tip hits angle sharply
        float curvedOffset = Mathf.Sign(normalizedOffset) * Mathf.Pow(Mathf.Abs(normalizedOffset), 1.4f);
        float bounceAngle = curvedOffset * maxBounceAngle;
        float radians = bounceAngle * Mathf.Deg2Rad;

        Vector2 newDirection = new Vector2(
            horizontalDirection * Mathf.Cos(radians),
            Mathf.Sin(radians)
        ).normalized;

        // Nudge the ball cleanly outside the front face so it can never clip behind the paddle
        float safeOffsetX = horizontalDirection * (paddleCollider.bounds.extents.x + collision.collider.bounds.extents.x + 0.02f);
        ballRb.position = new Vector2(rb.position.x + safeOffsetX, ballRb.position.y);

        ballRb.linearVelocity = newDirection * ballRb.linearVelocity.magnitude;
    }
}