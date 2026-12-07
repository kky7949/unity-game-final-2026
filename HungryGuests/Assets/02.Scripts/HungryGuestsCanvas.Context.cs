using UnityEngine;
using UnityEngine.UI;

public sealed partial class HungryGuestsCanvas
{
    private static readonly Vector2 BottomCenter = new Vector2(.5f, 0f);
    private static readonly Color ContextInk = new Color32(24, 39, 36, 244);
    private static readonly Color ContextPaper = new Color32(249, 235, 205, 255);
    private const float FooterOffset = 16f;
    private const float ActionHeight = 38f;
    private const float ServiceHintSeconds = 20f;

    private RectTransform contextAction;

    private void SetUpContextHud()
    {
        foreach (var label in kitchenLabels ?? new Text[0])
            HideWorldLabel(label);
        HideWorldLabel(shelfLabel);
        foreach (var label in extraShelfLabels ?? new Text[0])
            HideWorldLabel(label);

        // 대상 위치에는 표식만 남기고 안내 문구와 조리 게이지는 화면 아래로 옮긴다.
        var glow = hintGlow.rectTransform;
        glow.SetParent(hud, false);
        glow.anchorMin = glow.anchorMax = glow.pivot = new Vector2(.5f, .5f);
        glow.sizeDelta = new Vector2(24f, 20f);
        hintGlow.gameObject.SetActive(false);

        var key = (RectTransform)hintKey.transform.parent;
        PlaceContextItem(key, 4f, 3f, 50f, 32f);
        FitContextText(hintKey, 14, TextAnchor.MiddleCenter, 0f);
        if (cookingOutline != null)
            cookingOutline.rectTransform.sizeDelta = key.sizeDelta + Vector2.one * 6f;
        contextAction = (RectTransform)hintVerb.transform.parent;
        contextAction.GetComponent<Image>().color = ContextInk;
        FitContextText(hintVerb, 15, TextAnchor.MiddleCenter, 10f);
        hintPanel.gameObject.SetActive(false);

        var tail = thoughtPanel.Find("Speech Tail");
        if (tail != null)
            tail.gameObject.SetActive(false);
        thoughtPanel.GetComponent<Image>().color = ContextInk;
        thoughtLabel.color = ContextPaper;
        FitContextText(thoughtLabel, 15, TextAnchor.MiddleCenter, 13f);
        FitContextText(notice, 14, TextAnchor.MiddleCenter, 13f);
        thoughtPanel.gameObject.SetActive(false);
        noticePanel.SetActive(false);
    }

    private static void HideWorldLabel(Text label)
    {
        if (label != null)
            label.transform.parent.gameObject.SetActive(false);
    }

    private void RefreshContextHud()
    {
        bool arranging = game.FurniturePlacementActive;
        Vector3 target = Vector3.zero;
        string verb = null;
        float progress = game.CookingProgress;
        var round = game.Round;
        // 개점 초반이 지나면 평소 안내를 숨기고 조리 진행 상황이 있을 때만 표시한다.
        bool showInstruction = round.State != RestaurantRoundState.Playing || round.OpenSeconds < ServiceHintSeconds;
        bool showHint = !arranging && (showInstruction || progress > 0f) && game.TryInteractionHint(out target, out verb);
        hintPanel.gameObject.SetActive(showHint);
        if (showHint)
        {
            hintKey.text = HungryGuestsSettings.KeyName(RestaurantAction.Interact);
            hintVerb.text = game.InteractionCaption(verb);
            float width = Mathf.Clamp(hintVerb.preferredWidth + 24f, 70f, 420f);
            PlaceContextItem(contextAction, 59f, 3f, width, 32f);
            SetBottomPosition(hintPanel, FooterOffset, width + 63f, ActionHeight);
        }
        bool showGlow = showHint && showInstruction && PositionOver(hintGlow.rectTransform, target, Vector2.zero);
        hintGlow.gameObject.SetActive(showGlow);
        if (showGlow)
            hintGlow.color = new Color(1f, .95f, .78f, .45f + .15f * Mathf.PingPong(Time.unscaledTime * 2f, 1f));

        if (cookingOutline != null)
        {
            cookingOutline.gameObject.SetActive(showHint && progress > 0f);
            cookingOutline.SetProgress(progress);
        }

        // 같은 자리에는 가구 편집 상태, 게임 알림, 플레이어의 생각 순서로 한 줄만 표시한다.
        string furniture = game.FurnitureStatus;
        bool showGameplayMessage = string.IsNullOrEmpty(furniture) && !arranging;
        string message = showGameplayMessage ? game.HudNotice() : null;
        string thought = showGameplayMessage && string.IsNullOrEmpty(message) ? game.PlayerThought() : furniture;
        float offset = FooterOffset + (showHint ? ActionHeight + 5f : 0f);
        ShowContextLine((RectTransform)noticePanel.transform, notice, message, offset);
        ShowContextLine(thoughtPanel, thoughtLabel, thought, offset);
    }

    private static void ShowContextLine(RectTransform panel, Text label, string content, float offset)
    {
        bool visible = !string.IsNullOrEmpty(content);
        panel.gameObject.SetActive(visible);
        if (!visible)
            return;
        label.text = content;
        float width = Mathf.Clamp(label.preferredWidth + 26f, 120f, 600f);
        // 폭을 먼저 적용해야 줄바꿈을 반영한 높이를 구할 수 있다.
        panel.sizeDelta = new Vector2(width, 34f);
        float height = Mathf.Max(34f, Mathf.Ceil(label.preferredHeight) + 12f);
        SetBottomPosition(panel, offset, width, height);
    }

    private static void PlaceContextItem(RectTransform item, float left, float top, float width, float height)
    {
        item.anchorMin = item.anchorMax = item.pivot = Vector2.up;
        item.anchoredPosition = new Vector2(left, -top);
        item.sizeDelta = new Vector2(width, height);
    }

    private static void FitContextText(Text label, int size, TextAnchor alignment, float inset)
    {
        var rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, 0f);
        rect.offsetMax = new Vector2(-inset, 0f);
        label.fontSize = size;
        label.alignment = alignment;
        label.raycastTarget = false;
    }

    private static void SetBottomPosition(RectTransform rect, float offset, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = BottomCenter;
        rect.anchoredPosition = new Vector2(0f, offset);
        rect.sizeDelta = new Vector2(width, height);
    }
}
