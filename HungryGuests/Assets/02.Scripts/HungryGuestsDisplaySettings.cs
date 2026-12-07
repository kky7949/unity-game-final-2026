using System;
using System.Collections.Generic;
using UnityEngine;

internal static class HungryGuestsDisplaySettings
{
    private const string WidthKey = "HungryGuests.Display.Width";
    private const string HeightKey = "HungryGuests.Display.Height";
    private const string FullscreenKey = "HungryGuests.Display.Fullscreen";
    private static readonly int[] WindowWidths = { 640, 800, 960, 1152, 1280, 1600, 1920, 2560, 3200, 3840 };

    internal struct Choice
    {
        // 너비 0은 이 PC의 화면에 맞추는 자동 설정이다.
        internal readonly int Width;
        internal readonly int Height;
        internal readonly bool Fullscreen;

        internal Choice(int width, int height, bool fullscreen)
        {
            Width = width;
            Height = height;
            Fullscreen = fullscreen;
        }

        internal string Label { get { return Width + " × " + Height; } }
    }

    private static Choice desktop;

    [RuntimeInitializeOnLoadMethod]
    private static void ApplyOnLaunch()
    {
        var display = Screen.currentResolution;
        desktop = new Choice(display.width, display.height, true);
        // 실행 옵션이 지정되면 Unity가 그 실행에 한해 그대로 적용한다.
        if (Application.isEditor || Array.Exists(Environment.GetCommandLineArgs(), arg =>
            arg == "-screen-width" || arg == "-screen-height" || arg == "-screen-fullscreen"))
            return;
        Apply(Load());
    }

    internal static Choice Load()
    {
        return new Choice(PlayerPrefs.GetInt(WidthKey), PlayerPrefs.GetInt(HeightKey),
            PlayerPrefs.GetInt(FullscreenKey) == 1);
    }

    internal static void Save(Choice choice)
    {
        PlayerPrefs.SetInt(WidthKey, choice.Width);
        PlayerPrefs.SetInt(HeightKey, choice.Height);
        PlayerPrefs.SetInt(FullscreenKey, choice.Fullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    internal static Choice Current()
    {
        return new Choice(Screen.width, Screen.height, Screen.fullScreen);
    }

    internal static Choice[] Choices(bool fullscreen)
    {
        var options = new List<Choice> { new Choice(0, 0, fullscreen) };
        if (fullscreen)
        {
            // 주사율만 다른 해상도는 한 번만 보여 준다.
            foreach (var resolution in Screen.resolutions)
                if (resolution.width >= 640 && resolution.height >= 360 &&
                    Find(options, resolution.width, resolution.height) == 0)
                    options.Add(new Choice(resolution.width, resolution.height, true));
        }
        else
        {
            var limit = WindowFit();
            foreach (int width in WindowWidths)
            {
                int height = width * 9 / 16;
                if (width <= limit.Width && height <= limit.Height)
                    options.Add(new Choice(width, height, false));
            }
        }
        return options.ToArray();
    }

    internal static int Find(IList<Choice> options, int width, int height)
    {
        for (int index = 1; index < options.Count; index++)
            if (options[index].Width == width && options[index].Height == height)
                return index;
        return 0;
    }

    internal static Choice Automatic(bool fullscreen)
    {
        var display = Screen.currentResolution;
        // 전체 화면에서는 게임이 해상도를 바꿀 수 있어, 창 모드에서 확인한 바탕 화면 크기를 보관한다.
        if (!Screen.fullScreen && display.width > 0 && display.height > 0)
            desktop = new Choice(display.width, display.height, true);
        if (desktop.Width <= 0 || desktop.Height <= 0)
            desktop = new Choice(Display.main.systemWidth, Display.main.systemHeight, true);

        if (fullscreen)
            return desktop;
        var limit = WindowFit();
        return limit.Width > 1920 ? new Choice(1920, 1080, false) : limit;
    }

    private static Choice WindowFit()
    {
        int width = desktop.Width > 0 ? desktop.Width : Display.main.systemWidth;
        int height = desktop.Height > 0 ? desktop.Height : Display.main.systemHeight;
        // 화면 테두리와 작업 표시줄을 위해 양축에 여유를 둔다.
        int scale = Math.Max(1, Math.Min(width * 9 / 160, height / 10));
        return new Choice(scale * 16, scale * 9, false);
    }

    internal static void Apply(Choice choice)
    {
        var options = Choices(choice.Fullscreen);
        // 모니터가 바뀌어 저장된 해상도를 쓸 수 없으면 현재 화면에 맞춰 자동으로 선택한다.
        int index = Find(options, choice.Width, choice.Height);
        var size = index == 0 ? Automatic(choice.Fullscreen) : options[index];
        Restore(size);
    }

    internal static void Restore(Choice size)
    {
        Screen.SetResolution(size.Width, size.Height, size.Fullscreen);
    }
}
