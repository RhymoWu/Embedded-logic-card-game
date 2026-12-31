using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CardGame.Data;

public class RunFlowUI : MonoBehaviour
{
    private const string DefaultViewResourcePath = "Prefabs/UI/RunFlowView";

    [Header("View")]
    [SerializeField] private RunFlowView viewPrefab;
    [SerializeField] private RunFlowView viewInstance;

    [Header("Layout")]
    [SerializeField] private float contentTopPadding = 20f;
    [SerializeField] private float contentBottomPadding = 20f;
    [SerializeField] private float contentSpacing = 18f;
    [SerializeField] private float footerTopPadding = 20f;
    [SerializeField] private float footerBottomPadding = 20f;
    [SerializeField] private float footerSpacing = 18f;

    private RoomSystem roomSystem;
    private Action onRewardFlowComplete;
    private Action onReturnToMenuRequested;

    private Canvas rootCanvas;
    private CanvasGroup overlayGroup;
    private RectTransform panel;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subtitleText;
    private ScrollRect contentScroll;
    private RectTransform contentRoot;
    private RectTransform footerRoot;

    private CardInstance selectedEquipSource;
    private CardInstance selectedEquipTarget;

    public bool IsOverlayVisible => overlayGroup != null && overlayGroup.blocksRaycasts;

    private void Awake()
    {
        viewInstance ??= GetComponentInChildren<RunFlowView>(true);
    }

    public void Initialize(RoomSystem system, Action rewardCompleteCallback, Action returnToMenuCallback)
    {
        roomSystem = system;
        onRewardFlowComplete = rewardCompleteCallback;
        onReturnToMenuRequested = returnToMenuCallback;
        EnsureUi();
        HideImmediate();
    }

    // ---------- 公开流程入口 ----------
    public void ShowRewardSelection()
    {
        if (roomSystem == null) return;
        selectedEquipSource = null;
        selectedEquipTarget = null;

        SetVisible(true);
        titleText.text = $"房间 {roomSystem.currentLevel} 奖励";
        subtitleText.text = $"本轮战斗开始前，还需选择 {roomSystem.RewardRoundsLeft} 张牌。";

        RebuildContent();
        for (int i = 0; i < roomSystem.CurrentOptions.Count; i++)
        {
            int optionIndex = i;
            var option = roomSystem.CurrentOptions[i];
            // string cursedText = option.CursedBuff == null
            //     ? "无额外诅咒"
            //     : $"诅咒：{option.CursedBuff.Name}  {option.CursedBuff.Description}";

            CreateCardButton(
                contentRoot,
                $"{option.Card.BaseData.Name}  费用 {option.Card.CurrentCost}\n{option.Card.BaseData.Description}",
                // $"{option.Card.BaseData.Name}  费用 {option.Card.CurrentCost}\n{option.Card.BaseData.Description}\n{cursedText}",
                () => OnRewardOptionSelected(optionIndex),
                option.Card,
                false);
        }

        CreateFooterButton("跳过本轮奖励", OnSkipRewardRequested);
        CreateFooterNote("3轮奖励结束后，可从完整卡池中选择1张装备牌，或跳过装备阶段。");
        FinalizeLayout();
        PlayContentIntro();
    }

    public void ShowRunResult(string title, string message)
    {
        SetVisible(true);
        titleText.text = title;
        subtitleText.text = message;

        RebuildContent();
        CreateFooterButton("返回主菜单", () => onReturnToMenuRequested?.Invoke());
        FinalizeLayout();
        PlayContentIntro();
    }

    public void HideAll()
    {
        selectedEquipSource = null;
        selectedEquipTarget = null;
        HideImmediate();
    }

    // ---------- 内部流程 ----------
    private void OnRewardOptionSelected(int index)
    {
        if (roomSystem == null) return;
        ProcessRewardStep(roomSystem.SelectReward(index));
    }

    private void OnSkipRewardRequested()
    {
        if (roomSystem == null) return;
        ProcessRewardStep(roomSystem.SkipReward());
    }

    private void ProcessRewardStep(RewardSelectionStep result)
    {
        switch (result)
        {
            case RewardSelectionStep.NextRound:
                ShowRewardSelection();
                break;
            case RewardSelectionStep.EquipStep:
                ShowEquipStep();
                break;
            case RewardSelectionStep.Complete:
                HideAll();
                onRewardFlowComplete?.Invoke();
                break;
        }
    }

    private void ShowEquipStep()
    {
        if (roomSystem == null) return;

        SetVisible(true);
        titleText.text = "装备阶段";
        subtitleText.text = selectedEquipSource == null
            ? "步骤1：从完整卡池中选择一张源卡牌。"
            : "步骤2：从你的主牌库中选择一张目标卡牌。";

        RebuildContent();

        if (selectedEquipSource == null)
        {
            CreateSectionLabel("装备来源");
            foreach (var source in roomSystem.GetEquipSources())
            {
                CreateCardButton(
                    contentRoot,
                    BuildCardSummary(source, showEquipEffect: true),
                    () =>
                    {
                        selectedEquipSource = source;
                        selectedEquipTarget = null;
                        ShowEquipStep();
                    },
                    source,
                    false);
            }
        }
        else
        {
            CreateSectionLabel("已选源卡");
            CreateCardButton(
                contentRoot,
                BuildCardSummary(selectedEquipSource, showEquipEffect: true),
                () => { },
                selectedEquipSource,
                true).interactable = false;

            CreateSectionLabel("牌库目标");
            IReadOnlyList<CardInstance> targets = roomSystem.GetEquipTargets(selectedEquipSource);
            foreach (var target in targets)
            {
                CreateCardButton(
                    contentRoot,
                    BuildCardSummary(target),
                    () =>
                    {
                        selectedEquipTarget = target;
                        ShowEquipStep();
                    },
                    target,
                    selectedEquipTarget == target);
            }

            if (targets.Count == 0)
                CreateFooterNote("牌库中没有适用于此源卡的有效目标卡牌。");

            CreateFooterButton("返回源卡选择", () =>
            {
                selectedEquipSource = null;
                selectedEquipTarget = null;
                ShowEquipStep();
            });
        }

        CreateFooterButton("跳过装备并开始战斗", () =>
        {
            roomSystem.SkipEquip();
            HideAll();
            onRewardFlowComplete?.Invoke();
        });

        var confirmButton = CreateFooterButton("装备并开始战斗", OnEquipConfirmed);
        confirmButton.interactable = selectedEquipSource != null && selectedEquipTarget != null;

        FinalizeLayout();
        PlayContentIntro();
    }

    private void OnEquipConfirmed()
    {
        if (roomSystem == null || selectedEquipSource == null || selectedEquipTarget == null) return;
        if (!roomSystem.EquipCard(selectedEquipSource, selectedEquipTarget)) return;

        HideAll();
        onRewardFlowComplete?.Invoke();
    }

    // ---------- UI 搭建 ----------
    private void EnsureUi()
    {
        EnsureEventSystem();
        if (viewInstance == null)
        {
            var prefab = ResolveViewPrefab();
            if (prefab == null)
            {
                Debug.LogError($"Missing run flow view prefab at Resources/{DefaultViewResourcePath} and no serialized reference was assigned.", this);
                return;
            }
            viewInstance = Instantiate(prefab, transform);
            viewInstance.name = prefab.name;
        }
        BindView();
    }

    private RunFlowView ResolveViewPrefab()
    {
        if (viewPrefab != null) return viewPrefab;
        viewPrefab = Resources.Load<RunFlowView>(DefaultViewResourcePath);
        return viewPrefab;
    }

    private void BindView()
    {
        if (viewInstance == null) return;
        rootCanvas = viewInstance.RootCanvas;
        overlayGroup = viewInstance.OverlayGroup;
        panel = viewInstance.Panel;
        titleText = viewInstance.TitleText;
        subtitleText = viewInstance.SubtitleText;
        contentScroll = viewInstance.ContentScroll;
        contentRoot = viewInstance.ContentRoot;
        footerRoot = viewInstance.FooterRoot;

        if (rootCanvas != null) rootCanvas.sortingOrder = 400;

        ConfigureVerticalLayout(contentRoot, contentTopPadding, contentBottomPadding, contentSpacing);
        ConfigureVerticalLayout(footerRoot, footerTopPadding, footerBottomPadding, footerSpacing);
    }

    private void RebuildContent()
    {
        ClearChildren(contentRoot);
        ClearChildren(footerRoot);
        Canvas.ForceUpdateCanvases();
        if (contentScroll != null) contentScroll.verticalNormalizedPosition = 1f;
    }

    private void FinalizeLayout()
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
        LayoutRebuilder.ForceRebuildLayoutImmediate(footerRoot);
        Canvas.ForceUpdateCanvases();
        if (contentScroll != null) contentScroll.verticalNormalizedPosition = 1f;
    }

    // ---------- 创建各种 UI 元素（使用预制体） ----------
    private void CreateSectionLabel(string label)
    {
        if (viewInstance.SectionLabelPrefab == null || contentRoot == null) return;
        var item = Instantiate(viewInstance.SectionLabelPrefab, contentRoot);
        item.SetText(label);
    }

    private void CreateFooterNote(string note)
    {
        if (viewInstance.FooterNotePrefab == null || footerRoot == null) return;
        var item = Instantiate(viewInstance.FooterNotePrefab, footerRoot);
        item.SetText(note);
    }

    private Button CreateFooterButton(string label, Action callback)
    {
        return CreateButtonInternal(footerRoot, label, callback, false, null);
    }

    private Button CreateCardButton(Transform parent, string label, Action callback, CardInstance card, bool isSelected)
    {
        return CreateButtonInternal(parent, label, callback, isSelected, card);
    }

    private Button CreateButtonInternal(Transform parent, string label, Action callback, bool isSelected, CardInstance card)
    {
        if (parent == null || viewInstance.ActionButtonPrefab == null)
        {
            // 后备：勉强用代码生成一个
            return CreateFallbackButton(parent, label, callback, isSelected, card);
        }

        var item = Instantiate(viewInstance.ActionButtonPrefab, parent);
        item.SetText(label);
        item.SetSelected(isSelected);
        item.SetEquipIndicator(card != null && card.EquippedCards.Count > 0);

        if (card?.BaseData?.Sprite != null && item.Button != null)
        {
            var bg = item.Button.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = card.BaseData.Sprite;
                bg.color = Color.white;
            }
        }

        item.Button?.onClick.AddListener(() => callback?.Invoke());
        return item.Button;
    }

    private Button CreateFallbackButton(Transform parent, string label, Action callback, bool isSelected, CardInstance card)
    {
        // 极简降级方案（沿用之前逻辑，但加上文本组件）
        var go = new GameObject($"Fallback_{Guid.NewGuid():N}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(940f, 100f);
        var layout = go.GetComponent<LayoutElement>();
        layout.preferredWidth = 940f;
        layout.preferredHeight = 100f;
        var img = go.GetComponent<Image>();
        img.color = isSelected ? new Color(0.52f, 0.36f, 0.14f) : new Color(0.23f, 0.32f, 0.43f, 0.96f);
        var btn = go.GetComponent<Button>();
        btn.onClick.AddListener(() => callback?.Invoke());

        if (card?.BaseData?.Sprite != null)
        {
            img.sprite = card.BaseData.Sprite;
            img.color = Color.white;
        }

        var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero; textRect.offsetMax = Vector2.zero;
        var tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.fontSize = 26;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.enableWordWrapping = true;
        return btn;
    }

    // ---------- 其他 UI 工具 ----------
    private static void ConfigureVerticalLayout(RectTransform container, float topPadding, float bottomPadding, float spacing)
    {
        if (container == null) return;
        var layout = container.GetComponent<VerticalLayoutGroup>() ?? container.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = new RectOffset(20, 20, Mathf.RoundToInt(topPadding), Mathf.RoundToInt(bottomPadding));
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = container.GetComponent<ContentSizeFitter>() ?? container.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static string BuildCardSummary(CardInstance card, bool showEquipEffect = false)
    {
        if (card?.BaseData == null) return "未知卡牌";
        string upgradedText = card.isUpgraded ? "  [已升级]" : "";
        string equippedText = card.EquippedCards.Count > 0 ? "  [已装备]" : "";
        string description = showEquipEffect
            ? BuildEquipDescription(card)
            : card.BaseData.Description;
        return $"{card.BaseData.Name}  费用 {card.CurrentCost}{upgradedText}{equippedText}\n{description}";
    }

    private static string BuildEquipDescription(CardInstance card)
    {
        if (card?.BaseData == null)
            return "无装备效果";

        if (!string.IsNullOrWhiteSpace(card.BaseData.EquipDescription))
            return $"装备：{card.BaseData.EquipDescription}";

        if (card.BaseData.EQBuffChain == null || card.BaseData.EQBuffChain.Count == 0)
            return "装备：无特殊效果";

        var descriptions = new List<string>();
        foreach (var step in card.BaseData.EQBuffChain)
        {
            if (!string.IsNullOrWhiteSpace(step.Description))
                descriptions.Add(step.Description);
            else if (!string.IsNullOrWhiteSpace(step.BuffId))
                descriptions.Add($"buff {step.BuffId}");
        }

        return descriptions.Count > 0
            ? $"装备：{string.Join(" | ", descriptions)}"
            : "装备：无特殊效果";
    }

    private static void ClearChildren(Transform target)
    {
        if (target == null) return;
        for (int i = target.childCount - 1; i >= 0; i--)
            Destroy(target.GetChild(i).gameObject);
    }

    // ---------- 动画 ----------
    private void HideImmediate()
    {
        KillVisibilityTweens();
        if (overlayGroup == null) return;
        overlayGroup.alpha = 0f;
        overlayGroup.interactable = false;
        overlayGroup.blocksRaycasts = false;
        if (panel != null)
        {
            panel.anchoredPosition = new Vector2(0f, -24f);
            panel.localScale = Vector3.one * 0.96f;
        }
    }

    private void SetVisible(bool visible)
    {
        if (overlayGroup == null) return;
        KillVisibilityTweens();
        if (visible)
        {
            bool wasVisible = overlayGroup.blocksRaycasts;
            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;
            if (wasVisible)
            {
                overlayGroup.alpha = 1f;
                if (panel != null) { panel.anchoredPosition = Vector2.zero; panel.localScale = Vector3.one; }
                return;
            }
            overlayGroup.alpha = 0f;
            if (panel != null) { panel.anchoredPosition = new Vector2(0f, -24f); panel.localScale = Vector3.one * 0.96f; }
            overlayGroup.DOFade(1f, 0.18f).SetEase(Ease.OutQuad);
            if (panel != null)
            {
                panel.DOAnchorPos(Vector2.zero, 0.24f).SetEase(Ease.OutCubic);
                panel.DOScale(1f, 0.24f).SetEase(Ease.OutBack);
            }
        }
        else
        {
            overlayGroup.DOFade(0f, 0.14f).SetEase(Ease.InQuad).OnComplete(() =>
            {
                overlayGroup.interactable = false;
                overlayGroup.blocksRaycasts = false;
            });
            if (panel != null)
            {
                panel.DOAnchorPos(new Vector2(0f, -18f), 0.14f).SetEase(Ease.InCubic);
                panel.DOScale(0.97f, 0.14f).SetEase(Ease.InBack);
            }
        }
    }

    private void PlayContentIntro()
    {
        Canvas.ForceUpdateCanvases();
        AnimateContainerChildren(contentRoot, 0f);
        AnimateContainerChildren(footerRoot, 0.08f);
    }

    private void AnimateContainerChildren(Transform container, float initialDelay)
    {
        if (container == null) return;
        for (int i = 0; i < container.childCount; i++)
        {
            var child = container.GetChild(i) as RectTransform;
            if (child == null) continue;
            child.DOKill();
            var group = child.GetComponent<CanvasGroup>() ?? child.gameObject.AddComponent<CanvasGroup>();
            group.DOKill();
            group.alpha = 0f;
            child.localScale = Vector3.one * 0.97f;
            float delay = initialDelay + i * 0.035f;
            group.DOFade(1f, 0.16f).SetEase(Ease.OutQuad).SetDelay(delay);
            child.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetDelay(delay);
        }
    }

    private void KillVisibilityTweens()
    {
        if (overlayGroup != null) overlayGroup.DOKill();
        if (panel != null) panel.DOKill();
    }

    private static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        var obj = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(obj);
    }

    private void OnDestroy()
    {
        KillVisibilityTweens();
    }
}