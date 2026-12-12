using UnityEngine;
using TMPro;

[RequireComponent(typeof(CanvasGroup))]
public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private float fadeSpeed = 3f;

    private CanvasGroup _group;
    private float _target;
    private float _hideAt = -1f;

    private void Awake()
    {
        Instance = this;
        _group = GetComponent<CanvasGroup>();
        _group.alpha = 0f;
    }

    // duration <= 0 keeps the line up until Hide() is called
    public void Show(string text, float duration = 0f)
    {
        label.text = text;
        _target = 1f;
        _hideAt = duration > 0f ? Time.time + duration : -1f;
    }

    public void Hide() { _target = 0f; _hideAt = -1f; }

    private void Update()
    {
        if (_hideAt > 0f && Time.time >= _hideAt) Hide();
        _group.alpha = Mathf.MoveTowards(_group.alpha, _target, fadeSpeed * Time.deltaTime);
    }
}