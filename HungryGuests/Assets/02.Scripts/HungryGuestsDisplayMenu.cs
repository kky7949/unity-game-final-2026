using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DisplayChoice = HungryGuestsDisplaySettings.Choice;

internal sealed class HungryGuestsDisplayMenu : MonoBehaviour
{
    private static readonly Color Paper = new Color32(249, 235, 205, 255);
    private static readonly Color Ink = new Color32(27, 43, 40, 255);
    private static readonly Color Moss = new Color32(68, 96, 83, 255);
    private static readonly Color Brass = new Color32(151, 102, 61, 255);

    private GameObject settingsPanel;
    private GameObject options;
    private GameObject confirmation;
    private Button entry;
    private Button mode;
    private Button apply;
    private Button revert;
    private Button previousSize;
    private Button nextSize;
    private Text modeLabel;
    private Text sizeLabel;
    private Text currentLabel;
    private Text countdown;
    private bool fullscreen;
    private DisplayChoice[] sizes;
    private int sizeIndex;
    private DisplayChoice beforePreview;
    private DisplayChoice previewChoice;
    private DisplayChoice lastShown;
    private float confirmUntil;
    private const float PreviewSeconds = 12f;

    internal static HungryGuestsDisplayMenu Attach(GameObject settings, Font font)
    {
        var panel = settings.transform.Find("Panel") as RectTransform;
        if (panel == null)
            return null;
        var view = new GameObject("Display Settings", typeof(RectTransform));
        view.SetActive(false);
        var rect = (RectTransform)view.transform;
        rect.SetParent(settings.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(440f, 274f);
        view.AddComponent<Image>().color = Ink;
        var menu = view.AddComponent<HungryGuestsDisplayMenu>();
        menu.settingsPanel = panel.gameObject;
        menu.Build(rect, font);

        menu.entry = MakeButton(panel, "Display", "화면", 0f, 22f, 94f, 31f, font, Moss, menu.Open);
        var entryRect = (RectTransform)menu.entry.transform;
        entryRect.anchorMin = entryRect.anchorMax = entryRect.pivot = Vector2.one;
        entryRect.anchoredPosition = new Vector2(-32f, -22f);
        return menu;
    }

    internal bool IsOpen { get { return gameObject.activeSelf; } }

    internal void Back()
    {
        if (confirmUntil > 0f)
        {
            Revert();
            return;
        }
        Close();
        Focus(entry);
    }

    internal void Close()
    {
        gameObject.SetActive(false);
        settingsPanel.SetActive(true);
    }

    private void Open()
    {
        var saved = HungryGuestsDisplaySettings.Load();
        fullscreen = saved.Fullscreen;
        SetSizes(saved.Width, saved.Height);
        settingsPanel.SetActive(false);
        gameObject.SetActive(true);
        Refresh();
        Focus(mode);
    }

    private void ChangeMode()
    {
        fullscreen = !fullscreen;
        var previous = sizes[sizeIndex];
        SetSizes(previous.Width, previous.Height);
        Refresh();
    }

    private void SetSizes(int width, int height)
    {
        sizes = HungryGuestsDisplaySettings.Choices(fullscreen);
        sizeIndex = HungryGuestsDisplaySettings.Find(sizes, width, height);
    }

    private void MoveSize(int direction)
    {
        sizeIndex = (sizeIndex + direction + sizes.Length) % sizes.Length;
        Refresh();
    }

    private void Refresh()
    {
        modeLabel.text = fullscreen ? "전체 화면" : "창 모드";
        sizeLabel.text = sizeIndex == 0 ? "자동  ·  " + HungryGuestsDisplaySettings.Automatic(fullscreen).Label :
            sizes[sizeIndex].Label;
        ShowCurrentSize();
        previousSize.interactable = nextSize.interactable = sizes.Length > 1;
    }

    private void Preview()
    {
        beforePreview = HungryGuestsDisplaySettings.Current();
        previewChoice = sizes[sizeIndex];
        // 영업 중 설정은 게임 시간이 멈추므로 실제 시간으로 확인 기한을 잰다.
        confirmUntil = Time.realtimeSinceStartup + PreviewSeconds;
        options.SetActive(false);
        confirmation.SetActive(true);
        Focus(revert);
        HungryGuestsDisplaySettings.Apply(previewChoice);
    }

    private void Update()
    {
        if (confirmUntil <= 0f)
            return;
        float remaining = confirmUntil - Time.realtimeSinceStartup;
        if (remaining <= 0f)
            Revert();
        else
            countdown.text = Mathf.CeilToInt(remaining) + "초 뒤 이전 화면으로 돌아갑니다.";
    }

    private void Keep()
    {
        HungryGuestsDisplaySettings.Save(previewChoice);
        FinishPreview();
    }

    private void Revert()
    {
        HungryGuestsDisplaySettings.Restore(beforePreview);
        FinishPreview();
    }

    private void FinishPreview()
    {
        confirmUntil = 0f;
        confirmation.SetActive(false);
        options.SetActive(true);
        Refresh();
        Focus(apply);
    }

    private void LateUpdate()
    {
        // Unity는 프레임이 끝난 뒤 해상도를 바꾼다.
        if (confirmUntil <= 0f)
            ShowCurrentSize();
    }

    private void ShowCurrentSize()
    {
        var actual = HungryGuestsDisplaySettings.Current();
        if (lastShown.Width == actual.Width && lastShown.Height == actual.Height && lastShown.Fullscreen == actual.Fullscreen)
            return;
        lastShown = actual;
        currentLabel.text = "현재   " + actual.Label + (actual.Fullscreen ? "  전체 화면" : "  창 모드");
    }

    private void OnDisable()
    {
        if (confirmUntil > 0f)
        {
            // 확인 전에 설정 창이나 씬을 닫으면 미리 보기를 취소하고 이전 화면을 복원한다.
            confirmUntil = 0f;
            HungryGuestsDisplaySettings.Restore(beforePreview);
            confirmation.SetActive(false);
            options.SetActive(true);
        }
    }

    private void Build(RectTransform rect, Font font)
    {
        var choices = Row(rect, "Options", 0, 0, 440, 274);
        options = choices.gameObject;
        MakeLabel(choices, "Heading", "화면", 28, 19, 384, 31, font, 22, TextAnchor.MiddleLeft);
        MakeLabel(choices, "Mode Heading", "화면 모드", 28, 66, 125, 34, font, 16, TextAnchor.MiddleLeft);
        mode = MakeButton(choices, "Mode", "", 152, 66, 258, 34, font, Moss, ChangeMode);
        modeLabel = mode.GetComponentInChildren<Text>();
        MakeLabel(choices, "Size Heading", "해상도", 28, 112, 125, 34, font, 16, TextAnchor.MiddleLeft);
        previousSize = MakeButton(choices, "Previous Size", "‹", 152, 112, 36, 34, font, Moss, () => MoveSize(-1));
        sizeLabel = MakeLabel(choices, "Size", "", 192, 112, 178, 34, font, 16, TextAnchor.MiddleCenter);
        nextSize = MakeButton(choices, "Next Size", "›", 374, 112, 36, 34, font, Moss, () => MoveSize(1));
        currentLabel = MakeLabel(choices, "Current Size", "", 28, 161, 384, 28, font, 14, TextAnchor.MiddleLeft);
        MakeButton(choices, "Back", "돌아가기", 28, 210, 118, 37, font, Moss, Back);
        apply = MakeButton(choices, "Apply", "적용", 292, 210, 118, 37, font, Brass, Preview);
        apply.interactable = !Application.isEditor;
        if (Application.isEditor)
            MakeLabel(choices, "Editor Note", "해상도 적용은 실행 파일에서 가능합니다.", 149, 212, 141, 45,
                font, 12, TextAnchor.UpperLeft);

        var prompt = Row(rect, "Confirm Resolution", 0, 0, 440, 274);
        confirmation = prompt.gameObject;
        MakeLabel(prompt, "Heading", "변경한 화면을 유지할까요?", 28, 66, 384, 38, font, 22, TextAnchor.MiddleCenter);
        countdown = MakeLabel(prompt, "Countdown", "", 28, 120, 384, 31, font, 15, TextAnchor.MiddleCenter);
        revert = MakeButton(prompt, "Revert", "되돌리기", 59, 178, 150, 41, font, Moss, Revert);
        MakeButton(prompt, "Keep", "유지", 231, 178, 150, 41, font, Brass, Keep);
        confirmation.SetActive(false);
    }

    private static void Focus(Button button)
    {
        if (EventSystem.current != null && button.gameObject.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private static RectTransform Row(RectTransform parent, string name, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static Text MakeLabel(RectTransform parent, string name, string caption, float x, float y, float width,
        float height, Font font, int size, TextAnchor alignment)
    {
        var label = Row(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
        label.font = font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.color = Paper;
        label.text = caption;
        label.fontSize = size;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    private static Button MakeButton(RectTransform parent, string name, string caption, float x, float y, float width,
        float height, Font font, Color color, UnityAction action)
    {
        var rect = Row(parent, name, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        MakeLabel(rect, "Label", caption, 0, 0, width, height, font, 16, TextAnchor.MiddleCenter);
        return button;
    }
}
