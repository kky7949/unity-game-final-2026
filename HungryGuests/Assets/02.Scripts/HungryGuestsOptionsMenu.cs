using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class HungryGuestsOptionsMenu : MonoBehaviour
{
    public GameObject titlePanel;
    public GameObject controlsPanel;
    public GameObject settingsPanel;
    public Text controlsText;
    public Slider volumeSlider;
    public Text volumeText;
    public Slider musicVolumeSlider;
    public Text musicVolumeText;
    public Text interactionHintsValue;
    public Text bindingStatus;
    public Text[] keyLabels;

    private int waitingForKey = -1;
    private HungryGuestsDisplayMenu displayMenu;
    private static readonly KeyCode[] Keys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
    public bool IsOpen { get { return controlsPanel.activeSelf || settingsPanel.activeSelf; } }

    internal void SetUpDisplayMenu()
    {
        displayMenu = HungryGuestsDisplayMenu.Attach(settingsPanel, volumeText.font);
    }

    private void Awake()
    {
        volumeSlider.value = HungryGuestsSettings.EffectsVolume;
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.value = HungryGuestsSettings.MusicVolume;
            musicVolumeSlider.onValueChanged.AddListener(ChangeMusicVolume);
        }
        UpdateLabels();
        volumeSlider.onValueChanged.AddListener(ChangeEffectsVolume);
    }

    private void ChangeEffectsVolume(float value)
    {
        HungryGuestsSettings.SetEffectsVolume(value);
        volumeText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void ChangeMusicVolume(float value)
    {
        HungryGuestsSettings.SetMusicVolume(value);
        musicVolumeText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    public void OpenControls() { Open(false); }
    public void OpenSettings() { Open(true); }

    public void ToggleInteractionHints()
    {
        HungryGuestsSettings.SetInteractionHints(!HungryGuestsSettings.ShowInteractionHints);
        UpdateLabels();
    }

    private void Open(bool settings)
    {
        titlePanel.SetActive(false);
        controlsPanel.SetActive(!settings);
        settingsPanel.SetActive(settings);
        UpdateLabels();
    }

    public void Back()
    {
        if (displayMenu != null && displayMenu.IsOpen)
            displayMenu.Close();
        waitingForKey = -1;
        bindingStatus.text = "";
        controlsPanel.SetActive(false);
        settingsPanel.SetActive(false);
        titlePanel.SetActive(true);
    }

    public void ChooseBinding(int index)
    {
        waitingForKey = index;
        bindingStatus.text = "새 키를 누르세요  ·  Esc 취소";
        UpdateLabels();
    }

    public void ResetBindings()
    {
        waitingForKey = -1;
        HungryGuestsSettings.ResetKeys();
        bindingStatus.text = "기본 조작으로 복원했어요.";
        UpdateLabels();
    }

    internal void HandleKeyboard()
    {
        bool escapePressed = Input.GetKeyDown(KeyCode.Escape);
        // 화면 메뉴의 방향키가 뒤에 열려 있던 키 설정에 등록되지 않게 한다.
        if (displayMenu != null && displayMenu.IsOpen)
        {
            if (escapePressed)
                displayMenu.Back();
            return;
        }
        if (escapePressed)
        {
            if (waitingForKey < 0)
                Back();
            else
            {
                waitingForKey = -1;
                bindingStatus.text = "";
                UpdateLabels();
            }
            return;
        }
        if (waitingForKey < 0)
            return;
        foreach (var key in Keys)
        {
            if (!HungryGuestsSettings.CanBind(key) || !Input.GetKeyDown(key))
                continue;
            if (HungryGuestsSettings.TryBind((RestaurantAction)waitingForKey, key))
            {
                waitingForKey = -1;
                bindingStatus.text = "새 키를 저장했어요.";
                UpdateLabels();
            }
            else
                bindingStatus.text = "이미 사용하는 키예요. 다른 키를 누르세요.";
            return;
        }
    }

    private void UpdateLabels()
    {
        volumeText.text = Mathf.RoundToInt(HungryGuestsSettings.EffectsVolume * 100f) + "%";
        if (musicVolumeText != null)
            musicVolumeText.text = Mathf.RoundToInt(HungryGuestsSettings.MusicVolume * 100f) + "%";
        if (interactionHintsValue != null)
            interactionHintsValue.text = HungryGuestsSettings.ShowInteractionHints ? "켜짐" : "꺼짐";
        for (int index = 0; index < keyLabels.Length; index++)
            keyLabels[index].text = waitingForKey == index ? "…" : HungryGuestsSettings.KeyName((RestaurantAction)index);
        controlsText.text = "이동   " + HungryGuestsSettings.KeyName(RestaurantAction.Up) + " / " +
            HungryGuestsSettings.KeyName(RestaurantAction.Down) + " / " + HungryGuestsSettings.KeyName(RestaurantAction.Left) + " / " +
            HungryGuestsSettings.KeyName(RestaurantAction.Right) + "\n\n" +
            "집기 · 놓기 · 정리   " + HungryGuestsSettings.KeyName(RestaurantAction.Interact) + "\n" +
            "개점 전 가구 옮기기   Tab 누른 채 이동\n" +
            "다시 시작   " + HungryGuestsSettings.KeyName(RestaurantAction.Retry) + "\n\n" +
            "타이틀로 돌아가기   게임 설정에서 선택";
    }
}
