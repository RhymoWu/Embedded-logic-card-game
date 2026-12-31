using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuView : MonoBehaviour
{
    [SerializeField] private Canvas rootCanvas;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private RectTransform glowPanel;
    [SerializeField] private Image glowImage;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private Button startButton;
    [SerializeField] private TextMeshProUGUI startLabel;
    [SerializeField] private Button quitButton;
    [SerializeField] private TextMeshProUGUI quitLabel;

    public Canvas RootCanvas => rootCanvas;
    public Image BackgroundImage => backgroundImage;
    public RectTransform GlowPanel => glowPanel;
    public Image GlowImage => glowImage;
    public TextMeshProUGUI TitleText => titleText;
    public TextMeshProUGUI SubtitleText => subtitleText;
    public Button StartButton => startButton;
    public TextMeshProUGUI StartLabel => startLabel;
    public Button QuitButton => quitButton;
    public TextMeshProUGUI QuitLabel => quitLabel;

    public void SetBackgroundImage(Image image)
    {
        backgroundImage = image;
    }

    public void EnsureReferences()
    {
        rootCanvas ??= GetComponent<Canvas>();

        if (backgroundImage == null)
        {
            var backgroundTransform = transform.Find("Background");
            if (backgroundTransform != null)
                backgroundImage = backgroundTransform.GetComponent<Image>();
        }
    }

    private void Reset()
    {
        EnsureReferences();
    }

    private void OnValidate()
    {
        EnsureReferences();
    }
}
