using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class ButtonTextHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private TextMeshProUGUI label;   // the button's text child

    [Header("Highlighted look")]
    [SerializeField] private Color highlightColor = Color.red;
    [SerializeField] private FontStyles highlightStyle = FontStyles.Bold;
    [SerializeField] private float sizeMultiplier = 1.1f;
    [SerializeField] private TMP_FontAsset highlightFont;   // optional: swap to a different font

    private Color _normalColor;
    private FontStyles _normalStyle;
    private float _normalSize;
    private TMP_FontAsset _normalFont;

    private void Awake()
    {
        if (label == null) label = GetComponentInChildren<TextMeshProUGUI>();

        _normalColor = label.color;
        _normalStyle = label.fontStyle;
        _normalSize = label.fontSize;
        _normalFont = label.font;
    }

    private void OnDisable() { SetHighlighted(false); }   // avoids a stuck highlight when a panel closes

    public void OnPointerEnter(PointerEventData e) { SetHighlighted(true); }
    public void OnPointerExit(PointerEventData e) { SetHighlighted(false); }
    public void OnSelect(BaseEventData e) { SetHighlighted(true); }
    public void OnDeselect(BaseEventData e) { SetHighlighted(false); }

    private void SetHighlighted(bool on)
    {
        if (label == null) return;

        label.color = on ? highlightColor : _normalColor;
        label.fontStyle = on ? highlightStyle : _normalStyle;
        label.fontSize = on ? _normalSize * sizeMultiplier : _normalSize;
        label.font = (on && highlightFont != null) ? highlightFont : _normalFont;
    }
}