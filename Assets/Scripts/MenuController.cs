using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuController : MonoBehaviour
{
    [Header("Options UI (Only needed in Options Scene)")]
    [SerializeField] private TMP_Text multiballText;
    [SerializeField] private TMP_Text gameModeText;
    [SerializeField] private TMP_Text aiDifficultyText;
    [SerializeField] private Button aiDifficultyButton;

    [Header("Disabled Text Appearance")]
    [SerializeField] private Color enabledTextColor = Color.white;
    [SerializeField] private Color disabledTextColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    private bool multiballEnabled;
    private bool twoPlayerEnabled;
    // 0 = Easy, 1 = Normal, 2 = Hard
    private int aiDifficulty = 1;

    private void Start()
    {
        multiballEnabled = PlayerPrefs.GetInt("Multiball", 0) == 1;
        twoPlayerEnabled = PlayerPrefs.GetInt("TwoPlayer", 0) == 1;
        aiDifficulty = Mathf.Clamp(PlayerPrefs.GetInt("AIDifficulty", 1), 0, 2);

        UpdateAllOptionsUI();
    }

    // --- SCENE NAVIGATION ---

    public void PlayGame()
    {
        SceneManager.LoadScene("Game");
    }

    public void OpenOptions()
    {
        SceneManager.LoadScene("Options");
    }

    public void ReturnToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // --- OPTIONS TOGGLES ---

    public void ToggleMultiball()
    {
        multiballEnabled = !multiballEnabled;
        PlayerPrefs.SetInt("Multiball", multiballEnabled ? 1 : 0);
        PlayerPrefs.Save();

        UpdateAllOptionsUI();
    }

    public void ToggleGameMode()
    {
        twoPlayerEnabled = !twoPlayerEnabled;
        PlayerPrefs.SetInt("TwoPlayer", twoPlayerEnabled ? 1 : 0);
        PlayerPrefs.Save();

        UpdateAllOptionsUI();
    }

    public void ToggleAiDifficulty()
    {
        // Cycle: Normal (1) -> Hard (2) -> Easy (0) -> Normal (1)
        aiDifficulty = (aiDifficulty + 1) % 3;
        PlayerPrefs.SetInt("AIDifficulty", aiDifficulty);
        PlayerPrefs.Save();

        UpdateAllOptionsUI();
    }

    private void UpdateAllOptionsUI()
    {
        if (multiballText != null)
            multiballText.text = "MULTI: " + (multiballEnabled ? "ON" : "OFF");

        if (gameModeText != null)
            gameModeText.text = "MODE: " + (twoPlayerEnabled ? "2P" : "1P");

        if (aiDifficultyText != null)
        {
            string label = aiDifficulty == 0 ? "EASY" : (aiDifficulty == 2 ? "HARD" : "NORMAL");
            aiDifficultyText.text = "AI: " + label;
            aiDifficultyText.color = twoPlayerEnabled ? disabledTextColor : enabledTextColor;
        }

        if (aiDifficultyButton != null)
            aiDifficultyButton.interactable = !twoPlayerEnabled;
    }
}