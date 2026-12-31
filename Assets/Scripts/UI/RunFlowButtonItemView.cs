using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RunFlowButtonItemView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button button;
    [SerializeField] private Image background;
    [SerializeField] private TextMeshProUGUI labelText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image equipIndicatorBackground;
    [SerializeField] private TextMeshProUGUI equipIndicatorText;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color(0.23f, 0.32f, 0.43f, 0.96f);
    [SerializeField] private Color highlightedColor = new Color(0.31f, 0.42f, 0.57f, 1f);
    [SerializeField] private Color pressedColor = new Color(0.17f, 0.25f, 0.36f, 1f);
    [SerializeField] private Color selectedNormalColor = new Color(0.52f, 0.36f, 0.14f, 1f);
    [SerializeField] private Color selectedHighlightedColor = new Color(0.62f, 0.46f, 0.22f, 1f);
    [SerializeField] private Color selectedPressedColor = new Color(0.42f, 0.28f, 0.1f, 1f);

    public RectTransform RectTransform => (RectTransform)transform;
    public Button Button => button;
    public CanvasGroup CanvasGroup => canvasGroup;

    public void SetText(string value)
    {
        if (labelText != null)
            labelText.text = value;
    }

    public void SetSelected(bool isSelected)
    {
        if (button == null || background == null)
            return;

        var colors = button.colors;
        colors.normalColor = isSelected ? selectedNormalColor : normalColor;
        colors.highlightedColor = isSelected ? selectedHighlightedColor : highlightedColor;
        colors.pressedColor = isSelected ? selectedPressedColor : pressedColor;
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        background.color = colors.normalColor;
    }

    public void SetEquipIndicator(bool visible)
    {
        EnsureEquipIndicator();
        if (equipIndicatorBackground != null)
            equipIndicatorBackground.gameObject.SetActive(visible);
    }

    private void EnsureEquipIndicator()
    {
        if (equipIndicatorBackground != null)
            return;

        var badge = new GameObject("EquipIndicator", typeof(RectTransform), typeof(Image));
        badge.transform.SetParent(transform, false);

        var badgeRect = badge.GetComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.sizeDelta = new Vector2(36f, 36f);
        badgeRect.anchoredPosition = new Vector2(-12f, -12f);

        equipIndicatorBackground = badge.GetComponent<Image>();
        equipIndicatorBackground.color = new Color(0.15f, 0.72f, 0.28f, 0.95f);

        var label = new GameObject("Checkmark", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(badge.transform, false);

        var labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        equipIndicatorText = label.GetComponent<TextMeshProUGUI>();
        equipIndicatorText.text = "✓";
        equipIndicatorText.alignment = TextAlignmentOptions.Center;
        equipIndicatorText.fontSize = 24f;
        equipIndicatorText.color = Color.white;

        badge.SetActive(false);
    }

    private void Reset()
    {
        button ??= GetComponent<Button>();
        background ??= GetComponent<Image>();
        canvasGroup ??= GetComponent<CanvasGroup>();
    }

    private void OnValidate()
    {
        button ??= GetComponent<Button>();
        background ??= GetComponent<Image>();
        canvasGroup ??= GetComponent<CanvasGroup>();
    }
}
