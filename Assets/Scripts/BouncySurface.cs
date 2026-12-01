using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class BouncySurface : MonoBehaviour
{
    public enum ForceType
    {
        Additive,
        Multiplicative
    }

    [SerializeField] private ForceType forceType = ForceType.Additive;
    [SerializeField] private float bounceStrength = 0f;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.TryGetComponent(out Ball ball))
            return;

        // Modify ball speed depending on the selected bounce mode
        switch (forceType)
        {
            case ForceType.Additive:
                ball.CurrentSpeed += bounceStrength;
                break;

            case ForceType.Multiplicative:
                ball.CurrentSpeed *= bounceStrength;
                break;
        }
    }
}