using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ScoringZone : MonoBehaviour
{
    public enum GoalOwner
    {
        PlayerScores,
        ComputerScores
    }

    [SerializeField] private GoalOwner goalOwner = GoalOwner.PlayerScores;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.TryGetComponent(out Ball ball))
            return;

        if (GameManager.Instance == null)
            return;

        if (goalOwner == GoalOwner.PlayerScores)
            GameManager.Instance.OnPlayerScored(ball);
        else
            GameManager.Instance.OnComputerScored(ball);
    }
}