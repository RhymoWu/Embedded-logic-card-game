using UnityEngine;
using TMPro;
using System.Collections;

public class IntentTextEffect : MonoBehaviour
{
    public float punchScale = 1.25f;
    public float duration = 0.15f;
    public Color flashColor = Color.yellow;

    private TextMeshProUGUI txt;
    private Vector3 originalScale;
    private Color originalColor;
    private Coroutine playingCoroutine;

    private void Awake()
    {
        txt = GetComponent<TextMeshProUGUI>();
        originalScale = transform.localScale;

        if (txt != null)
            originalColor = txt.color;
        else
            Debug.LogWarning($"[IntentTextEffect] {gameObject.name} 上没有 TextMeshProUGUI 组件。");
    }

    public void PlayEffect()
    {
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
            return;

        if (playingCoroutine != null)
            StopCoroutine(playingCoroutine);

        playingCoroutine = StartCoroutine(PlayRoutine());
    }

    private IEnumerator PlayRoutine()
    {
        float scaleUpTime = duration * 0.4f;
        float scaleDownTime = duration - scaleUpTime;

        if (txt != null)
            txt.color = flashColor;

        float t = 0f;
        while (t < scaleUpTime)
        {
            t += Time.deltaTime;
            float p = t / scaleUpTime;
            transform.localScale = Vector3.Lerp(originalScale, originalScale * punchScale, p);
            yield return null;
        }

        t = 0f;
        while (t < scaleDownTime)
        {
            t += Time.deltaTime;
            float p = t / scaleDownTime;
            transform.localScale = Vector3.Lerp(originalScale * punchScale, originalScale, p);
            yield return null;
        }

        transform.localScale = originalScale;

        if (txt != null)
            txt.color = originalColor;

        playingCoroutine = null;
    }

    private void OnDisable()
    {
        if (playingCoroutine != null)
        {
            StopCoroutine(playingCoroutine);
            playingCoroutine = null;
        }

        transform.localScale = originalScale;
        if (txt != null)
            txt.color = originalColor;
    }
}
