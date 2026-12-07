using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class HungryGuestsTitle : MonoBehaviour
{
    internal const string TitleScene = "Title";
    internal const string RestaurantScene = "HungryGuests";

    private Font runtimeFont;
    private bool starting;
    private int focusedAction;
    public HungryGuestsOptionsMenu options;
    [SerializeField] private Font displayFont;
    [SerializeField] private Text[] displayLines;
    [SerializeField] private Button[] menuActions;
    [SerializeField] private CanvasGroup menuGroup;
    [SerializeField] private Image sceneFade;

    private void Awake()
    {
        runtimeFont = HungryGuestsCanvas.ApplyDefaultFont(gameObject);
        if (displayFont != null)
            foreach (var line in displayLines)
                line.font = displayFont;
        if (options != null)
            options.SetUpDisplayMenu();
    }

    private void Update()
    {
        if (starting)
            return;
        if (options != null && options.IsOpen)
        {
            options.HandleKeyboard();
            return;
        }
        if (Input.GetKeyDown(KeyCode.UpArrow))
            MoveFocus(-1);
        if (Input.GetKeyDown(KeyCode.DownArrow))
            MoveFocus(1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (menuActions != null && menuActions.Length > 0)
                menuActions[focusedAction].onClick.Invoke();
            else
                StartService();
        }
        if (Input.GetKeyDown(KeyCode.Escape))
            Quit();
    }

    private void OnDestroy()
    {
        if (runtimeFont != null)
            Destroy(runtimeFont);
    }

    public void StartService()
    {
        if (starting || options != null && options.IsOpen)
            return;
        starting = true;
        StartCoroutine(OpenRestaurant());
    }

    public void Quit()
    {
        Application.Quit();
    }

    private void MoveFocus(int direction)
    {
        if (menuActions == null || menuActions.Length == 0)
            return;
        focusedAction = (focusedAction + direction + menuActions.Length) % menuActions.Length;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(menuActions[focusedAction].gameObject);
    }

    private IEnumerator OpenRestaurant()
    {
        // 페이드가 끝날 때까지 클릭을 막아 새 여정 초기화와 씬 전환을 한 번만 실행한다.
        if (menuGroup != null)
            menuGroup.interactable = false;
        if (sceneFade != null)
        {
            sceneFade.gameObject.SetActive(true);
            const float duration = .45f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                sceneFade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            sceneFade.color = Color.black;
        }
        HungryGuestsJourney.StartJourney();
        HungryGuestsGame.ClearFurnitureLayout();
        HungryGuestsOpeningIntro.Request();
        yield return SceneManager.LoadSceneAsync(RestaurantScene);
    }

    private void OnEnable()
    {
        HungryGuestsOpeningIntro.CancelRequest();
    }
}
