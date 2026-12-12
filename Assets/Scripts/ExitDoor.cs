using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

public class ExitDoor : MonoBehaviour, IInteractable
{
    [Header("Events")]
    public UnityEvent onPlayerOpened;

    public bool isLocked = true;

    [Tooltip("Scene to load when the player leaves. Leave empty to quit the game instead.")]
    [SerializeField] private string endSceneName = "";

    // Called by the gatehouse computer
    public void Unlock()
    {
        isLocked = false;
        if (AlarmSystem.Instance != null) AlarmSystem.Instance.Activate();
    }

    public string GetInteractionText()
    {
        return isLocked ? "Locked" : "[E] Leave";
    }

    public void Interact()
    {
        if (isLocked)
        {
            MessageUI.Instance.Show("It's locked. Maybe the gatehouse computer can unlock it.");
            return;
        }

        EndGame();
    }

    private bool _used;

    private void EndGame()
    {
        if (_used) return;
        _used = true;

        // Free the cursor so the newspaper and menu can be used later
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        onPlayerOpened?.Invoke();

        // Fallback if no ending is wired up
        if (onPlayerOpened.GetPersistentEventCount() == 0)
            LoadOrQuit();
    }

    private void LoadOrQuit()
    {
        if (!string.IsNullOrEmpty(endSceneName))
            SceneManager.LoadScene(endSceneName);
        else
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
        }
    }
}