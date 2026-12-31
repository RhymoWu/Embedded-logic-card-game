using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BackgroundFloat : MonoBehaviour
{
    [Header("Idle Motion")]
    [SerializeField] private bool enableMoveFloat = true;
    [SerializeField] private bool enableScalePulse = true;
    [SerializeField] private bool enableAlphaPulse = true;
    [SerializeField] private float moveAmplitude = 10f;
    [SerializeField] private float moveSpeed = 0.5f;
    [SerializeField] private float scaleAmplitude = 0.02f;
    [SerializeField] private float scaleSpeed = 1.0f;
    [SerializeField] private float minAlpha = 0.2f;
    [SerializeField] private float maxAlpha = 0.5f;
    [SerializeField] private float alphaSpeed = 0.8f;

    [Header("Hit Twitch")]
    [SerializeField] private float hitTwitchDuration = 0.12f;
    [SerializeField] private float hitTwitchAmplitude = 0.18f;
    [SerializeField] private int hitTwitchVibrato = 3;
    [SerializeField] private Vector3 hitTwitchAxis = new Vector3(1f, 0.35f, 0f);

    private Image img;
    private Vector3 startPos;
    private Vector3 startScale;
    private Vector3 hitOffset;
    private Coroutine hitTwitchRoutine;

    private void Start()
    {
        startPos = transform.localPosition;
        startScale = transform.localScale;
        img = GetComponent<Image>();
    }

    private void Update()
    {
        float moveY = enableMoveFloat
            ? Mathf.Sin(Time.time * moveSpeed) * moveAmplitude
            : 0f;
        float scaleOffset = enableScalePulse
            ? Mathf.Sin(Time.time * scaleSpeed) * scaleAmplitude
            : 0f;

        transform.localPosition = startPos + new Vector3(0f, moveY, 0f) + hitOffset;
        transform.localScale = startScale * (1f + scaleOffset);

        float alpha = enableAlphaPulse
            ? Mathf.Lerp(minAlpha, maxAlpha, (Mathf.Sin(Time.time * alphaSpeed) + 1f) / 2f)
            : 1f;
        if (img != null)
        {
            Color c = img.color;
            c.a = alpha;
            img.color = c;
        }
    }

    public void TriggerHitTwitch()
    {
        if (!isActiveAndEnabled)
            return;

        if (hitTwitchRoutine != null)
            StopCoroutine(hitTwitchRoutine);

        hitTwitchRoutine = StartCoroutine(HitTwitchRoutine());
    }

    private IEnumerator HitTwitchRoutine()
    {
        float duration = Mathf.Max(0.01f, hitTwitchDuration);
        int vibrato = Mathf.Max(1, hitTwitchVibrato);
        Vector3 axis = hitTwitchAxis.sqrMagnitude > 0f
            ? hitTwitchAxis.normalized
            : Vector3.right;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float damping = 1f - progress;
            float oscillation = Mathf.Sin(progress * vibrato * Mathf.PI * 2f);
            hitOffset = axis * (oscillation * hitTwitchAmplitude * damping);
            yield return null;
        }

        hitOffset = Vector3.zero;
        hitTwitchRoutine = null;
    }
}
