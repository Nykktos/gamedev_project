using UnityEngine;

public class AlarmSystem : MonoBehaviour
{
    public static AlarmSystem Instance { get; private set; }
    public static bool IsActive => Instance != null && Instance._active;

    [SerializeField] private AudioSource alarmSource;     // Loop on, Play On Awake off, 2D
    [SerializeField] private AudioClip alarmClip;
    [SerializeField] private Light[] alarmLights;          // optional flashing lights
    [SerializeField] private Color alarmColor = Color.red;
    [SerializeField] private float flashSpeed = 4f;
    [SerializeField] private string alarmMessage = "The alarm is going off! I have to get out!";

    [Header("Police Sirens")]
    [SerializeField] private AudioSource policeSource;   // Loop on, Play On Awake off, 2D
    [SerializeField] private AudioClip policeClip;
    [SerializeField] private float policeVolume = 0.8f;

    private bool _active;
    private float[] _baseIntensity;
    private Color[] _baseColor;

    private void Awake()
    {
        Instance = this;

        _baseIntensity = new float[alarmLights.Length];
        _baseColor = new Color[alarmLights.Length];
        for (int i = 0; i < alarmLights.Length; i++)
        {
            _baseIntensity[i] = alarmLights[i].intensity;
            _baseColor[i] = alarmLights[i].color;
        }
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void Activate()
    {
        if (_active) return;
        _active = true;

        if (alarmSource != null && alarmClip != null)
        {
            alarmSource.clip = alarmClip;
            alarmSource.loop = true;
            alarmSource.Play();
        }

        if (!string.IsNullOrEmpty(alarmMessage) && MessageUI.Instance != null)
            MessageUI.Instance.Show(alarmMessage);
    }

    public void Stop()
    {
        _active = false;
        if (alarmSource != null) alarmSource.Stop();

        for (int i = 0; i < alarmLights.Length; i++)
        {
            alarmLights[i].intensity = _baseIntensity[i];
            alarmLights[i].color = _baseColor[i];
        }
    }

    private void Update()
    {
        if (!_active) return;

        float pulse = (Mathf.Sin(Time.time * flashSpeed) + 1f) * 0.5f;
        for (int i = 0; i < alarmLights.Length; i++)
        {
            alarmLights[i].color = alarmColor;
            alarmLights[i].intensity = Mathf.Lerp(0f, Mathf.Max(_baseIntensity[i], 2f), pulse);
        }
    }

    // Turns the alarm down (or back up) smoothly, e.g. so dialogue is audible
    public void SetAlarmVolume(float volume, float time)
    {
        if (alarmSource != null) StartCoroutine(FadeVolume(alarmSource, volume, time));
    }

    // Crossfades from the alarm into police sirens
    public void FadeToPolice(float time)
    {
        StartCoroutine(CrossfadeRoutine(time));
    }

    private System.Collections.IEnumerator CrossfadeRoutine(float time)
    {
        // The screen is black or covered by now, so stop the flashing lights
        _active = false;
        for (int i = 0; i < alarmLights.Length; i++)
        {
            alarmLights[i].intensity = _baseIntensity[i];
            alarmLights[i].color = _baseColor[i];
        }

        if (policeSource != null && policeClip != null)
        {
            policeSource.clip = policeClip;
            policeSource.loop = true;
            policeSource.volume = 0f;
            policeSource.Play();
        }

        float alarmStart = alarmSource != null ? alarmSource.volume : 0f;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            if (alarmSource != null) alarmSource.volume = Mathf.Lerp(alarmStart, 0f, k);
            if (policeSource != null) policeSource.volume = Mathf.Lerp(0f, policeVolume, k);
            yield return null;
        }

        if (alarmSource != null) alarmSource.Stop();
    }

    private System.Collections.IEnumerator FadeVolume(AudioSource src, float target, float time)
    {
        float start = src.volume;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            src.volume = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        src.volume = target;
    }
}