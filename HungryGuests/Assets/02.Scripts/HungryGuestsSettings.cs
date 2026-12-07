using UnityEngine;

public enum RestaurantAction { Up, Down, Left, Right, Interact, Retry }

public static class HungryGuestsSettings
{
    private const string LegacyVolumeKey = "HungryGuests.Volume";
    internal const string MusicVolumeKey = "HungryGuests.MusicVolume";
    internal const string EffectsVolumeKey = "HungryGuests.EffectsVolume";
    private const string InteractionHintsKey = "HungryGuests.InteractionHints";
    private static readonly KeyCode[] Defaults = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.E, KeyCode.R };
    private static readonly KeyCode[] Arrows = { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow };

    public static float MusicVolume { get { return VolumeInRange(PlayerPrefs.GetFloat(MusicVolumeKey, .40f), .40f); } }
    public static float EffectsVolume
    {
        // 효과음 전용 값이 없는 기존 설치는 통합 음량 설정을 이어서 사용한다.
        get { return VolumeInRange(PlayerPrefs.GetFloat(EffectsVolumeKey, PlayerPrefs.GetFloat(LegacyVolumeKey, .8f)), .8f); }
    }
    public static bool ShowInteractionHints { get { return PlayerPrefs.GetInt(InteractionHintsKey, 1) != 0; } }

    public static KeyCode Key(RestaurantAction action)
    {
        var defaultKey = Defaults[(int)action];
        var stored = (KeyCode)PlayerPrefs.GetInt(Preference(action), (int)defaultKey);
        // 이전 버전이나 손상된 설정에서 현재 지정할 수 없는 키를 읽으면 기본 키를 사용한다.
        return CanBind(stored) ? stored : defaultKey;
    }

    public static bool TryBind(RestaurantAction action, KeyCode key)
    {
        if (!CanBind(key))
            return false;
        for (int index = 0; index < Defaults.Length; index++)
            if (index != (int)action && Key((RestaurantAction)index) == key)
                return false;
        PlayerPrefs.SetInt(Preference(action), (int)key);
        PlayerPrefs.Save();
        return true;
    }

    public static bool CanBind(KeyCode key)
    {
        return (key >= KeyCode.A && key <= KeyCode.Z) || (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) ||
            ArrayContainsArrow(key) || key == KeyCode.Space;
    }

    public static bool Held(RestaurantAction action)
    {
        int index = (int)action;
        KeyCode key = Key(action);
        if (Input.GetKey(key))
            return true;
        // 기본 이동키를 그대로 쓸 때만 방향키를 보조키로 쓰고, 직접 지정한 키가 우선한다.
        if (index >= Arrows.Length || key != Defaults[index])
            return false;
        KeyCode arrow = Arrows[index];
        for (int other = 0; other < Defaults.Length; other++)
            if (Key((RestaurantAction)other) == arrow)
                return false;
        return Input.GetKey(arrow);
    }

    public static bool Pressed(RestaurantAction action)
    {
        return Input.GetKeyDown(Key(action));
    }

    public static string KeyName(RestaurantAction action)
    {
        KeyCode key = Key(action);
        switch (key)
        {
            case KeyCode.UpArrow: return "↑";
            case KeyCode.DownArrow: return "↓";
            case KeyCode.LeftArrow: return "←";
            case KeyCode.RightArrow: return "→";
            case KeyCode.Space: return "Space";
        }
        return key.ToString().Replace("Alpha", "");
    }

    public static void SetMusicVolume(float volume) { SaveVolume(MusicVolumeKey, volume); }
    public static void SetEffectsVolume(float volume) { SaveVolume(EffectsVolumeKey, volume); }

    private static void SaveVolume(string key, float volume)
    {
        PlayerPrefs.SetFloat(key, VolumeInRange(volume, key == MusicVolumeKey ? .40f : .8f));
        PlayerPrefs.Save();
    }

    private static float VolumeInRange(float value, float fallback)
    {
        return float.IsNaN(value) ? fallback : Mathf.Clamp01(value);
    }

    public static void SetInteractionHints(bool visible)
    {
        PlayerPrefs.SetInt(InteractionHintsKey, visible ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void ResetKeys()
    {
        for (int index = 0; index < Defaults.Length; index++)
            PlayerPrefs.DeleteKey(Preference((RestaurantAction)index));
        PlayerPrefs.Save();
    }

    private static string Preference(RestaurantAction action) { return "HungryGuests.Key." + action; }

    private static bool ArrayContainsArrow(KeyCode key) { return System.Array.IndexOf(Arrows, key) >= 0; }
}
