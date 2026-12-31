using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class PauseMenuUI : MonoBehaviour
{
    private const string DefaultViewResourcePath = "Prefabs/UI/PauseMenuView";

    [Header("View")]
    [SerializeField] private PauseMenuView viewPrefab;
    [SerializeField] private PauseMenuView viewInstance;

    [Header("Pause Button Icon")]
    [SerializeField] private Sprite pauseButtonIconSprite;
    [SerializeField] private Color pauseButtonIconColor = Color.white;
    [SerializeField] private Vector2 pauseButtonSize = new Vector2(72f, 72f);
    [SerializeField] private bool hidePauseButtonLabelWhenIconSet = true;

    private CombatManager combatManager;
    private Func<bool> canPause;
    private Action onQuitRequested;

    private Canvas rootCanvas;
    private CanvasGroup pauseGroup;
    private RectTransform pausePanel;
    private Button pauseButton;
    private Button continueButton;
    private Button quitButton;
    private bool isInitialized;
    private bool hasBoundViewEvents;

    public bool IsOpen => pauseGroup != null && pauseGroup.blocksRaycasts;

    private void Awake()
    {
        viewInstance ??= GetComponentInChildren<PauseMenuView>(true);
    }

    public void Initialize(CombatManager manager, Func<bool> canPauseFunc, Action quitCallback)
    {
        combatManager = manager;
        canPause = canPauseFunc;
        onQuitRequested = quitCallback;
        EnsureUi();
        HideImmediate();
        isInitialized = true;
    }

    private void Update()
    {
        if (!isInitialized)
            return;

        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (IsOpen)
            ResumeGame();
        else if (canPause == null || canPause())
            OpenPauseMenu();
    }

    public void OpenPauseMenu()
    {
        if (combatManager == null || IsOpen)
            return;

        if (canPause != null && !canPause())
            return;

        combatManager.SetPaused(true);
        SetVisible(true);
    }

    public void ResumeGame()
    {
        combatManager?.SetPaused(false);
        SetVisible(false);
    }

    public void ForceClose()
    {
        combatManager?.SetPaused(false);
        HideImmediate();
    }

    private void EnsureUi()
    {
        EnsureEventSystem();

        if (viewInstance == null)
        {
            var prefab = ResolveViewPrefab();
            if (prefab == null)
            {
                Debug.LogError($"Missing pause menu view prefab at Resources/{DefaultViewResourcePath} and no serialized reference was assigned.", this);
                return;
            }

            viewInstance = Instantiate(prefab, transform);
            viewInstance.name = prefab.name;
        }

        BindView();
    }

    private PauseMenuView ResolveViewPrefab()
    {
        if (viewPrefab != null)
            return viewPrefab;

        viewPrefab = Resources.Load<PauseMenuView>(DefaultViewResourcePath);
        return viewPrefab;
    }

    private void BindView()
    {
        if (viewInstance == null)
            return;

        rootCanvas = viewInstance.RootCanvas;
        pauseGroup = viewInstance.OverlayGroup;
        pausePanel = viewInstance.Panel;
        pauseButton = viewInstance.PauseButton;
        continueButton = viewInstance.ContinueButton;
        quitButton = viewInstance.QuitButton;

        if (rootCanvas != null)
            rootCanvas.sortingOrder = 300;

        ApplyPauseButtonIcon();

        if (hasBoundViewEvents)
            return;

        pauseButton?.onClick.AddListener(OpenPauseMenu);
        continueButton?.onClick.AddListener(ResumeGame);
        quitButton?.onClick.AddListener(HandleQuitRequested);
        hasBoundViewEvents = true;
    }

    private void ApplyPauseButtonIcon()
    {
        if (pauseButton == null || pauseButtonIconSprite == null)
            return;

        var image = pauseButton.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = pauseButtonIconSprite;
            image.color = pauseButtonIconColor;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
        }

        var rect = pauseButton.transform as RectTransform;
        if (rect != null)
            rect.sizeDelta = pauseButtonSize;

        if (!hidePauseButtonLabelWhenIconSet)
            return;

        var tmpLabel = pauseButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmpLabel != null)
            tmpLabel.gameObject.SetActive(false);
    }

    private void HandleQuitRequested()
    {
        ForceClose();
        onQuitRequested?.Invoke();
    }

    private void HideImmediate()
    {
        KillVisibilityTweens();

        if (pauseGroup == null)
            return;

        pauseGroup.alpha = 0f;
        pauseGroup.interactable = false;
        pauseGroup.blocksRaycasts = false;

        if (pausePanel != null)
        {
            pausePanel.anchoredPosition = new Vector2(0f, -20f);
            pausePanel.localScale = Vector3.one * 0.92f;
        }
    }

    private void SetVisible(bool visible)
    {
        if (pauseGroup == null)
            return;

        KillVisibilityTweens();

        if (visible)
        {
            pauseGroup.interactable = true;
            pauseGroup.blocksRaycasts = true;
            pauseGroup.alpha = 0f;

            if (pausePanel != null)
            {
                pausePanel.anchoredPosition = new Vector2(0f, -20f);
                pausePanel.localScale = Vector3.one * 0.92f;
            }

            pauseGroup.DOFade(1f, 0.16f)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true);

            if (pausePanel != null)
            {
                pausePanel.DOAnchorPos(Vector2.zero, 0.22f)
                    .SetEase(Ease.OutCubic)
                    .SetUpdate(true);
                pausePanel.DOScale(1f, 0.22f)
                    .SetEase(Ease.OutBack)
                    .SetUpdate(true);
            }

            return;
        }

        pauseGroup.DOFade(0f, 0.14f)
            .SetEase(Ease.InQuad)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                pauseGroup.interactable = false;
                pauseGroup.blocksRaycasts = false;
            });

        if (pausePanel != null)
        {
            pausePanel.DOAnchorPos(new Vector2(0f, -14f), 0.14f)
                .SetEase(Ease.InCubic)
                .SetUpdate(true);
            pausePanel.DOScale(0.94f, 0.14f)
                .SetEase(Ease.InBack)
                .SetUpdate(true);
        }
    }

    private void KillVisibilityTweens()
    {
        if (pauseGroup != null)
            pauseGroup.DOKill();

        if (pausePanel != null)
            pausePanel.DOKill();
    }

    private static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
            return;

        var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(eventSystemObject);
    }

    private void OnDestroy()
    {
        KillVisibilityTweens();
    }
}
