using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

[DefaultExecutionOrder(-1)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Entities")]
    [SerializeField] private Ball ballPrefab;
    [SerializeField] private PlayerPaddle playerPaddle;
    [SerializeField] private ComputerPaddle computerPaddle;

    [Header("Multiball Settings")]
    [Tooltip("Seconds between extra ball spawns when Multiball is ON.")]
    [SerializeField] private float multiballSpawnInterval = 5f;
    [Tooltip("Seconds an extra ball sits visible at center before launching.")]
    [SerializeField] private float multiballLaunchDelay = 1f;
    [Tooltip("Maximum balls allowed on screen at once.")]
    [SerializeField] private int maxActiveBalls = 3;

    [Header("AI Difficulty Multipliers")]
    [SerializeField] private float easyAiSpeedMultiplier = 0.82f;
    [SerializeField] private float normalAiSpeedMultiplier = 0.93f;
    [SerializeField] private float hardAiSpeedMultiplier = 1.04f;

    [Header("Score UI")]
    [SerializeField] private TMP_Text playerScoreText;
    [SerializeField] private TMP_Text computerScoreText;

    [Header("Menu Overlays")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text winnerText;

    [Header("Sound Effects")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip scoreClip;
    [SerializeField] private AudioClip gameOverClip;

    private const int ScoreLimit = 11;

    private readonly List<Ball> activeBalls = new List<Ball>();
    private int playerScore;
    private int computerScore;
    private bool isGameActive = false;
    private bool isPaused = false;

    private bool multiballEnabled;
    private bool twoPlayerEnabled;
    private int aiDifficulty = 1; // 0 = Easy, 1 = Normal, 2 = Hard

    private float multiballTimer;
    private float lastServeDirection = 0f;
    private int sameSideStreak = 0;

    public IReadOnlyList<Ball> ActiveBalls => activeBalls;
    public bool IsTwoPlayerMode => twoPlayerEnabled;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        Time.timeScale = 1f;

        multiballEnabled = PlayerPrefs.GetInt("Multiball", 0) == 1;
        twoPlayerEnabled = PlayerPrefs.GetInt("TwoPlayer", 0) == 1;
        aiDifficulty = Mathf.Clamp(PlayerPrefs.GetInt("AIDifficulty", 1), 0, 2);

        ApplyMatchModifiers();
        NewGame();
    }

    private void ApplyMatchModifiers()
    {
        playerPaddle.SetTwoPlayerMode(twoPlayerEnabled);
        computerPaddle.SetTwoPlayerMode(twoPlayerEnabled);

        if (!twoPlayerEnabled)
        {
            float aiSpeedMult = aiDifficulty == 0
                ? easyAiSpeedMultiplier
                : (aiDifficulty == 2 ? hardAiSpeedMultiplier : normalAiSpeedMultiplier);

            computerPaddle.SetDifficulty(aiSpeedMult, aiDifficulty);
        }
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        // Toggle pause with Escape or P (only while a match is actively in progress)
        if ((Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame) && isGameActive)
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }

        // Quick restart with R (only when not paused)
        if (Keyboard.current.rKey.wasPressedThisFrame && !isPaused)
        {
            NewGame();
        }

        // Spawn extra balls continuously in Multiball mode
        if (isGameActive && !isPaused && multiballEnabled && activeBalls.Count < maxActiveBalls)
        {
            multiballTimer += Time.deltaTime;
            if (multiballTimer >= multiballSpawnInterval)
            {
                multiballTimer = 0f;
                StartCoroutine(SpawnAndLaunchBallDelayed(isFirstServeOfMatch: false, delay: multiballLaunchDelay));
            }
        }
    }

    // --- PAUSE CONTROLS ---

    public void PauseGame()
    {
        if (!isGameActive || isPaused)
            return;

        isPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    // --- MATCH FLOW ---

    public void NewGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        if (sfxSource != null)
            sfxSource.Stop();

        StopAllCoroutines();
        CancelInvoke(nameof(ServeInitialBall));
        CancelInvoke(nameof(ServeReplacementBall));

        SetPlayerScore(0);
        SetComputerScore(0);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        playerPaddle.ResetPosition();
        computerPaddle.ResetPosition();

        ClearAllBalls();
        lastServeDirection = 0f;
        sameSideStreak = 0;
        multiballTimer = 0f;

        isGameActive = true;

        Invoke(nameof(ServeInitialBall), 1f);
    }

    private void ServeInitialBall()
    {
        if (!isGameActive)
            return;

        SpawnAndLaunchBallImmediate(isFirstServeOfMatch: true);
    }

    private void ServeReplacementBall()
    {
        if (!isGameActive || activeBalls.Count > 0)
            return;

        if (multiballEnabled)
            StartCoroutine(SpawnAndLaunchBallDelayed(isFirstServeOfMatch: false, delay: multiballLaunchDelay));
        else
            SpawnAndLaunchBallImmediate(isFirstServeOfMatch: false);
    }

    private void SpawnAndLaunchBallImmediate(bool isFirstServeOfMatch)
    {
        if (ballPrefab == null)
            return;

        Ball newBall = Instantiate(ballPrefab, Vector3.zero, Quaternion.identity);
        activeBalls.Add(newBall);

        newBall.ResetPosition(isFirstServeOfMatch);

        float horizontal = GetNextServeDirection();
        newBall.AddStartingForce(horizontal);
    }

    private IEnumerator SpawnAndLaunchBallDelayed(bool isFirstServeOfMatch, float delay)
    {
        if (ballPrefab == null)
            yield break;

        Ball newBall = Instantiate(ballPrefab, Vector3.zero, Quaternion.identity);
        activeBalls.Add(newBall);

        // Place the ball visibly on the center line before launching it
        newBall.ResetPosition(isFirstServeOfMatch);

        yield return new WaitForSeconds(delay);

        // Make sure the ball wasn't cleared (e.g. by restarting or ending the match) during the delay
        if (!isGameActive || newBall == null)
            yield break;

        float horizontal = GetNextServeDirection();
        newBall.AddStartingForce(horizontal);
    }

    private float GetNextServeDirection()
    {
        float horizontal;

        if (lastServeDirection == 0f)
        {
            horizontal = Random.value < 0.5f ? -1f : 1f;
        }
        else
        {
            float repeatChance = sameSideStreak == 1 ? 0.40f : (sameSideStreak == 2 ? 0.25f : 0.10f);
            horizontal = Random.value < repeatChance ? lastServeDirection : -lastServeDirection;
        }

        if (horizontal == lastServeDirection)
            sameSideStreak++;
        else
            sameSideStreak = 1;

        lastServeDirection = horizontal;
        return horizontal;
    }

    private void RemoveBall(Ball scoredBall)
    {
        if (scoredBall == null)
            return;

        activeBalls.Remove(scoredBall);
        Destroy(scoredBall.gameObject);
    }

    private void ClearAllBalls()
    {
        for (int i = activeBalls.Count - 1; i >= 0; i--)
        {
            if (activeBalls[i] != null)
                Destroy(activeBalls[i].gameObject);
        }
        activeBalls.Clear();
    }

    // --- SCORING ---

    public void OnPlayerScored(Ball scoredBall)
    {
        if (!isGameActive)
            return;

        RemoveBall(scoredBall);
        SetPlayerScore(playerScore + 1);

        if (playerScore >= ScoreLimit)
        {
            bool playerPaddleIsLeft = playerPaddle.transform.position.x < 0f;
            string twoPlayerMsg = playerPaddleIsLeft ? "PLAYER 1 WINS!" : "PLAYER 2 WINS!";
            EndGame(twoPlayerEnabled ? twoPlayerMsg : "PLAYER WINS!");
        }
        else
        {
            PlaySfx(scoreClip);
            HandleAfterPointScored();
        }
    }

    public void OnComputerScored(Ball scoredBall)
    {
        if (!isGameActive)
            return;

        RemoveBall(scoredBall);
        SetComputerScore(computerScore + 1);

        if (computerScore >= ScoreLimit)
        {
            bool computerPaddleIsLeft = computerPaddle.transform.position.x < 0f;
            string twoPlayerMsg = computerPaddleIsLeft ? "PLAYER 1 WINS!" : "PLAYER 2 WINS!";
            EndGame(twoPlayerEnabled ? twoPlayerMsg : "COMPUTER WINS!");
        }
        else
        {
            PlaySfx(scoreClip);
            HandleAfterPointScored();
        }
    }

    private void HandleAfterPointScored()
    {
        // Only pause for a serve if zero balls remain in play; otherwise remaining balls keep going!
        if (activeBalls.Count == 0)
        {
            multiballTimer = 0f;
            CancelInvoke(nameof(ServeReplacementBall));
            Invoke(nameof(ServeReplacementBall), multiballEnabled ? 0f : 1f);
        }
    }

    private void EndGame(string resultMessage)
    {
        isGameActive = false;
        isPaused = false;
        Time.timeScale = 0f;

        StopAllCoroutines();
        CancelInvoke(nameof(ServeInitialBall));
        CancelInvoke(nameof(ServeReplacementBall));
        ClearAllBalls();
        PlaySfx(gameOverClip);

        if (winnerText != null)
            winnerText.text = resultMessage;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    public void ReturnToMainMenu()
    {
        isPaused = false;
        Time.timeScale = 1f;

        if (sfxSource != null)
            sfxSource.Stop();

        StopAllCoroutines();
        CancelInvoke(nameof(ServeInitialBall));
        CancelInvoke(nameof(ServeReplacementBall));
        SceneManager.LoadScene("MainMenu");
    }

    private void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }

    private void SetPlayerScore(int score)
    {
        playerScore = score;
        if (playerScoreText != null)
            playerScoreText.text = score.ToString();
    }

    private void SetComputerScore(int score)
    {
        computerScore = score;
        if (computerScoreText != null)
            computerScoreText.text = score.ToString();
    }
}