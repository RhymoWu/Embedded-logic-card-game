using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CardGame.Data;

public class CardPreviewItem : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Image equipIndicatorBackground;
    [SerializeField] private TextMeshProUGUI equipIndicatorText;

    public void Init(CardInstance card)
    {
        if (card == null || card.BaseData == null)
            return;

        // 费用
        if (costText != null)
            costText.text = card.CurrentCost.ToString();

        // 名称
        if (nameText != null)
            nameText.text = card.BaseData.Name;

        // 描述（关键修改：不再置空）
        if (descriptionText != null)
            descriptionText.text = card.BaseData.Description;

        // 卡图
        if (card.BaseData.Sprite != null)
        {
            background.sprite = card.BaseData.Sprite;
            background.color = Color.white;
        }

        // 装备标记
        UpdateEquipIndicator(card.EquippedCards.Count > 0);
    }

    private void UpdateEquipIndicator(bool visible)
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
        badgeRect.sizeDelta = new Vector2(28f, 28f);
        badgeRect.anchoredPosition = new Vector2(-8f, -8f);

        equipIndicatorBackground = badge.GetComponent<Image>();
        equipIndicatorBackground.color = new Color(0.14f, 0.72f, 0.24f, 0.95f);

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
        equipIndicatorText.fontSize = 22f;
        equipIndicatorText.color = Color.white;

        badge.SetActive(false);
    }
}