using UnityEngine;
using UnityEngine.UI;

public sealed class HungryGuestsSoundscape : MonoBehaviour
{
    public GameObject interfaceRoot;
    public AudioClip streetMusic;
    public AudioClip diningMusic;
    public AudioClip click;
    public AudioClip deal;
    public AudioClip flip;
    public AudioSource[] worldEffects;

    private static HungryGuestsSoundscape current;
    private AudioSource street;
    private AudioSource dining;
    private AudioSource interfaceSound;
    private HungryGuestsCamera view;
    private float indoors;
    private AudioSource[] activeWorldEffects;
    private float[] worldLevels;

    internal static bool PlayingMusic { get { return current != null && current.street.isPlaying && current.dining.isPlaying; } }

    private void Awake()
    {
        if (current == null)
        {
            // 음악 재생 위치를 유지하려고 첫 오디오 객체를 씬 전환 뒤에도 남긴다.
            current = this;
            DontDestroyOnLoad(gameObject);
            AudioListener.volume = 1f;
            street = StartLoop(streetMusic, .16f * HungryGuestsSettings.MusicVolume);
            dining = StartLoop(diningMusic, 0f);
            interfaceSound = gameObject.AddComponent<AudioSource>();
            interfaceSound.playOnAwake = false;
        }
        // 카메라와 효과음은 들어온 씬의 객체를 사용한다.
        current.view = FindObjectOfType<HungryGuestsCamera>();
        current.SetWorldEffects(worldEffects);
        foreach (var button in interfaceRoot.GetComponentsInChildren<Button>(true))
            if (!button.name.StartsWith("Choose Reward ", System.StringComparison.Ordinal))
                button.onClick.AddListener(PlayClick);
        if (current != this)
            Destroy(gameObject);
    }

    private void SetWorldEffects(AudioSource[] sources)
    {
        activeWorldEffects = sources ?? new AudioSource[0];
        worldLevels = new float[activeWorldEffects.Length];
        for (int index = 0; index < activeWorldEffects.Length; index++)
            if (activeWorldEffects[index] != null)
                worldLevels[index] = activeWorldEffects[index].volume;
        UpdateEffectsVolume();
    }

    private AudioSource StartLoop(AudioClip clip, float volume)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.volume = volume;
        if (clip != null)
            source.Play();
        return source;
    }

    private void Update()
    {
        if (current != this)
            return;
        // 두 음악을 계속 재생하면서 출입문을 지날 때 실내외 음량만 서서히 바꾼다.
        float targetMix = view != null && !view.IsOutside ? 1f : 0f;
        indoors = Mathf.MoveTowards(indoors, targetMix, Time.unscaledDeltaTime * 1.25f);
        float music = HungryGuestsSettings.MusicVolume;
        street.volume = .16f * (1f - indoors) * music;
        dining.volume = .22f * indoors * music;
        UpdateEffectsVolume();
    }

    private void UpdateEffectsVolume()
    {
        float effects = HungryGuestsSettings.EffectsVolume;
        interfaceSound.volume = effects;
        for (int index = 0; index < activeWorldEffects.Length; index++)
            if (activeWorldEffects[index] != null)
                activeWorldEffects[index].volume = worldLevels[index] * effects;
    }

    private static void PlayClick()
    {
        if (current != null && current.click != null)
            current.interfaceSound.PlayOneShot(current.click, .40f);
    }

    internal static void PlayDeal()
    {
        if (current != null && current.deal != null)
            current.interfaceSound.PlayOneShot(current.deal, .46f);
    }

    internal static void PlayFlip()
    {
        if (current != null && current.flip != null)
            current.interfaceSound.PlayOneShot(current.flip, .58f);
    }
}
