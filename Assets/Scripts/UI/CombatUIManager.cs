using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using CardGame.Data;
using CardGame.Combat;

[System.Serializable]
public class LevelBackgroundEntry
{
    public int level = 1;
    public List<Sprite> overlaySprites = new List<Sprite>();
}

public class CombatUIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Player player;
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private HandLayoutManager handLayout;
    [SerializeField] private PileViewerUI pileViewer;
    [SerializeField] private RoomSystem roomSystem;

    [Header("Pile Buttons")]
    [SerializeField] private Button drawPileButton;
    [SerializeField] private Button discardPileButton;
    [SerializeField] private Button exhaustPileButton;

    [Header("Pile Counts")]
    [SerializeField] private TextMeshProUGUI drawPileCountText;
    [SerializeField] private TextMeshProUGUI discardPileCountText;
    [SerializeField] private TextMeshProUGUI exhaustPileCountText;

    [Header("Player Status")]
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI mpText;
    [SerializeField] private TextMeshProUGUI blockText;
    [SerializeField] private Slider hpSlider;
    // 玩家 buff 文字已移除，改用图标

    [Header("Monster Status")]
    [SerializeField] private RectTransform monsterStatusRoot;
    [SerializeField] private TextMeshProUGUI monsterHpText;
    [SerializeField] private TextMeshProUGUI monsterBlockText;
    [SerializeField] private Slider monsterHpSlider;
    // 怪物 buff 文字已移除，改用图标
    [SerializeField] private TextMeshProUGUI monsterIntentText;

    [SerializeField] private bool monsterStatusFollowsWorld = true;
    [SerializeField] private bool monsterStatusUseWorldSpaceCanvas = true;
    [SerializeField] private Vector3 monsterStatusWorldOffset = new Vector3(0f, -1.6f, 0f);
    [SerializeField] private Vector3 monsterIntentWorldOffset = new Vector3(0f, 2.6f, 0f);
    [SerializeField] private float monsterWorldUiScale = 0.01f;
    [SerializeField] private int monsterWorldUiSortingOrderOffset = 1;

    [Header("Turn Control")]
    [SerializeField] private Button endTurnButton;
    [SerializeField] private TextMeshProUGUI turnPhaseText;

    [Header("Effects")]
    [SerializeField] private float mpShakeDuration = 0.3f;

    [Header("Battle Background")]
    [SerializeField] private Image battleBaseBackgroundImage;
    [SerializeField] private Transform battleBackgroundWorldRoot;
    [SerializeField] private SpriteRenderer battleBaseBackgroundRenderer;
    [SerializeField] private bool autoCreateBattleBackground = true;
    [SerializeField] private Sprite defaultBattleBaseBackground;
    [SerializeField] private string defaultBattleBaseBackgroundResourceName = "Sprites/background/背景";
    [SerializeField] private List<LevelBackgroundEntry> levelBackgrounds = new List<LevelBackgroundEntry>();
    [SerializeField] private Transform battleBackgroundOverlayWorldRoot;
    [SerializeField] private string battleBackgroundSortingLayerName = "Default";
    [SerializeField] private int battleBaseBackgroundSortingOrder = -20;
    [SerializeField] private string battleBackgroundOverlaySortingLayerName = "Default";
    [SerializeField] private int battleBackgroundOverlaySortingOrder = -10;
    [SerializeField] private float battleBackgroundDistanceFromCamera = 10f;

    [Header("Block UI")]
    [SerializeField] private Sprite playerBlockBackdropSprite;
    [SerializeField] private Sprite monsterBlockBackdropSprite;
    [SerializeField] private Color playerBlockBackdropColor = new Color(1f, 1f, 1f, 0.45f);
    [SerializeField] private Color monsterBlockBackdropColor = new Color(1f, 1f, 1f, 0.45f);
    [SerializeField] private Vector2 playerBlockBackdropSize = new Vector2(64f, 64f);
    [SerializeField] private Vector2 monsterBlockBackdropSize = new Vector2(72f, 72f);

    [Header("Buff Icons")]
    [SerializeField] private GameObject buffIconPrefab;
    [SerializeField] private Sprite defaultBuffIcon;
    [SerializeField] private Vector2 playerBuffIconOffset = new Vector2(0f, -42f);   // 新增
    [SerializeField] private Vector2 monsterBuffIconOffset = new Vector2(0f, -60f);  // 新增

    private DeckSystem DeckSystem => player?.DeckSystem;
    private bool _isBusy;
    private Canvas _rootCanvas;
    private Camera _uiCamera;
    private Camera _worldCamera;
    private RectTransform _dynamicUiRoot;
    private Canvas _monsterWorldCanvas;
    private RectTransform _monsterWorldUiRoot;

    private CanvasGroup _victoryPopupGroup;
    private TextMeshProUGUI _victoryPopupText;
    private Image _playerBlockBackdrop;
    private Image _monsterBlockBackdrop;
    private readonly List<SpriteRenderer> _battleOverlayRenderers = new List<SpriteRenderer>();

    // Buff 图标系统
    private RectTransform playerBuffRoot;
    private RectTransform monsterBuffRoot;
    private List<RectTransform> playerBuffIcons = new List<RectTransform>();
    private List<RectTransform> monsterBuffIcons = new List<RectTransform>();

    private void Start()
    {
        if (combatManager == null)
            combatManager = FindObjectOfType<CombatManager>();
        if (player == null)
            player = FindObjectOfType<Player>();
        if (roomSystem == null)
            roomSystem = FindObjectOfType<RoomSystem>();

        var sliderCanvas = hpSlider != null ? hpSlider.GetComponentInParent<Canvas>() : null;
        _rootCanvas = sliderCanvas != null
            ? sliderCanvas.rootCanvas
            : GetComponentInParent<Canvas>();
        if (_rootCanvas == null)
            _rootCanvas = FindObjectOfType<Canvas>();
        if (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            _uiCamera = _rootCanvas.worldCamera;
        _worldCamera = Camera.main;

        EnsureDynamicStatusUi();
        EnsureBattleBackground();
        EnsureBuffIconContainers();
        EnsureBlockBackdrops();

        if (handLayout != null)
            handLayout.OnPlayRequested = OnCardPlayRequested;

        drawPileButton?.onClick.AddListener(() => pileViewer?.ShowDrawPile(DeckSystem.DrawPile));
        discardPileButton?.onClick.AddListener(() => pileViewer?.ShowDiscardPile(DeckSystem.DiscardPile));
        exhaustPileButton?.onClick.AddListener(() => pileViewer?.ShowExhaustPile(DeckSystem.ExhaustPile));
        endTurnButton?.onClick.AddListener(OnEndTurnClicked);
    }

    private void LateUpdate()
    {
        if (_worldCamera == null)
            _worldCamera = Camera.main;

        UpdateBattleBackgroundTransforms();
        UpdateMonsterStatusPositions();
    }

    private void OnEnable()
    {
        if (DeckSystem == null)
            return;

        DeckSystem.OnHandChanged += RefreshHandUI;
        DeckSystem.OnPileChanged += RefreshPileUI;
    }

    private void OnDisable()
    {
        if (DeckSystem == null)
            return;

        DeckSystem.OnHandChanged -= RefreshHandUI;
        DeckSystem.OnPileChanged -= RefreshPileUI;
    }

    public void OnBattleStart()
    {
        EnsureDynamicStatusUi();
        EnsureBattleBackground();
        EnsureBuffIconContainers();
        EnsureBlockBackdrops();

        if (DeckSystem != null)
        {
            DeckSystem.OnHandChanged -= RefreshHandUI;
            DeckSystem.OnPileChanged -= RefreshPileUI;
            DeckSystem.OnHandChanged += RefreshHandUI;
            DeckSystem.OnPileChanged += RefreshPileUI;
        }

        SetTurnPhaseText("Player Turn");
        RefreshBattleBackground();
        RefreshAllUI();
    }

    public void ShowRoomVictoryPopup(int roomNumber, float durationSeconds = 3f)
    {
        EnsureDynamicStatusUi();
        if (_victoryPopupGroup == null || _victoryPopupText == null)
            return;

        _victoryPopupGroup.gameObject.SetActive(true);
        _victoryPopupGroup.DOKill();
        _victoryPopupText.DOKill();
        _victoryPopupText.text = $"Room{roomNumber}\u80dc\u5229\uff01";
        _victoryPopupGroup.alpha = 0f;
        _victoryPopupGroup.interactable = false;
        _victoryPopupGroup.blocksRaycasts = false;
        _victoryPopupGroup.DOFade(1f, 0.2f).SetEase(Ease.OutQuad);
        DOVirtual.DelayedCall(durationSeconds, () =>
        {
            if (_victoryPopupGroup == null)
                return;

            _victoryPopupGroup.DOFade(0f, 0.25f).SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    if (_victoryPopupGroup != null)
                        _victoryPopupGroup.gameObject.SetActive(false);
                });
        });
    }

    private void OnCardPlayRequested(CardUI cardUI)
    {
        if (_isBusy || cardUI?.CardInstance == null)
            return;

        var card = cardUI.CardInstance;
        if (!player.CanPlayCard(card))
        {
            ShakeMpText();
            handLayout.UpdateAffordability(player.currentMp);
            cardUI.MoveToHome();
            return;
        }

        // 1. 先播放飞出动画（移除 UI 列表，但不改变数据）
        Vector2? flyTarget = null;
        if (combatManager != null && combatManager.monster != null)
        {
            Vector3 worldPos = combatManager.monster.transform.position;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            RectTransform canvasRect = _rootCanvas.transform as RectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPos,
                _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _uiCamera,
                out Vector2 uiPos);
            flyTarget = uiPos;
        }
        handLayout.RemoveCard(cardUI, animate: true, flyTarget: flyTarget);

        // 2. 再执行数据层面的打出（触发 OnHandChanged -> RefreshHandUI）
        bool success = player.TryPlayCard(card);

        RefreshPileUI();
        RefreshPlayerStatus();
        RefreshMonsterStatus();
    }

    public void ForceRefresh()
    {
        EnsureDynamicStatusUi();
        EnsureBattleBackground();
        EnsureBuffIconContainers();
        EnsureBlockBackdrops();
        RefreshBattleBackground();
        RefreshAllUI();
    }

    private void OnEndTurnClicked()
    {
        if (_isBusy)
            return;

        _isBusy = true;
        if (endTurnButton != null)
            endTurnButton.interactable = false;
        SetTurnPhaseText("Enemy Turn");
        PlayMonsterIntentEffect();
        handLayout.ClearHand(animate: true);

        DOVirtual.DelayedCall(0.4f, () =>
        {
            if (combatManager != null)
                combatManager.EndPlayerTurn();
            else
                Debug.LogError("[CombatUIManager] combatManager is missing.");
        }, ignoreTimeScale: false);
    }

    public void OnPlayerTurnStart()
    {
        _isBusy = false;
        if (endTurnButton != null)
            endTurnButton.interactable = true;
        SetTurnPhaseText("Player Turn");
        RefreshAllUI();
        PlayMonsterIntentEffect();
    }

    private void RefreshHandUI()
    {
        if (DeckSystem == null || handLayout == null || player == null) return;
        handLayout.RefreshHand(DeckSystem.Hand, player.currentMp);
    }
    private void RefreshPileUI()
    {
        if (DeckSystem == null)
            return;

        if (drawPileCountText != null) drawPileCountText.text = DeckSystem.DrawPile.Count.ToString();
        if (discardPileCountText != null) discardPileCountText.text = DeckSystem.DiscardPile.Count.ToString();
        if (exhaustPileCountText != null) exhaustPileCountText.text = DeckSystem.ExhaustPile.Count.ToString();
    }

    // ---------- 状态刷新（使用图标替代文字）----------
    private void RefreshHpBlockBuffStatus(
        int currentHp,
        int maxHp,
        int currentBlock,
        List<BuffInstance> buffs,
        TextMeshProUGUI targetHpText,
        TextMeshProUGUI targetBlockText,
        Slider targetHpSlider,
        RectTransform buffRoot,
        List<RectTransform> buffIconList)
    {
        if (targetHpText != null)
            targetHpText.text = $"{currentHp} / {maxHp}";

        if (targetBlockText != null)
            targetBlockText.text = currentBlock > 0 ? currentBlock.ToString() : "0";

        if (targetHpSlider != null)
        {
            targetHpSlider.maxValue = maxHp;
            targetHpSlider.DOKill();
            targetHpSlider.DOValue(currentHp, 0.3f).SetEase(Ease.OutQuad);
        }

        if (buffRoot != null)
            UpdateBuffIcons(buffs, buffRoot, buffIconList);
    }

    private void RefreshPlayerStatus()
    {
        if (player == null)
            return;

        RefreshHpBlockBuffStatus(
            player.currentHp,
            player.maxHp,
            player.currentBlock,
            player.Buffs,
            hpText,
            blockText,
            hpSlider,
            playerBuffRoot,
            playerBuffIcons
        );

        if (mpText != null)
            mpText.text = $"{player.currentMp} / {player.maxMp}";
    }

    private void RefreshMonsterStatus()
    {
        var monster = combatManager != null ? combatManager.monster : null;
        bool hasMonster = monster != null && monster.BaseData != null && monster.IsAlive;

        SetMonsterStatusVisible(hasMonster);
        if (!hasMonster)
            return;

        RefreshHpBlockBuffStatus(
            monster.CurrentHp,
            monster.MaxHp,
            monster.CurrentBlock,
            monster.Buffs,
            monsterHpText,
            monsterBlockText,
            monsterHpSlider,
            monsterBuffRoot,
            monsterBuffIcons
        );

        if (monsterIntentText != null)
        {
            monsterIntentText.text = string.IsNullOrEmpty(monster.CurrentIntentText)
                ? "Intent: Unknown"
                : monster.CurrentIntentText;
        }
    }

    private void RefreshAllUI()
    {
        RefreshHandUI();
        RefreshPileUI();
        RefreshPlayerStatus();
        RefreshMonsterStatus();
        UpdateMonsterStatusPositions();
    }

    private void EnsureBattleBackground()
    {
        DisableLegacyBattleBaseBackgroundImage();
        EnsureBattleBackgroundWorldRoot();
        EnsureBattleBackgroundOverlayWorldRoot();
    }

    private void RefreshBattleBackground()
    {
        EnsureBattleBackground();

        RefreshBattleBaseBackground();
        RefreshBattleBackgroundOverlays();
    }

    private void RefreshBattleBaseBackground()
    {
        Sprite baseSprite = defaultBattleBaseBackground;
        if (baseSprite == null && !string.IsNullOrWhiteSpace(defaultBattleBaseBackgroundResourceName))
            baseSprite = Resources.Load<Sprite>(defaultBattleBaseBackgroundResourceName);
        if (baseSprite == null)
            baseSprite = LoadFallbackBattleBaseBackground();

        EnsureBattleBackgroundWorldRoot();
        if (battleBaseBackgroundRenderer == null)
            return;

        if (baseSprite != null)
            battleBaseBackgroundRenderer.sprite = baseSprite;

        battleBaseBackgroundRenderer.enabled = battleBaseBackgroundRenderer.sprite != null;
        ConfigureBattleBaseRenderer(battleBaseBackgroundRenderer);
    }

    private void RefreshBattleBackgroundOverlays()
    {
        EnsureBattleBackgroundOverlayWorldRoot();
        if (battleBackgroundOverlayWorldRoot == null)
            return;

        var entry = GetCurrentLevelBackgroundEntry();
        int overlayCount = entry?.overlaySprites != null ? entry.overlaySprites.Count : 0;

        EnsureOverlayRendererPool(overlayCount);

        for (int i = 0; i < _battleOverlayRenderers.Count; i++)
        {
            var renderer = _battleOverlayRenderers[i];
            if (renderer == null)
                continue;

            bool shouldShow = i < overlayCount && entry.overlaySprites[i] != null;
            renderer.sprite = shouldShow ? entry.overlaySprites[i] : null;
            renderer.enabled = shouldShow;
            if (shouldShow)
                ConfigureBattleOverlayRenderer(renderer);
        }

        UpdateBattleBackgroundTransforms();
    }

    private LevelBackgroundEntry GetCurrentLevelBackgroundEntry()
    {
        int currentLevel = roomSystem != null ? roomSystem.currentLevel : 1;
        LevelBackgroundEntry fallbackEntry = null;

        for (int i = 0; i < levelBackgrounds.Count; i++)
        {
            var entry = levelBackgrounds[i];
            if (entry == null)
                continue;

            if (entry.level == currentLevel)
                return entry;

            if (entry.level == 0 && fallbackEntry == null)
                fallbackEntry = entry;
        }

        return fallbackEntry;
    }

    private void EnsureOverlayRendererPool(int requiredCount)
    {
        while (_battleOverlayRenderers.Count < requiredCount)
        {
            var go = new GameObject($"BattleBackgroundOverlay_{_battleOverlayRenderers.Count}", typeof(SpriteRenderer));
            go.transform.SetParent(battleBackgroundOverlayWorldRoot, false);
            var renderer = go.GetComponent<SpriteRenderer>();
            ConfigureBattleOverlayRenderer(renderer);
            _battleOverlayRenderers.Add(renderer);
        }
    }

    private void EnsureBattleBackgroundOverlayWorldRoot()
    {
        if (battleBackgroundOverlayWorldRoot != null || !autoCreateBattleBackground)
            return;

        var go = new GameObject("BattleBackgroundOverlayWorldRoot");
        battleBackgroundOverlayWorldRoot = go.transform;
        if (battleBackgroundWorldRoot != null)
            battleBackgroundOverlayWorldRoot.SetParent(battleBackgroundWorldRoot, false);
    }

    private void EnsureBattleBackgroundWorldRoot()
    {
        if (battleBaseBackgroundRenderer == null)
            battleBaseBackgroundRenderer = FindLegacyBattleBackgroundRenderer();

        if (battleBaseBackgroundRenderer != null && battleBackgroundWorldRoot == null)
            battleBackgroundWorldRoot = battleBaseBackgroundRenderer.transform.parent;

        if (battleBackgroundWorldRoot == null && autoCreateBattleBackground)
        {
            var go = new GameObject("BattleBackgroundWorldRoot");
            battleBackgroundWorldRoot = go.transform;
        }

        if (battleBackgroundWorldRoot == null)
            return;

        if (battleBaseBackgroundRenderer == null)
        {
            var go = new GameObject("BattleBaseBackground", typeof(SpriteRenderer));
            go.transform.SetParent(battleBackgroundWorldRoot, false);
            battleBaseBackgroundRenderer = go.GetComponent<SpriteRenderer>();
        }

        if (battleBackgroundOverlayWorldRoot != null && battleBackgroundOverlayWorldRoot.parent != battleBackgroundWorldRoot)
            battleBackgroundOverlayWorldRoot.SetParent(battleBackgroundWorldRoot, false);
    }

    private void ConfigureBattleOverlayRenderer(SpriteRenderer renderer)
    {
        if (renderer == null)
            return;

        renderer.sortingLayerName = string.IsNullOrWhiteSpace(battleBackgroundOverlaySortingLayerName)
            ? "Default"
            : battleBackgroundOverlaySortingLayerName;
        renderer.sortingOrder = battleBackgroundOverlaySortingOrder;
        renderer.color = Color.white;
    }

    private void ConfigureBattleBaseRenderer(SpriteRenderer renderer)
    {
        if (renderer == null)
            return;

        renderer.sortingLayerName = string.IsNullOrWhiteSpace(battleBackgroundSortingLayerName)
            ? "Default"
            : battleBackgroundSortingLayerName;
        renderer.sortingOrder = battleBaseBackgroundSortingOrder;
        renderer.color = Color.white;
    }

    private void UpdateBattleBackgroundTransforms()
    {
        if (_worldCamera == null)
            return;

        float distance = Mathf.Max(0.01f, battleBackgroundDistanceFromCamera);
        Vector3 center = _worldCamera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, distance));
        Vector2 viewportSize = GetWorldViewportSize(_worldCamera, distance);

        if (battleBackgroundWorldRoot != null)
        {
            battleBackgroundWorldRoot.position = new Vector3(center.x, center.y, 0f);
            battleBackgroundWorldRoot.rotation = Quaternion.identity;
        }

        if (battleBaseBackgroundRenderer != null && battleBaseBackgroundRenderer.sprite != null)
        {
            battleBaseBackgroundRenderer.transform.localPosition = Vector3.zero;
            battleBaseBackgroundRenderer.transform.localRotation = Quaternion.identity;
            battleBaseBackgroundRenderer.transform.localScale = GetSpriteScaleToCoverViewport(
                battleBaseBackgroundRenderer.sprite,
                viewportSize);
            ConfigureBattleBaseRenderer(battleBaseBackgroundRenderer);
        }

        if (battleBackgroundOverlayWorldRoot == null)
            return;

        battleBackgroundOverlayWorldRoot.localPosition = Vector3.zero;
        battleBackgroundOverlayWorldRoot.localRotation = Quaternion.identity;
        foreach (var renderer in _battleOverlayRenderers)
        {
            if (renderer == null || renderer.sprite == null)
                continue;

            renderer.transform.localPosition = Vector3.zero;
            renderer.transform.localRotation = Quaternion.identity;
            renderer.transform.localScale = GetSpriteScaleToCoverViewport(renderer.sprite, viewportSize);
            ConfigureBattleOverlayRenderer(renderer);
        }
    }

    private void DisableLegacyBattleBaseBackgroundImage()
    {
        if (battleBaseBackgroundImage == null)
            return;

        battleBaseBackgroundImage.enabled = false;
    }

    private SpriteRenderer FindLegacyBattleBackgroundRenderer()
    {
        var renderers = FindObjectsOfType<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            var renderer = renderers[i];
            if (renderer != null && renderer.gameObject.name == "BackGround")
                return renderer;
        }

        return null;
    }

    private Sprite LoadFallbackBattleBaseBackground()
    {
        Sprite sprite = Resources.Load<Sprite>("Sprites/background/背景");
        if (sprite != null)
            return sprite;

        sprite = Resources.Load<Sprite>("Sprites/background/背景 1");
        if (sprite != null)
            return sprite;

        return Resources.Load<Sprite>("Sprites/background");
    }

    private static Vector2 GetWorldViewportSize(Camera camera, float distance)
    {
        if (camera == null)
            return Vector2.one;

        if (camera.orthographic)
            return new Vector2(camera.orthographicSize * 2f * camera.aspect, camera.orthographicSize * 2f);

        Vector3 bottomLeft = camera.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
        Vector3 topRight = camera.ViewportToWorldPoint(new Vector3(1f, 1f, distance));
        return new Vector2(Mathf.Abs(topRight.x - bottomLeft.x), Mathf.Abs(topRight.y - bottomLeft.y));
    }

    private static Vector3 GetSpriteScaleToCoverViewport(Sprite sprite, Vector2 viewportSize)
    {
        if (sprite == null)
            return Vector3.one;

        Vector2 spriteSize = sprite.bounds.size;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
            return Vector3.one;

        float scale = Mathf.Max(viewportSize.x / spriteSize.x, viewportSize.y / spriteSize.y);
        return new Vector3(scale, scale, 1f);
    }

    private Image CreateFullscreenImage(string objectName, Transform parent)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;

        var rect = image.rectTransform;
        ConfigureFullscreenRect(rect);
        return image;
    }

    private void ConfigureFullscreenRect(RectTransform rect)
    {
        if (rect == null)
            return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    // ---------- Buff 图标系统 ----------
    private void EnsureBuffIconContainers()
    {
        if (playerBuffRoot == null)
        {
            Transform parent = hpSlider != null
                ? hpSlider.transform.parent
                : (_dynamicUiRoot != null ? _dynamicUiRoot : _rootCanvas.transform);
            playerBuffRoot = CreateBuffRoot("PlayerBuffIcons", parent);
            playerBuffRoot.anchoredPosition = playerBuffIconOffset;
        }
        if (monsterBuffRoot == null)
        {
            Transform parent = monsterStatusRoot != null
                ? monsterStatusRoot
                : (_dynamicUiRoot != null ? _dynamicUiRoot : _rootCanvas.transform);
            monsterBuffRoot = CreateBuffRoot("MonsterBuffIcons", parent);
        }

        if (monsterBuffRoot != null)
        {
            Transform parent = monsterStatusRoot != null
                ? monsterStatusRoot
                : (_dynamicUiRoot != null ? _dynamicUiRoot : _rootCanvas.transform);
            monsterBuffRoot.SetParent(parent, false);
            monsterBuffRoot.anchoredPosition = monsterBuffIconOffset;
        }
    }

    private RectTransform CreateBuffRoot(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        go.transform.SetParent(parent, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(400f, 48f);
        rect.localScale = Vector3.one;

        var layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        return rect;
    }

    private void UpdateBuffIcons(List<BuffInstance> buffs, RectTransform parent, List<RectTransform> iconList)
    {
        foreach (var icon in iconList)
        {
            if (icon != null)
                Destroy(icon.gameObject);
        }
        iconList.Clear();

        if (buffs == null || parent == null)
            return;

        foreach (var buff in buffs)
        {
            if (buff == null || buff.IsExpired || buff.BaseData == null || !buff.BaseData.isShow)
                continue;

            var iconRect = CreateBuffIcon(buff);
            iconRect.SetParent(parent, false);
            iconList.Add(iconRect);
        }
    }

    private RectTransform CreateBuffIcon(BuffInstance buff)
    {
        GameObject go;
        if (buffIconPrefab != null)
        {
            go = Instantiate(buffIconPrefab);
        }
        else
        {
            go = new GameObject("BuffIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;

            var layout = go.GetComponent<LayoutElement>();
            layout.preferredWidth = 48f;
            layout.preferredHeight = 48f;

            var labelGo = new GameObject("StackCount", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(go.transform, false);
            var label = labelGo.GetComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = 16;
            label.alignment = TextAlignmentOptions.BottomRight;
            label.color = Color.white;
            label.enableWordWrapping = false;

            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
        }

        var rect = go.GetComponent<RectTransform>();
        rect.localScale = Vector3.one;
        rect.sizeDelta = new Vector2(48f, 48f);

        var image = go.GetComponent<Image>();
        if (image != null)
        {
            Sprite icon = GetBuffIcon(buff.BaseData.Id) ?? defaultBuffIcon;
            image.sprite = icon;
            if (icon != null)
                image.color = Color.white;
            else
                image.color = Color.gray;
        }

        var stackText = go.GetComponentInChildren<TextMeshProUGUI>();
        if (stackText != null)
        {
            stackText.text = buff.StackCount > 1 ? buff.StackCount.ToString() : "";
        }

        return rect;
    }

    private Sprite GetBuffIcon(string buffId)
    {
        if (string.IsNullOrEmpty(buffId))
            return null;
        return Resources.Load<Sprite>($"Icons/Buffs/{buffId}");
    }

    // ---------- UI 动态保障工具 ----------
    private void SetTurnPhaseText(string text)
    {
        if (turnPhaseText == null)
            return;

        turnPhaseText.text = text;
        turnPhaseText.transform.DOKill();
        turnPhaseText.transform.localScale = Vector3.one * 1.3f;
        turnPhaseText.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack);
    }

    private void ShakeMpText()
    {
        if (mpText == null)
            return;

        mpText.transform.DOKill();
        mpText.transform.DOShakePosition(mpShakeDuration, strength: 8f, vibrato: 20);
        mpText.DOColor(Color.red, 0.1f).OnComplete(() => mpText.DOColor(Color.white, 0.2f));
    }

    private void PlayMonsterIntentEffect()
    {
        if (monsterIntentText == null || !monsterIntentText.gameObject.activeInHierarchy)
            return;

        var effect = monsterIntentText.GetComponent<IntentTextEffect>();
        if (effect != null)
            effect.PlayEffect();
    }

    private void EnsureDynamicStatusUi()
    {
        if (_rootCanvas == null)
            return;

        if (_dynamicUiRoot == null)
            _dynamicUiRoot = CreateDynamicUiRoot();

        // 玩家 Buff 图标容器已在 EnsureBuffIconContainers 中处理
        // 怪物状态 (除 buff 外) 仍需保障
        EnsureMonsterStatusUi();

        if (_victoryPopupGroup == null || _victoryPopupText == null)
            CreateVictoryPopup();
    }

    private void EnsureBlockBackdrops()
    {
        _playerBlockBackdrop = EnsureBlockBackdrop(
            _playerBlockBackdrop,
            blockText,
            "PlayerBlockBackdrop",
            playerBlockBackdropSprite,
            playerBlockBackdropColor,
            playerBlockBackdropSize);

        _monsterBlockBackdrop = EnsureBlockBackdrop(
            _monsterBlockBackdrop,
            monsterBlockText,
            "MonsterBlockBackdrop",
            monsterBlockBackdropSprite,
            monsterBlockBackdropColor,
            monsterBlockBackdropSize);
    }

    private Image EnsureBlockBackdrop(
        Image existing,
        TextMeshProUGUI targetText,
        string objectName,
        Sprite sprite,
        Color color,
        Vector2 size)
    {
        if (targetText == null || sprite == null)
            return existing;

        Image backdrop = existing;
        if (backdrop == null)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(targetText.transform.parent, false);
            backdrop = go.GetComponent<Image>();
            backdrop.raycastTarget = false;
        }

        var targetRect = targetText.rectTransform;
        var rect = backdrop.rectTransform;
        rect.SetParent(targetText.transform.parent, false);
        int targetSiblingIndex = targetText.transform.GetSiblingIndex();
        rect.anchorMin = targetRect.anchorMin;
        rect.anchorMax = targetRect.anchorMax;
        rect.pivot = targetRect.pivot;
        rect.anchoredPosition = targetRect.anchoredPosition;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;

        backdrop.sprite = sprite;
        backdrop.color = color;
        backdrop.preserveAspect = true;
        backdrop.transform.SetSiblingIndex(Mathf.Max(0, targetSiblingIndex));
        targetText.transform.SetSiblingIndex(Mathf.Min(backdrop.transform.GetSiblingIndex() + 1, targetText.transform.parent.childCount - 1));
        return backdrop;
    }

    // 玩家 Buff 文字已移除，不再需要 EnsurePlayerBuffUi
    private void EnsureMonsterStatusUi()
    {
        Transform parent = GetMonsterUiParent();
        if (parent == null)
            return;

        if (monsterStatusRoot == null)
            monsterStatusRoot = CreateRootRect("MonsterStatusRoot", parent);

        ConfigureRootRect(monsterStatusRoot, parent, new Vector2(360f, 100f));

        EnsureSliderInRoot(ref monsterHpSlider, hpSlider, monsterStatusRoot, "MonsterHpSlider");
        EnsureTextInRoot(ref monsterHpText, hpText, monsterStatusRoot, "MonsterHpText", 24f);
        EnsureTextInRoot(ref monsterBlockText, blockText, monsterStatusRoot, "MonsterBlockText", 28f);
        EnsureStandaloneText(ref monsterIntentText, hpText, parent, "MonsterIntentText", 36f);
        // 不再创建 monsterBuffText，已用图标代替
        EnsureStandaloneText(ref monsterIntentText, hpText, "MonsterIntentText", 36f);

        ConfigureSliderRect(monsterHpSlider, Vector2.zero);
        ConfigureTextRect(monsterHpText, Vector2.zero, new Vector2(220f, 30f));
        ConfigureTextRect(monsterBlockText, new Vector2(160f, 0f), new Vector2(96f, 30f));
        ConfigureTextRect(monsterIntentText, Vector2.zero, new Vector2(360f, 40f));

        if (monsterIntentText != null)
        {
            monsterIntentText.alignment = TextAlignmentOptions.Center;
            monsterIntentText.enableWordWrapping = false;
        }
    }

    private RectTransform CreateDynamicUiRoot()
    {
        var go = new GameObject("DynamicCombatUiRoot", typeof(RectTransform));
        go.transform.SetParent(_rootCanvas.transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.SetAsLastSibling();
        return rect;
    }

    private RectTransform CreateRootRect(string objectName, Transform parent)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(360f, 100f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        go.SetActive(false);
        return rect;
    }

    private Slider CreateSliderClone(Slider template, string objectName, Transform parent)
    {
        var slider = Instantiate(template, parent);
        slider.name = objectName;
        var rect = slider.transform as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        slider.value = slider.maxValue;
        return slider;
    }

    private TextMeshProUGUI CreateTextClone(
        TextMeshProUGUI template,
        string objectName,
        Transform parent,
        Vector2 anchoredPosition,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        if (template == null)
        {
            var fallback = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            fallback.transform.SetParent(parent, false);
            var fallbackText = fallback.GetComponent<TextMeshProUGUI>();
            fallbackText.font = TMP_Settings.defaultFontAsset;
            fallbackText.fontSize = fontSize;
            fallbackText.alignment = alignment;
            fallbackText.color = Color.white;
            fallbackText.enableWordWrapping = true;
            fallbackText.text = string.Empty;
            var fallbackRect = fallback.GetComponent<RectTransform>();
            fallbackRect.anchorMin = new Vector2(0.5f, 0.5f);
            fallbackRect.anchorMax = new Vector2(0.5f, 0.5f);
            fallbackRect.pivot = new Vector2(0.5f, 0.5f);
            fallbackRect.sizeDelta = new Vector2(360f, 50f);
            fallbackRect.anchoredPosition = anchoredPosition;
            fallbackRect.localScale = Vector3.one;
            return fallbackText;
        }

        var text = Instantiate(template, parent);
        text.name = objectName;
        text.text = string.Empty;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        var rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.localScale = Vector3.one;
        return text;
    }

    private void CreateVictoryPopup()
    {
        if (_rootCanvas == null)
            return;

        var panel = new GameObject("VictoryPopup", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panel.transform.SetParent(_dynamicUiRoot != null ? _dynamicUiRoot : _rootCanvas.transform, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(340f, 120f);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;

        var image = panel.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.82f);

        _victoryPopupGroup = panel.GetComponent<CanvasGroup>();
        _victoryPopupGroup.alpha = 0f;
        panel.SetActive(false);

        _victoryPopupText = CreateTextClone(
            turnPhaseText != null ? turnPhaseText : hpText,
            "VictoryPopupText",
            panel.transform,
            Vector2.zero,
            34f,
            TextAlignmentOptions.Center);
        _victoryPopupText.rectTransform.anchorMin = Vector2.zero;
        _victoryPopupText.rectTransform.anchorMax = Vector2.one;
        _victoryPopupText.rectTransform.offsetMin = Vector2.zero;
        _victoryPopupText.rectTransform.offsetMax = Vector2.zero;
    }

    private void SetMonsterStatusVisible(bool visible)
    {
        if (monsterStatusRoot != null)
            monsterStatusRoot.gameObject.SetActive(visible);

        if (monsterHpText != null)
            monsterHpText.gameObject.SetActive(visible);

        if (monsterBlockText != null)
            monsterBlockText.gameObject.SetActive(visible);

        if (monsterHpSlider != null)
            monsterHpSlider.gameObject.SetActive(visible);

        if (monsterIntentText != null)
            monsterIntentText.gameObject.SetActive(visible);

        // Buff 图标根也跟随显示/隐藏
        if (monsterBuffRoot != null)
            monsterBuffRoot.gameObject.SetActive(visible);
    }

    private void UpdateMonsterStatusPositions()
    {
        if (_rootCanvas == null || combatManager == null)
            return;

        var monster = combatManager.monster;
        bool hasMonster = monster != null && monster.IsAlive;

        SetMonsterStatusVisible(hasMonster);
        if (!hasMonster)
            return;

        if (monsterStatusUseWorldSpaceCanvas)
        {
            UpdateMonsterWorldUi(monster);
            return;
        }

        if (!monsterStatusFollowsWorld)
            return;

        if (monsterStatusRoot != null)
        {
            bool statusOk = PositionRectAtWorld(
                monsterStatusRoot,
                monster.transform.position + monsterStatusWorldOffset);

            monsterStatusRoot.gameObject.SetActive(statusOk);
        }

        if (monsterIntentText != null)
        {
            bool intentOk = PositionRectAtWorld(
                monsterIntentText.rectTransform,
                monster.transform.position + monsterIntentWorldOffset);

            monsterIntentText.gameObject.SetActive(intentOk);
        }
    }

    private Transform GetMonsterUiParent()
    {
        if (monsterStatusUseWorldSpaceCanvas)
            return EnsureMonsterWorldUiRoot();

        return _dynamicUiRoot != null ? _dynamicUiRoot : _rootCanvas != null ? _rootCanvas.transform : null;
    }

    private RectTransform EnsureMonsterWorldUiRoot()
    {
        var monster = combatManager != null ? combatManager.monster : null;
        if (monster == null)
            return null;

        if (_monsterWorldCanvas == null)
        {
            var go = new GameObject("MonsterWorldUiCanvas", typeof(RectTransform), typeof(Canvas));
            _monsterWorldUiRoot = go.GetComponent<RectTransform>();
            _monsterWorldCanvas = go.GetComponent<Canvas>();
            _monsterWorldCanvas.renderMode = RenderMode.WorldSpace;
            _monsterWorldCanvas.overrideSorting = true;
        }

        if (_monsterWorldUiRoot.parent != monster.transform)
            _monsterWorldUiRoot.SetParent(monster.transform, false);

        _monsterWorldCanvas.worldCamera = _worldCamera;
        _monsterWorldUiRoot.anchorMin = new Vector2(0.5f, 0.5f);
        _monsterWorldUiRoot.anchorMax = new Vector2(0.5f, 0.5f);
        _monsterWorldUiRoot.pivot = new Vector2(0.5f, 0.5f);
        _monsterWorldUiRoot.sizeDelta = new Vector2(420f, 220f);
        _monsterWorldUiRoot.localPosition = Vector3.zero;
        _monsterWorldUiRoot.localRotation = Quaternion.identity;
        _monsterWorldUiRoot.localScale = Vector3.one * Mathf.Max(0.0001f, monsterWorldUiScale);

        SyncMonsterWorldUiSorting(monster);
        return _monsterWorldUiRoot;
    }

    private void UpdateMonsterWorldUi(MonsterInstance monster)
    {
        var worldRoot = EnsureMonsterWorldUiRoot();
        if (worldRoot == null)
            return;

        float inverseScale = 1f / Mathf.Max(0.0001f, monsterWorldUiScale);

        if (monsterStatusRoot != null)
        {
            monsterStatusRoot.anchoredPosition = new Vector2(
                monsterStatusWorldOffset.x * inverseScale,
                monsterStatusWorldOffset.y * inverseScale);
        }

        if (monsterIntentText != null)
        {
            monsterIntentText.rectTransform.anchoredPosition = new Vector2(
                monsterIntentWorldOffset.x * inverseScale,
                monsterIntentWorldOffset.y * inverseScale);
        }

        SyncMonsterWorldUiSorting(monster);
    }

    private void SyncMonsterWorldUiSorting(MonsterInstance monster)
    {
        if (_monsterWorldCanvas == null || monster == null)
            return;

        var spriteRenderer = monster.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = monster.GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer == null)
            return;

        _monsterWorldCanvas.sortingLayerID = spriteRenderer.sortingLayerID;
        _monsterWorldCanvas.sortingOrder = spriteRenderer.sortingOrder + monsterWorldUiSortingOrderOffset;
    }

    private void EnsureSliderInRoot(ref Slider target, Slider template, RectTransform root, string objectName)
    {
        if (root == null)
            return;

        if (target == null && template != null)
            target = CreateSliderClone(template, objectName, root);
        if (target == null)
            return;

        var rect = target.transform as RectTransform;
        if (rect == null)
            return;

        rect.SetParent(root, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
        target.name = objectName;
    }

    private void EnsureTextInRoot(
        ref TextMeshProUGUI target,
        TextMeshProUGUI template,
        RectTransform root,
        string objectName,
        float fontSize)
    {
        if (root == null)
            return;

        if (target == null)
            target = CreateTextClone(template, objectName, root, Vector2.zero, fontSize, TextAlignmentOptions.Center);
        if (target == null)
            return;

        target.transform.SetParent(root, false);
        target.fontSize = fontSize;
        target.enableWordWrapping = true;
        target.alignment = TextAlignmentOptions.Center;
        target.name = objectName;
    }

    private void EnsureStandaloneText(
        ref TextMeshProUGUI target,
        TextMeshProUGUI template,
        Transform parent,
        string objectName,
        float fontSize)
    {
        if (parent == null)
            return;

        if (target == null)
            target = CreateTextClone(template, objectName, parent, Vector2.zero, fontSize, TextAlignmentOptions.Center);
        if (target == null)
            return;

        target.transform.SetParent(parent, false);
        target.fontSize = fontSize;
        target.enableWordWrapping = false;
        target.alignment = TextAlignmentOptions.Center;
        target.name = objectName;
    }

    private void EnsureStandaloneText(
        ref TextMeshProUGUI target,
        TextMeshProUGUI template,
        string objectName,
        float fontSize)
    {
        // Keep this legacy overload as a no-op so stale malformed source lines
        // cannot reparent monster intent text back into the overlay canvas.
    }

    private void ConfigureRootRect(RectTransform rect, Transform parent, Vector2 size)
    {
        if (rect == null)
            return;

        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private void ConfigureSliderRect(Slider slider, Vector2 anchoredPosition)
    {
        if (slider == null)
            return;

        var rect = slider.transform as RectTransform;
        if (rect == null)
            return;

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.localScale = Vector3.one;
    }

    private void ConfigureTextRect(TextMeshProUGUI text, Vector2 anchoredPosition, Vector2 size)
    {
        if (text == null)
            return;

        var rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private bool PositionRectAtWorld(RectTransform rect, Vector3 worldPosition)
    {
        if (rect == null || _rootCanvas == null || _worldCamera == null)
            return false;

        var canvasRect = _rootCanvas.transform as RectTransform;
        var screenPos3 = _worldCamera.WorldToScreenPoint(worldPosition);
        if (screenPos3.z <= 0f)
            return false;

        var screenPos = new Vector2(screenPos3.x, screenPos3.y);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, _uiCamera, out var localPoint))
        {
            rect.anchoredPosition = localPoint;
            return true;
        }

        return false;
    }

    // 以下方法为兼容性保留，已不再使用，可安全删除
    private string BuildBuffText(List<BuffInstance> buffs)
    {
        if (buffs == null || buffs.Count == 0)
            return "Buffs: None";

        var sb = new StringBuilder("Buffs: ");
        bool appended = false;
        foreach (var buff in buffs)
        {
            if (buff == null || buff.IsExpired || buff.BaseData == null)
                continue;

            if (appended)
                sb.Append(" | ");

            sb.Append(buff.BaseData.Name);
            sb.Append(" x");
            sb.Append(buff.StackCount);

            appended = true;
        }

        return appended ? sb.ToString() : "Buffs: None";
    }

    private void OnDestroy()
    {
        if (playerBuffRoot != null)
            Destroy(playerBuffRoot.gameObject);
        if (monsterBuffRoot != null)
            Destroy(monsterBuffRoot.gameObject);
    }
}
