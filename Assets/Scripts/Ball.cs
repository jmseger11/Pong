using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Ball : MonoBehaviour
{
    [Header("Speed Settings")]
    [SerializeField] private float baseSpeed = 7.5f;
    [SerializeField] private float maxSpeed = 18f;

    [Tooltip("Minimum portion of speed moving horizontally (0.65 prevents steep vertical loops).")]
    [Range(0.4f, 0.9f)]
    [SerializeField] private float minHorizontalRatio = 0.65f;

    [Header("Spawn Settings")]
    [Tooltip("Vertical offset from center (0) for High (+spawnHeight) and Low (-spawnHeight) spawns.")]
    [SerializeField] private float spawnHeight = 3.0f;

    [Header("Sound Effects")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip paddleHitClip;
    [SerializeField] private AudioClip wallHitClip;

    private Rigidbody2D rb;
    private Collider2D ballCollider;

    public float CurrentSpeed { get; set; }
    public Rigidbody2D Rb => rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ballCollider = GetComponent<Collider2D>();
    }

    private void Start()
    {
        // Let multiple balls pass through each other cleanly during Multiball
        if (ballCollider != null && GameManager.Instance != null)
        {
            foreach (Ball other in GameManager.Instance.ActiveBalls)
            {
                if (other != null && other != this && other.ballCollider != null)
                {
                    Physics2D.IgnoreCollision(ballCollider, other.ballCollider, true);
                }
            }
        }
    }

    private void FixedUpdate()
    {
        Vector2 velocity = rb.linearVelocity;
        if (velocity.sqrMagnitude <= 0.0001f)
            return;

        Vector2 direction = velocity.normalized;

        // Prevent the ball from ever getting stuck in a steep vertical bounce loop
        if (Mathf.Abs(direction.x) < minHorizontalRatio)
        {
            float signX = direction.x >= 0f ? 1f : -1f;
            float signY = direction.y >= 0f ? 1f : -1f;
            float clampedX = signX * minHorizontalRatio;
            float clampedY = signY * Mathf.Sqrt(1f - minHorizontalRatio * minHorizontalRatio);
            direction = new Vector2(clampedX, clampedY);
        }

        CurrentSpeed = Mathf.Min(CurrentSpeed, maxSpeed);
        rb.linearVelocity = direction * CurrentSpeed;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (audioSource == null)
            return;

        if (collision.gameObject.TryGetComponent(out Paddle _))
        {
            if (paddleHitClip != null)
                audioSource.PlayOneShot(paddleHitClip);
        }
        else if (!collision.gameObject.TryGetComponent(out ScoringZone _))
        {
            if (wallHitClip != null)
                audioSource.PlayOneShot(wallHitClip);
        }
    }

    public void ResetPosition(bool centerSpawn = false)
    {
        rb.linearVelocity = Vector2.zero;

        float spawnY = 0f;

        if (!centerSpawn)
        {
            // Pick High (+spawnHeight), Middle (0), or Low (-spawnHeight) at random
            int spawnSlot = Random.Range(0, 3);
            spawnY = spawnSlot == 0 ? spawnHeight : (spawnSlot == 1 ? 0f : -spawnHeight);
        }

        rb.position = new Vector2(0f, spawnY);
        transform.position = new Vector3(0f, spawnY, transform.position.z);
    }

    public void AddStartingForce(float horizontalDirection)
    {
        // Keep initial serve angles brisk so rallies start immediately
        float vertical = Random.value < 0.5f
            ? Random.Range(-0.65f, -0.25f)
            : Random.Range(0.25f, 0.65f);

        Vector2 launchDirection = new Vector2(horizontalDirection, vertical).normalized;

        rb.AddForce(launchDirection * baseSpeed, ForceMode2D.Impulse);
        CurrentSpeed = baseSpeed;
    }
}