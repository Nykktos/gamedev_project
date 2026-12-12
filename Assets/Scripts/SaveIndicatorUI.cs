using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class SaveIndicatorUI : MonoBehaviour
{
    public static SaveIndicatorUI Instance { get; private set; }

    [SerializeField] private float holdTime = 2f;
    [SerializeField] private float fadeSpeed = 3f;

    private CanvasGroup _group;
    private float _hideAt;

    private void Awake()
    {
        Instance = this;
        _group = GetComponent<CanvasGroup>();
        _group.alpha = 0f;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void Show()
    {
        _hideAt = Time.unscaledTime + holdTime;
    }

    private void Update()
    {
        // Unscaled time so it still fades correctly while the game is paused
        float target = Time.unscaledTime < _hideAt ? 1f : 0f;
        _group.alpha = Mathf.MoveTowards(_group.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
    }
}