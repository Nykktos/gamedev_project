using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button lastCheckpointButton;   // optional: auto-disables if no save exists

    [Header("Settings")]
    [SerializeField] private MonoBehaviour[] disableOnGameOver; // drag PlayerController, Interact, PauseMenu here
    [SerializeField] private string menuSceneName = "MainMenu";

    public bool IsGameOver { get; private set; }

    private void Awake()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    public void ShowGameOver()
    {
        IsGameOver = true;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // Disable checkpoint button if there is no save file yet
        if (lastCheckpointButton != null)
            lastCheckpointButton.interactable = SaveSystem.HasSave();

        Time.timeScale = 0f;
        AudioListener.pause = true;

        foreach (var s in disableOnGameOver)
            if (s != null) s.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnLoadLastCheckpoint()
    {
        if (!SaveSystem.HasSave()) return;

        ResetTimeAndAudio();
        SaveSystem.PendingLoad = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnRestart()
    {
        ResetTimeAndAudio();
        IntroSequence.ResetIntro();
        SaveSystem.StartNewRun();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnMainMenu()
    {
        ResetTimeAndAudio();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(menuSceneName);
    }

    private void ResetTimeAndAudio()
    {
        IsGameOver = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}