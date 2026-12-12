using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameOverMenu gameOverMenu; 
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private PlayerController player;
    [SerializeField] private MonoBehaviour[] disableWhilePaused;   // PlayerController, your interact script
    [SerializeField] private GameObject[] blockingPanels;          // note, combination, keypad panels
    [SerializeField] private string menuSceneName = "MainMenu";
    [SerializeField] private GameObject confirmQuitPanel;   // child of the pause canvas, disabled by default

    public bool IsPaused { get; private set; }
    private bool _wasBlockedLastFrame;

    private void Awake()
    {
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        pausePanel.SetActive(false);
        if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
    }

    private void Update()
    {
        // Esc closes notes and locks, so don't let the same press also open the pause menu
        bool blocked = AnyPanelOpen();
        bool skip = blocked || _wasBlockedLastFrame;
        _wasBlockedLastFrame = blocked;

        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (IsPaused)
        {
            // Esc backs out of the confirmation first, then unpauses
            if (confirmQuitPanel != null && confirmQuitPanel.activeSelf) CancelQuit();
            else Resume();
            return;
        }

        if (skip || (player != null && player.IsLocked) || (gameOverMenu != null && gameOverMenu.IsGameOver)) return;

        Pause();
    }

    private bool AnyPanelOpen()
    {
        foreach (var p in blockingPanels)
        {
            if (p != null && p.activeInHierarchy)
            {
                Debug.Log("Blocked by: " + p.name);
                return true;
            }
        }
        return false;
    }

    public void Pause()
    {
        IsPaused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true;

        foreach (var s in disableWhilePaused) if (s != null) s.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        IsPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;

        foreach (var s in disableWhilePaused) if (s != null) s.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(menuSceneName);
    }

    private void OnDisable()
    {
        // Safety net so a pause can never leak into another scene
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // Hook the pause menu's "Quit to Menu" button to this instead of QuitToMenu
    public void RequestQuit()
    {
        if (confirmQuitPanel != null) confirmQuitPanel.SetActive(true);
        else QuitToMenu();   // no popup assigned, quit straight away
    }

    public void CancelQuit()
    {
        if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
    }
}