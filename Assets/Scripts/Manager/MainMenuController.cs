using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    private const string DefaultViewResourcePath = "Prefabs/UI/MainMenuView";
    private const string DefaultBackgroundResourcePath = "Sprites/background1";
    private const string TitleLabel = "内嵌逻辑";
    private const string SubtitleLabel = "这是一个肉鸽卡牌游戏，你可以把卡牌变成buff塞入其他卡牌中，进行构筑。";
    private const string StartLabel = "开始游戏";
    private const string QuitLabel = "退出游戏";

    [Header("View")]
    [SerializeField] private MainMenuView viewPrefab;
    [SerializeField] private MainMenuView viewInstance;

    [Header("Background")]
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private bool autoCreateBackgroundImage = true;

    private bool hasBoundViewEvents;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapMainMenu()
    {
        if (SceneManager.GetActiveScene().name != GameSceneRoutes.MainMenuSceneName)
            return;

        if (FindObjectOfType<MainMenuController>() != null)
            return;

        var host = new GameObject("//MainMenu");
        host.AddComponent<MainMenuController>();
    }

    private void Awake()
    {
        EnsureEventSystem();
        viewInstance ??= GetComponentInChildren<MainMenuView>(true);
        BuildMenuUi();
    }

    private void BuildMenuUi()
    {
        EnsureView();
        if (viewInstance == null)
            return;

        viewInstance.EnsureReferences();
        EnsureBackgroundImage();
        ApplyBackground();
        BindView();
        ApplyTexts();
        PlayIntro(viewInstance.TitleText.rectTransform, viewInstance.TitleText.gameObject, 0f, 36f);
        PlayIntro(viewInstance.SubtitleText.rectTransform, viewInstance.SubtitleText.gameObject, 0.08f, 22f);
        PlayIntro((RectTransform)viewInstance.StartButton.transform, viewInstance.StartButton.gameObject, 0.16f, 18f);
        PlayIntro((RectTransform)viewInstance.QuitButton.transform, viewInstance.QuitButton.gameObject, 0.24f, 18f);

        if (viewInstance.GlowPanel != null)
        {
            viewInstance.GlowPanel.DOKill();
            viewInstance.GlowPanel.localScale = new Vector3(1.06f, 1.06f, 1f);
            viewInstance.GlowPanel.DOScale(1.12f, 4.4f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        if (viewInstance.GlowImage != null)
        {
            viewInstance.GlowImage.DOKill();
            viewInstance.GlowImage.DOFade(0.64f, 3.8f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }
    }

    private void EnsureView()
    {
        if (viewInstance != null)
            return;

        var prefab = ResolveViewPrefab();
        if (prefab == null)
        {
            Debug.LogError($"Missing main menu view prefab at Resources/{DefaultViewResourcePath} and no serialized reference was assigned.", this);
            return;
        }

        viewInstance = Instantiate(prefab, transform);
        viewInstance.name = prefab.name;
    }

    private MainMenuView ResolveViewPrefab()
    {
        if (viewPrefab != null)
            return viewPrefab;

        viewPrefab = Resources.Load<MainMenuView>(DefaultViewResourcePath);
        return viewPrefab;
    }

    private void EnsureBackgroundImage()
    {
        if (viewInstance == null || viewInstance.RootCanvas == null || viewInstance.BackgroundImage != null || !autoCreateBackgroundImage)
            return;

        var go = new GameObject("Background", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(viewInstance.RootCanvas.transform, false);

        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = false;

        ConfigureFullscreenRect(image.rectTransform);
        image.transform.SetAsFirstSibling();
        viewInstance.SetBackgroundImage(image);
    }

    private void ApplyBackground()
    {
        if (viewInstance?.BackgroundImage == null)
            return;

        var image = viewInstance.BackgroundImage;
        ConfigureFullscreenRect(image.rectTransform);
        image.transform.SetAsFirstSibling();

        Sprite sprite = backgroundSprite != null
            ? backgroundSprite
            : Resources.Load<Sprite>(DefaultBackgroundResourcePath);

        image.sprite = sprite;
        bool hasSprite = sprite != null;
        image.enabled = hasSprite;
        image.color = hasSprite ? Color.white : Color.clear;
    }

    private static void ConfigureFullscreenRect(RectTransform rect)
    {
        if (rect == null)
            return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private void BindView()
    {
        if (viewInstance?.RootCanvas != null)
            viewInstance.RootCanvas.sortingOrder = 10;

        if (hasBoundViewEvents)
            return;

        viewInstance?.StartButton.onClick.AddListener(GameSceneRoutes.LoadBattleScene);
        viewInstance?.QuitButton.onClick.AddListener(QuitGame);
        hasBoundViewEvents = true;
    }

    private void ApplyTexts()
    {
        if (viewInstance == null)
            return;

        viewInstance.TitleText.text = TitleLabel;
        viewInstance.SubtitleText.text = SubtitleLabel;
        viewInstance.StartLabel.text = StartLabel;
        viewInstance.QuitLabel.text = QuitLabel;
    }

    private void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private static void PlayIntro(RectTransform rect, GameObject target, float delay, float startOffsetY)
    {
        if (rect == null || target == null)
            return;

        rect.DOKill();

        var group = target.GetComponent<CanvasGroup>();
        if (group == null)
            group = target.AddComponent<CanvasGroup>();

        group.DOKill();

        Vector2 finalPosition = rect.anchoredPosition;
        rect.anchoredPosition = finalPosition + new Vector2(0f, -startOffsetY);
        rect.localScale = Vector3.one * 0.96f;
        group.alpha = 0f;

        group.DOFade(1f, 0.32f).SetEase(Ease.OutQuad).SetDelay(delay);
        rect.DOAnchorPos(finalPosition, 0.42f).SetEase(Ease.OutCubic).SetDelay(delay);
        rect.DOScale(1f, 0.42f).SetEase(Ease.OutBack).SetDelay(delay);
    }

    private static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
            return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private void OnDestroy()
    {
        if (viewInstance?.GlowPanel != null)
            viewInstance.GlowPanel.DOKill();

        if (viewInstance?.GlowImage != null)
            viewInstance.GlowImage.DOKill();
    }
}
