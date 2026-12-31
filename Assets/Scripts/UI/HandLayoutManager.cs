using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using CardGame.Data;

public class HandLayoutManager : MonoBehaviour
{
    [Header("卡牌Prefab")]
    [SerializeField] private CardUI cardPrefab;

    [Header("扇形参数")]
    [SerializeField] private float totalAngle = 30f;
    [SerializeField] private float arcRadius = 900f;
    [SerializeField] private float maxCardSpacingX = 130f;
    [SerializeField] private float handOffsetY = -30f;

    [Header("动效")]
    [SerializeField] private float dealDuration = 0.25f;
    [SerializeField] private float dealStagger = 0.06f;
    [SerializeField] private Vector2 dealStartPos = new Vector2(0, -300f);

    private List<CardUI> _cardUIs = new List<CardUI>();

    public System.Action<CardUI> OnPlayRequested;
    public System.Action<CardUI> OnCardClicked;

    public void RefreshHand(List<CardInstance> hand, int currentMp)
    {
        // 只增加卡牌，不销毁（销毁交给 RemoveCard / ClearHand）
        while (_cardUIs.Count < hand.Count)
        {
            var ui = Instantiate(cardPrefab, transform);
            ui.OnPlayRequested = (c) => OnPlayRequested?.Invoke(c);
            ui.OnCardClicked = (c) => OnCardClicked?.Invoke(c);
            _cardUIs.Add(ui);
        }

        // 更新数据和可打状态
        for (int i = 0; i < hand.Count; i++)
        {
            if (i < _cardUIs.Count)
            {
                bool canPlay = hand[i].CurrentCost <= currentMp;
                _cardUIs[i].Init(hand[i], canPlay);
            }
        }

        // 如果存在多余的卡牌（例如数据减少但尚未播放动画），暂时隐藏它们，避免影响布局
        for (int i = hand.Count; i < _cardUIs.Count; i++)
            _cardUIs[i].gameObject.SetActive(false);

        ApplyLayout(animate: true);
    }

    public void RemoveCard(CardUI cardUI, bool animate = true, Vector2? flyTarget = null)
    {
        if (!_cardUIs.Contains(cardUI)) return;

        _cardUIs.Remove(cardUI);

        if (animate)
        {
            RectTransform rect = cardUI.GetComponent<RectTransform>();
            Vector2 targetPos = flyTarget ?? rect.anchoredPosition + Vector2.up * 200f;
            rect.DOAnchorPos(targetPos, 0.25f).SetEase(Ease.InQuad);
            cardUI.transform.DOScale(0f, 0.2f).SetEase(Ease.InBack)
                .OnComplete(() => Destroy(cardUI.gameObject));
        }
        else
        {
            Destroy(cardUI.gameObject);
        }
    }

    public void DealOneCard(CardInstance card, int currentMp, float delay = 0f)
    {
        var ui = Instantiate(cardPrefab, transform);
        ui.OnPlayRequested = (c) => OnPlayRequested?.Invoke(c);
        ui.OnCardClicked = (c) => OnCardClicked?.Invoke(c);
        ui.Init(card, card.CurrentCost <= currentMp);
        _cardUIs.Add(ui);

        ui.SetPositionImmediate(dealStartPos, Quaternion.identity);
        ApplyLayout(animate: false);
        ui.MoveToHome(delay);
    }

    public void UpdateAffordability(int currentMp)
    {
        for (int i = 0; i < _cardUIs.Count; i++)
        {
            if (i < _cardUIs.Count && _cardUIs[i].CardInstance != null)
            {
                bool can = _cardUIs[i].CardInstance.CurrentCost <= currentMp;
                _cardUIs[i].SetCanPlay(can);
            }
        }
    }

    public void ClearHand(bool animate = true)
    {
        foreach (var ui in _cardUIs)
        {
            if (animate)
            {
                ui.transform.DOMove(ui.transform.position + Vector3.down * 400f, 0.3f)
                    .SetEase(Ease.InBack)
                    .OnComplete(() => Destroy(ui.gameObject));
            }
            else Destroy(ui.gameObject);
        }
        _cardUIs.Clear();
    }

    private void ApplyLayout(bool animate)
    {
        int count = _cardUIs.Count;
        if (count == 0) return;

        float spacingX = Mathf.Min(maxCardSpacingX, 600f / Mathf.Max(count, 1));
        float angleStep = count > 1 ? totalAngle / (count - 1) : 0f;
        float startAngle = count > 1 ? -totalAngle / 2f : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + angleStep * i;
            float rad = angle * Mathf.Deg2Rad;
            float xPos = Mathf.Sin(rad) * arcRadius;
            float yPos = (Mathf.Cos(rad) - 1f) * arcRadius * 0.15f + handOffsetY;

            var targetPos = new Vector2(xPos, yPos);
            var targetRot = Quaternion.Euler(0, 0, -angle);

            _cardUIs[i].SetHomeTransform(targetPos, targetRot, i);

            if (animate)
                _cardUIs[i].MoveToHome(delay: i * dealStagger);
            else
                _cardUIs[i].SetPositionImmediate(targetPos, targetRot);
        }
    }
}