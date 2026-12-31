using UnityEngine;
using UnityEngine.UI;

public class PauseMenuView : MonoBehaviour
{
    [SerializeField] private Canvas rootCanvas;
    [SerializeField] private CanvasGroup overlayGroup;
    [SerializeField] private RectTransform panel;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button quitButton;

    public Canvas RootCanvas => rootCanvas;
    public CanvasGroup OverlayGroup => overlayGroup;
    public RectTransform Panel => panel;
    public Button PauseButton => pauseButton;
    public Button ContinueButton => continueButton;
    public Button QuitButton => quitButton;

    private void Reset()
    {
        rootCanvas ??= GetComponent<Canvas>();
    }

    private void OnValidate()
    {
        rootCanvas ??= GetComponent<Canvas>();
    }
}
