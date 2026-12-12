using System.Collections;
using UnityEngine;

public class IntroSequence : MonoBehaviour
{
    // Stays true for the rest of the session, so game-over reloads skip the intro
    private static bool _played;
    public static void ResetIntro() { _played = false; }   // call this for New Game from the menu

    [SerializeField] private PlayerController player;
    [SerializeField] private CanvasGroup fadeCanvas;   // the same black fade image the enemy uses
    [SerializeField] private NoteInteractable note;
    [SerializeField] private float minNoteReadTime = 1f;   // stops the note closing instantly
    [SerializeField] private float blackHold = 1.5f;
    [SerializeField] private float fadeInTime = 3f;
    [SerializeField] private float noteDelay = 1.0f;
    [SerializeField] private float secondLineDuration = 4f;
    [SerializeField] private bool skipInEditorForTesting;

    private void Awake()
    {
        if (player == null) player = FindAnyObjectByType<PlayerController>();

        // Start black right away so there's no flash of the scene
        if (ShouldPlay() && fadeCanvas != null) fadeCanvas.alpha = 1f;
    }

    private bool ShouldPlay()
    {
        return !_played && !SaveSystem.PendingLoad && !skipInEditorForTesting;
    }

    private IEnumerator Start()
    {
        if (!ShouldPlay()) yield break;
        _played = true;

        player.LockPlayer();

        yield return new WaitForSeconds(blackHold);

        // Fade in
        float t = 0f;
        while (t < fadeInTime)
        {
            t += Time.deltaTime;
            if (fadeCanvas != null) fadeCanvas.alpha = Mathf.Lerp(1f, 0f, t / fadeInTime);
            yield return null;
        }
        if (fadeCanvas != null) fadeCanvas.alpha = 0f;

        // First line, then the note opens
        DialogueUI.Instance.Show("Huh... what's this in my hand?");
        yield return new WaitForSeconds(noteDelay);
        note.Open();
        float openedAt = Time.time;

        // Wait for E or Esc (or any other script closing it)
        yield return new WaitUntil(() =>
        {
            if (!note.IsOpen) return true;
            if (Time.time - openedAt < minNoteReadTime) return false;

            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame);
        });

        note.Close();   // does nothing if it's already closed

        // Second line
        DialogueUI.Instance.Show("Who gave me this? I can't remember... And what do those symbols even mean...", secondLineDuration);
        yield return new WaitForSeconds(secondLineDuration);

        player.UnlockPlayer();
    }
}