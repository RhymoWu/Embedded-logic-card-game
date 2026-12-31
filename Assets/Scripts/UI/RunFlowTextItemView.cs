using TMPro;
using UnityEngine;

public class RunFlowTextItemView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI labelText;
    [SerializeField] private CanvasGroup canvasGroup;

    public RectTransform RectTransform => (RectTransform)transform;
    public CanvasGroup CanvasGroup => canvasGroup;

    public void SetText(string value)
    {
        if (labelText != null)
            labelText.text = value;
    }

    private void Reset()
    {
        canvasGroup ??= GetComponent<CanvasGroup>();
    }

    private void OnValidate()
    {
        canvasGroup ??= GetComponent<CanvasGroup>();
    }
}
