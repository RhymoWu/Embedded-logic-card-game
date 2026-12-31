using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using CardGame.Data;

public class PileViewerUI : MonoBehaviour
{
    [Header("对象引用")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button overlayButton;
    [SerializeField] private Transform contentRoot;

    [Header("预览卡片Prefab")]
    [SerializeField] private CardPreviewItem previewItemPrefab;

    [Header("动效")]
    [SerializeField] private float showDuration = 0.25f;
    [SerializeField] private float hideDuration = 0.18f;

    [Header("网格布局参数")]
    [SerializeField] private Vector2 cellSize = new Vector2(240f, 320f);   // 每张卡片的大小
    [SerializeField] private Vector2 spacing = new Vector2(20f, 20f);     // 卡片间距
    [SerializeField] private int maxColumns = 4;                          // 最大列数（0 为不限）

    private List<CardPreviewItem> _items = new List<CardPreviewItem>();
    private bool _isVisible = false;

    private void Awake()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        panel.localScale = Vector3.one * 0.85f;

        closeButton?.onClick.AddListener(Hide);
        overlayButton?.onClick.AddListener(Hide);

        EnsureGridLayout();
    }

    private void EnsureGridLayout()
    {
        if (contentRoot == null)
            return;

        // 移除旧的布局组件
        var oldLayout = contentRoot.GetComponent<LayoutGroup>();
        if (oldLayout != null && !(oldLayout is GridLayoutGroup))
            DestroyImmediate(oldLayout);

        var grid = contentRoot.GetComponent<GridLayoutGroup>();
        if (grid == null)
            grid = contentRoot.gameObject.AddComponent<GridLayoutGroup>();

        grid.cellSize = cellSize;
        grid.spacing = spacing;
        grid.constraint = GridLayoutGroup.Constraint.Flexible;
        grid.constraintCount = maxColumns > 0 ? maxColumns : 4;
        grid.childAlignment = TextAnchor.UpperCenter;
    }

    public void ShowDrawPile(List<CardInstance> cards) => Show("抽牌堆", cards);
    public void ShowDiscardPile(List<CardInstance> cards) => Show("弃牌堆", cards);
    public void ShowExhaustPile(List<CardInstance> cards) => Show("消耗堆", cards);

    public void Hide()
    {
        if (!_isVisible) return;
        _isVisible = false;

        DOTween.Kill(canvasGroup);
        DOTween.Kill(panel);

        canvasGroup.DOFade(0f, hideDuration).SetEase(Ease.InQuad);
        panel.DOScale(0.85f, hideDuration)
            .SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                ClearItems();
            });
    }

    private void Show(string title, List<CardInstance> cards)
    {
        _isVisible = true;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        titleText.text = $"{title} ({cards.Count} 张)";

        ClearItems();
        PopulateItems(cards);

        DOTween.Kill(canvasGroup);
        DOTween.Kill(panel);

        panel.localScale = Vector3.one * 0.85f;
        canvasGroup.DOFade(1f, showDuration).SetEase(Ease.OutQuad);
        panel.DOScale(1f, showDuration).SetEase(Ease.OutBack);
    }

    private void PopulateItems(List<CardInstance> cards)
    {
        foreach (var card in cards)
        {
            var item = Instantiate(previewItemPrefab, contentRoot);
            item.Init(card);
            _items.Add(item);
        }
    }

    private void ClearItems()
    {
        foreach (var item in _items)
            if (item != null) Destroy(item.gameObject);
        _items.Clear();
    }
}