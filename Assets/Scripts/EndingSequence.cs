using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class EndingSequence : MonoBehaviour
{
    [System.Serializable]
    public class EndingLine
    {
        public string speaker;
        [TextArea] public string text;
        public float duration = 0f;   // 0 = calculated from the text length
    }

    public static EndingSequence Instance { get; private set; }

    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private EnemyController enemy;        // switched off during the ending

    [Header("Ending UI (on its own canvas)")]
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private CanvasGroup dialogueGroup;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private CanvasGroup newspaperGroup;   // newspaper image + "[E] Continue" text
    [SerializeField] private GameObject continuePrompt;    // optional, shown after a short delay

    [Header("Timing")]
    [SerializeField] private float fadeToBlackTime = 2f;
    [SerializeField] private float pauseBeforeDialogue = 1.5f;
    [SerializeField] private float lineFadeTime = 0.4f;
    [SerializeField] private float gapBetweenLines = 0.4f;
    [SerializeField] private float newspaperFadeTime = 1.5f;
    [SerializeField] private float promptDelay = 2f;

    [Header("Flow")]
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Dialogue")]
    [SerializeField]
    private EndingLine[] lines =
    {
        new EndingLine { speaker = "Security Guard", text = "Dr. Parina, a patient has escaped!" },
        new EndingLine { speaker = "Dr. Parina",     text = "Which patient?" },
        new EndingLine { speaker = "Security Guard", text = "Patient 404!" },
        new EndingLine { speaker = "Dr. Parina",     text = "Call the police, now! He must be found and brought back to the institution immediately.." },
        new EndingLine { speaker = "Dr. Parina",     text = "...Before he hurts anyone else.." },
    };

    private bool _running;

    private void Awake()
    {
        Instance = this;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (enemy == null) enemy = FindAnyObjectByType<EnemyController>();

        blackScreen.alpha = 0f;
        dialogueGroup.alpha = 0f;
        newspaperGroup.alpha = 0f;
        if (continuePrompt != null) continuePrompt.SetActive(false);
        blackScreen.gameObject.SetActive(true);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    // Called by the exit trigger
    public void Play()
    {
        if (_running) return;
        _running = true;
        StartCoroutine(EndingRoutine());
    }

    private IEnumerator EndingRoutine()
    {
        // Freeze the world: no more catches, no more saves, no more movement
        if (player != null) player.LockPlayer();
        if (enemy != null) enemy.enabled = false;
        SaveSystem.DeleteSave();   // the game is finished, so Continue shouldn't drop the player back in

        yield return Fade(blackScreen, 1f, fadeToBlackTime);
        if (AlarmSystem.Instance != null) AlarmSystem.Instance.SetAlarmVolume(0.25f, 2f);
        yield return new WaitForSeconds(pauseBeforeDialogue);

        // Dialogue
        foreach (var line in lines)
        {
            dialogueText.text = $"<b>{line.speaker}:</b> {line.text}";
            yield return Fade(dialogueGroup, 1f, lineFadeTime);

            float hold = line.duration > 0f ? line.duration : Mathf.Max(2f, 1.2f + line.text.Length * 0.05f);
            yield return new WaitForSeconds(hold);

            yield return Fade(dialogueGroup, 0f, lineFadeTime);
            yield return new WaitForSeconds(gapBetweenLines);
        }

        // Newspaper
        if (AlarmSystem.Instance != null) AlarmSystem.Instance.FadeToPolice(newspaperFadeTime + 2f);
        yield return Fade(newspaperGroup, 1f, newspaperFadeTime);
        yield return new WaitForSeconds(promptDelay);
        if (continuePrompt != null) continuePrompt.SetActive(true);

        yield return new WaitUntil(() =>
            Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);

        // Back to the menu
        yield return Fade(newspaperGroup, 0f, 1f);

        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    private IEnumerator Fade(CanvasGroup group, float target, float time)
    {
        float start = group.alpha;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            group.alpha = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        group.alpha = target;
    }
}