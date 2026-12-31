using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RunFlowView : MonoBehaviour
{
    [SerializeField] private Canvas rootCanvas;
    [SerializeField] private CanvasGroup overlayGroup;
    [SerializeField] private RectTransform panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private ScrollRect contentScroll;
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private RectTransform footerRoot;
    [SerializeField] private RunFlowButtonItemView actionButtonPrefab;
    [SerializeField] private RunFlowTextItemView sectionLabelPrefab;
    [SerializeField] private RunFlowTextItemView footerNotePrefab;

    public Canvas RootCanvas => rootCanvas;
    public CanvasGroup OverlayGroup => overlayGroup;
    public RectTransform Panel => panel;
    public TextMeshProUGUI TitleText => titleText;
    public TextMeshProUGUI SubtitleText => subtitleText;
    public ScrollRect ContentScroll => contentScroll;
    public RectTransform ContentRoot => contentRoot;
    public RectTransform FooterRoot => footerRoot;
    public RunFlowButtonItemView ActionButtonPrefab => actionButtonPrefab;
    public RunFlowTextItemView SectionLabelPrefab => sectionLabelPrefab;
    public RunFlowTextItemView FooterNotePrefab => footerNotePrefab;

    private void Reset()
    {
        rootCanvas ??= GetComponent<Canvas>();
    }

    private void OnValidate()
    {
        rootCanvas ??= GetComponent<Canvas>();
    }
}
