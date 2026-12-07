using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Jumpscare : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField] private AudioSource audioSource;   // 2D, Play On Awake off
    [SerializeField] private AudioClip scareClip;

    [Header("Visuals (use either or both)")]
    [SerializeField] private GameObject scareObject;    // e.g. a monster behind the door, disabled by default
    [SerializeField] private GameObject scareImage;     // full-screen UI image, disabled by default

    [Header("Player Control")]
    [SerializeField] private MonoBehaviour[] scriptsToDisable; // Drag player movement (and look) script(s) here
    [SerializeField] private bool restoreControlBeforeFade = false;

    [Header("Timing")]
    [SerializeField] private float delay = 0f;          // wait before starting the scare
    [SerializeField] private float duration = 1.5f;     // how long visuals/audio stay at full intensity
    [SerializeField] private float fadeDuration = 1.5f; // how long the fade-out takes
    [SerializeField] private bool hideObjectAfter = true;

    private Image _uiImage;
    private float _initialVolume = 1f;

    private void Awake()
    {
        if (scareImage != null)
            _uiImage = scareImage.GetComponent<Image>();

        if (audioSource != null)
            _initialVolume = audioSource.volume;
    }

    public void Trigger()
    {
        StopAllCoroutines();
        StartCoroutine(ScareRoutine());
    }

    private IEnumerator ScareRoutine()
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        // Freeze player movement
        SetScriptsEnabled(false);

        // Reset alpha and volume to full before showing
        SetImageAlpha(1f);
        if (audioSource != null && scareClip != null)
        {
            audioSource.volume = _initialVolume;
            audioSource.clip = scareClip;
            audioSource.Play();
        }

        if (scareObject != null) scareObject.SetActive(true);
        if (scareImage != null) scareImage.SetActive(true);

        // Hold at full intensity
        yield return new WaitForSeconds(duration);

        if (restoreControlBeforeFade)
            SetScriptsEnabled(true);

        // Smooth fade-out for both image and audio
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            SetImageAlpha(1f - t);

            if (audioSource != null)
                audioSource.volume = Mathf.Lerp(_initialVolume, 0f, t);

            yield return null;
        }

        // Cleanup and reset for potential future triggers
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = _initialVolume;
        }

        if (scareImage != null)
        {
            scareImage.SetActive(false);
            SetImageAlpha(1f);
        }

        if (scareObject != null && hideObjectAfter)
            scareObject.SetActive(false);

        // Restore player movement
        SetScriptsEnabled(true);
    }

    private void SetScriptsEnabled(bool state)
    {
        if (scriptsToDisable == null) return;

        foreach (MonoBehaviour script in scriptsToDisable)
        {
            if (script != null)
                script.enabled = state;
        }
    }

    private void SetImageAlpha(float alpha)
    {
        if (_uiImage == null) return;
        Color c = _uiImage.color;
        c.a = alpha;
        _uiImage.color = c;
    }
}