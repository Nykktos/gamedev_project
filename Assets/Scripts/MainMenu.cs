using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Show";   // exact name of your game scene
    [SerializeField] private GameObject continueButton;
    [SerializeField] private GameObject confirmNewGamePanel;       // optional "overwrite save?" popup

    private void Start()
    {
        // The game scene locks the cursor, so make sure it's free in the menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        continueButton.SetActive(SaveSystem.HasSave());
        if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
    }

    public void OnContinue()
    {
        SaveSystem.PendingLoad = true;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnNewGame()
    {
        // Ask first if this would overwrite progress
        if (SaveSystem.HasSave() && confirmNewGamePanel != null)
        {
            confirmNewGamePanel.SetActive(true);
            return;
        }
        StartNewGame();
    }

    public void OnConfirmNewGame() { StartNewGame(); }
    public void OnCancelNewGame() { confirmNewGamePanel.SetActive(false); }

    private void StartNewGame()
    {
        IntroSequence.ResetIntro();
        SaveSystem.StartNewRun();   // deletes the old save, and the new scene writes a clean one
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}