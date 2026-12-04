using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitDoor : MonoBehaviour, IInteractable
{
    public bool isLocked = true;

    [Tooltip("Scene to load when the player leaves. Leave empty to quit the game instead.")]
    [SerializeField] private string endSceneName = "";

    // Called by the gatehouse computer
    public void Unlock()
    {
        isLocked = false;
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

    private void EndGame()
    {
        if (!string.IsNullOrEmpty(endSceneName))
        {
            // Free the cursor so the ending/menu scene can be clicked
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(endSceneName);
        }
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