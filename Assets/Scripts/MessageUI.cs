using System.Collections;
using TMPro;
using UnityEngine;

public class MessageUI : MonoBehaviour
{
    public static MessageUI Instance { get; private set; }

    [SerializeField] private TMP_Text messageText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float displayTime = 2f;
    [SerializeField] private float fadeTime = 0.5f;

    private Coroutine routine;

    void Awake()
    {
        Instance = this;
        canvasGroup.alpha = 0f;
    }

    public void Show(string message)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowRoutine(message));
    }

    IEnumerator ShowRoutine(string message)
    {
        messageText.text = message;
        canvasGroup.alpha = 1f;

        yield return new WaitForSeconds(displayTime);

        for (float t = 0; t < fadeTime; t += Time.deltaTime)
        {
            canvasGroup.alpha = 1f - t / fadeTime;
            yield return null;
        }
        canvasGroup.alpha = 0f;
    }
}