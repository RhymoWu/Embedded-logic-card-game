using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using CardGame.Data;
using System.Collections.Generic;

public class CardUI : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("References")]
    [SerializeField] private Image background;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private TextMeshProUGUI cardNameText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image equipIndicatorBackground;
    [SerializeField] private TextMeshProUGUI equipIndicatorText;
    [SerializeField] private Transform equipEffectRoot;
    [SerializeField] private TextMeshProUGUI equipEffectTextPrefab;

    [Header("Hover")]
    [SerializeField] private float hoverRiseY = 80f;
    [SerializeField] private float hoverScaleUp = 1.25f;
    [SerializeField] private float hoverDuration = 0.15f;

    [Header("Drag")]
    [SerializeField] private float dragAlpha = 0.85f;
    [SerializeField] private float playZoneY = 200f;     // 本地 Y 阈值

    public CardInstance CardInstance { get; private set; }

    private Vector3 _anchoredHome;
    private Quaternion _rotationHome;
    private int _siblingIndexHome;

    private bool _isHovered;
    private bool _isDragging;
    private bool _canPlay;

    private Canvas _rootCanvas;
    private RectTransform _rect;
    private RectTransform _parentRect;
    private Vector2 _dragOffset;

    public System.Action<CardUI> OnPlayRequested;
    public System.Action<CardUI> OnCardClicked;

    private Tweener _moveTween;
    private Tweener _scaleTween;
    private Tweener _rotateTween;

    private List<TextMeshProUGUI> _equipEffectTexts = new List<TextMeshProUGUI>();
    private static AudioClip cachedSelectSfx;
    private static bool hasLoadedSelectSfx;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        canvasGroup ??= GetComponent<CanvasGroup>();
        _rootCanvas = GetComponentInParent<Canvas>();
        _parentRect = transform.parent?.GetComponent<RectTransform>();
    }

    public void Init(CardInstance cardInstance, bool canPlay)
    {
        CardInstance = cardInstance;
        _canPlay = canPlay;

        costText.text = cardInstance.CurrentCost.ToString();
        cardNameText.text = cardInstance.BaseData.Name;
        descriptionText.text = cardInstance.BaseData.Description;

        if (cardInstance.BaseData.Sprite != null)
        {
            background.sprite = cardInstance.BaseData.Sprite;
            background.color = Color.white;
        }

        UpdateAffordable(canPlay);
        UpdateEquipIndicator(cardInstance.EquippedCards.Count > 0);
        UpdateEquipEffects();
    }

    public void SetCanPlay(bool canPlay)
    {
        _canPlay = canPlay;
        UpdateAffordable(canPlay);
    }

    private void UpdateAffordable(bool canPlay)
    {
        if (canvasGroup != null)
            canvasGroup.alpha = canPlay ? 1f : 0.55f;
    }

    public void SetHomeTransform(Vector2 anchoredPos, Quaternion rotation, int siblingIndex)
    {
        _anchoredHome = anchoredPos;
        _rotationHome = rotation;
        _siblingIndexHome = siblingIndex;
    }

    public void SetPositionImmediate(Vector2 pos, Quaternion rot)
    {
        _rect.anchoredPosition = pos;
        transform.rotation = rot;
        transform.localScale = Vector3.one;
    }

    public void MoveToHome(float delay = 0f)
    {
        KillTweens();
        _moveTween = _rect.DOAnchorPos(_anchoredHome, 0.3f).SetEase(Ease.OutBack).SetDelay(delay);
        _rotateTween = transform.DORotateQuaternion(_rotationHome, 0.3f).SetDelay(delay);
        _scaleTween = transform.DOScale(Vector3.one, 0.25f).SetDelay(delay);
        transform.SetSiblingIndex(_siblingIndexHome);
    }

    public void OnPointerEnter(PointerEventData _)
    {
        if (_isDragging) return;
        _isHovered = true;
        KillTweens();
        _moveTween = _rect.DOAnchorPos(_anchoredHome + Vector3.up * hoverRiseY, hoverDuration).SetEase(Ease.OutQuad);
        _scaleTween = transform.DOScale(hoverScaleUp, hoverDuration).SetEase(Ease.OutQuad);
        _rotateTween = transform.DORotateQuaternion(Quaternion.identity, hoverDuration);
        transform.SetAsLastSibling();
    }

    public void OnPointerExit(PointerEventData _)
    {
        if (_isDragging) return;
        _isHovered = false;
        MoveToHome();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!_canPlay) return;
        _isDragging = true;
        CardAudioPlayer.Play(GetSelectSfx(), 0.7f);

        if (_parentRect != null)
        {
            Vector2 localMousePos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _parentRect,
                eventData.position,
                _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _rootCanvas.worldCamera,
                out localMousePos);
            _dragOffset = _rect.anchoredPosition - localMousePos;
        }
        else
        {
            _dragOffset = Vector2.zero;
        }

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = dragAlpha;
        }
        transform.SetAsLastSibling();
        KillTweens();
        transform.DOScale(1.1f, 0.1f);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging || _parentRect == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _parentRect,
            eventData.position,
            _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _rootCanvas.worldCamera,
            out Vector2 localMousePos);

        _rect.anchoredPosition = localMousePos + _dragOffset;

        bool inPlayZone = _rect.anchoredPosition.y > playZoneY;
        background.color = inPlayZone ? Color.yellow : Color.white;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDragging) return;
        _isDragging = false;

        bool inPlayZone = _rect.anchoredPosition.y > playZoneY;

        // 先停掉所有缓动，并恢复透明/射线
        KillTweens();
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = _canPlay ? 1f : 0.55f;
        }

        if (inPlayZone && _canPlay)
        {
            // 打牌前重置缩放，避免 RemoveCard 动画冲突
            transform.localScale = Vector3.one;
            OnPlayRequested?.Invoke(this);
        }
        else
        {
            MoveToHome();
        }
    }

    private void KillTweens()
    {
        _moveTween?.Kill();
        _scaleTween?.Kill();
        _rotateTween?.Kill();
    }

    // ---------- 装备指示器 ----------
    private void UpdateEquipIndicator(bool visible)
    {
        EnsureEquipIndicator();
        if (equipIndicatorBackground != null)
            equipIndicatorBackground.gameObject.SetActive(visible);
    }

    private void EnsureEquipIndicator()
    {
        if (equipIndicatorBackground != null) return;

        var badge = new GameObject("EquipIndicator", typeof(RectTransform), typeof(Image));
        badge.transform.SetParent(transform, false);
        var badgeRect = badge.GetComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.sizeDelta = new Vector2(32f, 32f);
        badgeRect.anchoredPosition = new Vector2(-10f, -10f);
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
        equipIndicatorText.fontSize = 24f;
        equipIndicatorText.color = Color.white;
        badge.SetActive(false);
    }

    // ---------- 装备效果显示 ----------
    private void UpdateEquipEffects()
    {
        foreach (var txt in _equipEffectTexts)
            if (txt != null) Destroy(txt.gameObject);
        _equipEffectTexts.Clear();

        if (CardInstance == null || equipEffectRoot == null) return;

        foreach (var equip in CardInstance.EquippedCards)
        {
            if (equip == null) continue;
            string effectText = GetEquipEffectText(equip);
            if (string.IsNullOrWhiteSpace(effectText)) continue;

            TextMeshProUGUI textUI;
            if (equipEffectTextPrefab != null)
            {
                textUI = Instantiate(equipEffectTextPrefab, equipEffectRoot);
            }
            else
            {
                var go = new GameObject("EquipEffect", typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(equipEffectRoot, false);
                textUI = go.GetComponent<TextMeshProUGUI>();
                textUI.font = TMP_Settings.defaultFontAsset;
                textUI.fontSize = 14;
                textUI.color = Color.white;
                textUI.alignment = TextAlignmentOptions.Left;
                textUI.enableWordWrapping = false;
            }
            textUI.text = effectText;
            _equipEffectTexts.Add(textUI);
        }
    }

    private string GetEquipEffectText(CardInstance equipCard)
    {
        if (equipCard?.BaseData == null) return null;
        if (!string.IsNullOrWhiteSpace(equipCard.BaseData.EquipDescription))
            return equipCard.BaseData.EquipDescription;

        var steps = equipCard.BaseData.EQBuffChain;
        if (steps == null || steps.Count == 0) return null;

        var parts = new List<string>();
        foreach (var step in steps)
        {
            if (!string.IsNullOrWhiteSpace(step.Description))
            {
                parts.Add(step.Description);
                continue;
            }
            string desc = GetBuffIdDisplay(step.BuffId, step.PrimaryValue, step.SecondaryValue, step.Stacks);
            if (!string.IsNullOrEmpty(desc))
                parts.Add(desc);
        }
        return parts.Count > 0 ? string.Join(", ", parts) : null;
    }

    private string GetBuffIdDisplay(string buffId, int primary, int secondary, int stacks)
    {
        int magnitude = primary * Mathf.Max(1, stacks);
        switch (buffId)
        {
            case "1001": return $"伤害+{magnitude}";
            case "1002": return $"防御+{magnitude}";
            case "1003": return $"费用{(magnitude >= 0 ? "+" : "")}{magnitude}";
            case "1004": return $"攻击次数+{magnitude}";
            case "1005": return $"防御次数+{magnitude}";
            case "1006": return $"攻击伤害+{magnitude}";
            case "1007": return $"防御数值+{magnitude}";
            case "1101": return $"施加{magnitude}层燃烧";
            case "1102": return $"施加{magnitude}层印记";
            case "1103": return $"获得{magnitude}层强壮";
            case "1104": return $"获得{magnitude}层坚固";
            case "1107": return $"爆炸{magnitude}次";
            case "1108": return $"献祭{primary}×{secondary}";
            default: return null;
        }
    }

    private void OnDestroy()
    {
        KillTweens();
    }

    private static AudioClip GetSelectSfx()
    {
        if (hasLoadedSelectSfx)
            return cachedSelectSfx;

        cachedSelectSfx = Resources.Load<AudioClip>("Audios/UI/select_card");
        if (cachedSelectSfx == null)
            cachedSelectSfx = Resources.Load<AudioClip>("Audios/Cards/beep1");

        hasLoadedSelectSfx = true;
        return cachedSelectSfx;
    }
}
