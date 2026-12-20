using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class SharedGameMenu : MonoBehaviour
{
    private const string CutsceneSpeedKey = "CutsceneSpeedControls";
    private const string RebindsKey = "rebinds";
    private static readonly Color Gold = new Color32(255, 220, 149, 255);
    private static readonly string[] Languages =
        { "English", "Spanish", "German", "French", "Italian", "Russian", "Japanese", "Portuguese", "Chinese", "Korean" };

    private enum Page { Pause, Options, Controls, Bindings, Languages, Credits }

    private static SharedGameMenu pauseOwner;
    private static int resumedFrame = -1;
    public static bool BlocksGameplay => pauseOwner != null || resumedFrame == Time.frameCount;
    public static bool CutsceneSpeedControlsEnabled => PlayerPrefs.GetInt(CutsceneSpeedKey, 1) != 0;

    private InputActionAsset actions;
    private bool gameplay;
    private float previousTimeScale;
    private bool previousAudioPause;
    private GameObject titleMenu;
    private GameObject previousSelection;
    private GameObject overlay;
    private RectTransform panel;
    private RectTransform content;
    private Page currentPage;
    private InputAction editingAction;
    private InputActionRebindingExtensions.RebindingOperation rebind;
    private InputAction reboundAction;
    private bool restoreActionEnabled;
    private bool refreshBindings;
    private Action onBindingsChanged;

    public void ConfigureGameplay(InputActionAsset inputActions)
    {
        gameplay = true;
        actions = inputActions;
        LoadBindings(actions);
    }

    public void OpenTitleOptions(GameObject menu, InputActionAsset inputActions, Action bindingsChanged)
    {
        if (overlay != null && overlay.activeSelf)
            return;

        actions = inputActions;
        onBindingsChanged = bindingsChanged;
        LoadBindings(actions);
        titleMenu = menu;
        previousSelection = EventSystem.current?.currentSelectedGameObject;
        if (titleMenu != null)
            titleMenu.SetActive(false);
        Show(Page.Options);
    }

    private void Update()
    {
        if (rebind != null)
            return;
        if (refreshBindings)
        {
            refreshBindings = false;
            Show(Page.Bindings);
            return;
        }

        bool escape = Keyboard.current?.escapeKey.wasPressedThisFrame == true;
        bool start = Gamepad.current?.startButton.wasPressedThisFrame == true;
        bool back = Gamepad.current?.buttonEast.wasPressedThisFrame == true;
        if (overlay != null && overlay.activeSelf)
        {
            if (gameplay && start)
                Close();
            else if (escape || back)
                GoBack();
        }
        else if (gameplay && (escape || start) && pauseOwner == null && Time.timeScale > 0f)
        {
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            pauseOwner = this;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Show(Page.Pause);
        }
    }

    private void GoBack()
    {
        if (currentPage == Page.Bindings)
            Show(Page.Controls);
        else if (currentPage == Page.Controls || currentPage == Page.Languages || currentPage == Page.Credits)
            Show(Page.Options);
        else if (currentPage == Page.Options && gameplay)
            Show(Page.Pause);
        else
            Close();
    }

    private void OnDisable() => Close();

    private void Close()
    {
        if (rebind != null)
            rebind.Cancel();
        refreshBindings = false;
        if (overlay != null && overlay.activeSelf)
        {
            PlayerPrefs.Save();
            overlay.SetActive(false);
        }
        if (titleMenu != null)
        {
            titleMenu.SetActive(true);
            titleMenu = null;
            if (EventSystem.current != null && previousSelection != null)
                EventSystem.current.SetSelectedGameObject(previousSelection);
        }
        if (pauseOwner == this)
        {
            pauseOwner = null;
            resumedFrame = Time.frameCount;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void Show(Page page)
    {
        currentPage = page;
        if (overlay == null)
            BuildOverlay();
        overlay.SetActive(true);
        if (content != null)
        {
            content.gameObject.SetActive(false);
            Destroy(content.gameObject);
        }
        content = Rect("Page", panel, Vector2.zero, Vector2.zero);
        Stretch(content);
        string title = page == Page.Pause ? "Paused" : page == Page.Bindings ? ActionLabel(editingAction.name) : page.ToString();
        Label(title, new Vector2(0, 209), new Vector2(570, 54), 38, Gold);

        Button first;
        switch (page)
        {
            case Page.Pause:
                first = AddButton("Resume", 85, Close);
                AddButton("Options", 25, () => Show(Page.Options));
                AddButton("Return to Title", -35, () => { Close(); SceneManager.LoadSceneAsync("Title"); });
                break;
            case Page.Controls:
                first = BuildControls();
                break;
            case Page.Bindings:
                first = BuildBindings();
                break;
            case Page.Languages:
                first = BuildLanguages();
                break;
            case Page.Credits:
                Label("Game by Derrick Davison\nSister Actor: Karina Davison\nInfected font by Allen Chiu\nExplosion effect by Apisit Suwannaka\nNathanael Gazzard’s music pack",
                    new Vector2(0, 31), new Vector2(550, 245), 27, Color.white);
                first = AddButton("Back", -177, GoBack);
                break;
            default:
                first = AddButton("Controls", 144, () => Show(Page.Controls), -128, 242);
                AddButton("Credits", 144, () => Show(Page.Credits), 128, 242);
                AddButton("Language  ·  " + Languages[LanguageIndex], 91, () => Show(Page.Languages));
                AddSlider("Volume", 48, 0f, 1f, PlayerPrefs.GetFloat("Vol", 1f), value =>
                {
                    AudioListener.volume = value;
                    PlayerPrefs.SetFloat("Vol", value);
                });
                AddSlider("Brightness", 7, GameBrightness.Minimum, GameBrightness.Maximum,
                    GameBrightness.Value, GameBrightness.Set);
                Button difficulty = null;
                difficulty = AddButton("Difficulty  ·  " + DifficultyName(), -43, () =>
                {
                    PlayerPrefs.SetInt("Difficulty", (PlayerPrefs.GetInt("Difficulty", 1) + 1) % 3);
                    PlayerPrefs.Save();
                    difficulty.GetComponentInChildren<TMP_Text>().text = "Difficulty  ·  " + DifficultyName();
                });
                Button cutsceneSpeed = null;
                cutsceneSpeed = AddButton(CutsceneSpeedLabel(), -96, () =>
                {
                    PlayerPrefs.SetInt(CutsceneSpeedKey, CutsceneSpeedControlsEnabled ? 0 : 1);
                    PlayerPrefs.Save();
                    cutsceneSpeed.GetComponentInChildren<TMP_Text>().text = CutsceneSpeedLabel();
                });
                AddButton("Back", -177, GoBack);
                break;
        }
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    private Button BuildControls()
    {
        Label("Choose an action to change its bindings", new Vector2(0, 159), new Vector2(570, 28), 20, Gold);
        var map = actions?.FindActionMap("Player");
        if (map == null)
        {
            Label("Player bindings are unavailable", Vector2.zero, new Vector2(550, 52), 22, Color.white);
            return AddButton("Back", -177, GoBack);
        }

        Button first = null;
        for (int i = 0; i < map.actions.Count; i++)
        {
            InputAction action = map.actions[i];
            Button button = AddButton(ActionLabel(action.name), 109 - i / 2 * 48, () =>
            {
                editingAction = action;
                Show(Page.Bindings);
            }, i % 2 == 0 ? -128 : 128, 242);
            first ??= button;
        }
        Label("Pause / Back       Esc       •       Start / B", new Vector2(0, -121), new Vector2(570, 30), 19, Gold);
        Button back = AddButton("Back", -177, GoBack);
        return first ?? back;
    }

    private static string ActionLabel(string actionName) => actionName == "MagicWheel" ? "Magic Wheel" : actionName;

    private Button BuildBindings()
    {
        Label("Select a binding, then press its replacement", new Vector2(0, 159), new Vector2(580, 30), 19, Gold);
        Button first = null;
        int row = 0;
        for (int i = 0; i < editingAction.bindings.Count; i++)
        {
            var binding = editingAction.bindings[i];
            if (binding.isComposite || string.IsNullOrEmpty(binding.groups) ||
                (!binding.groups.Contains("Keyboard&Mouse") && !binding.groups.Contains("Gamepad")))
                continue;

            int index = i;
            string device = binding.groups.Contains("Gamepad") ? "Controller" : "Keyboard / Mouse";
            string part = binding.isPartOfComposite ? "  " + binding.name : "";
            string label = $"{device}{part}  ·  {editingAction.GetBindingDisplayString(index)}";
            Button button = null;
            button = AddButton(label, 110 - row / 2 * 48,
                () => BeginRebind(index, button.GetComponentInChildren<TMP_Text>()),
                row % 2 == 0 ? -143 : 143, 276);
            first ??= button;
            row++;
        }
        Button back = AddButton("Back", -177, GoBack);
        return first ?? back;
    }

    private void BeginRebind(int index, TMP_Text label)
    {
        if (rebind != null)
            return;

        reboundAction = editingAction;
        restoreActionEnabled = reboundAction.enabled;
        reboundAction.Disable();
        label.text = "Waiting for input…  Esc to cancel";
        var binding = reboundAction.bindings[index];
        var operation = reboundAction.PerformInteractiveRebinding(index)
            .WithCancelingThrough("<Keyboard>/escape")
            .WithControlsExcluding("<Gamepad>/start")
            .WithMatchingEventsBeingSuppressed()
            .OnCancel(op => FinishRebind(op, false))
            .OnComplete(op => FinishRebind(op, true));
        if (binding.groups.Contains("Gamepad"))
            operation.WithControlsHavingToMatchPath("<Gamepad>");
        else
            operation.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
        if (binding.path.EndsWith("/delta", StringComparison.Ordinal))
            operation.WithExpectedControlType("Vector2");
        rebind = operation;
        operation.Start();
    }

    private void FinishRebind(InputActionRebindingExtensions.RebindingOperation operation, bool changed)
    {
        rebind = null;
        operation.Dispose();
        if (restoreActionEnabled)
            reboundAction.Enable();
        reboundAction = null;
        if (changed)
        {
            PlayerPrefs.SetString(RebindsKey, actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
            onBindingsChanged?.Invoke();
        }
        refreshBindings = true;
    }

    internal static void LoadBindings(InputActionAsset inputActions)
    {
        string saved = PlayerPrefs.GetString(RebindsKey, "");
        if (inputActions != null && !string.IsNullOrEmpty(saved))
            inputActions.LoadBindingOverridesFromJson(saved);
    }

    private static int LanguageIndex => Mathf.Clamp(PlayerPrefs.GetInt("Language", 0), 0, Languages.Length - 1);
    private static string CutsceneSpeedLabel() => "Cutscene speed controls  ·  " + (CutsceneSpeedControlsEnabled ? "On" : "Off");

    private Button BuildLanguages()
    {
        Button first = null;
        for (int i = 0; i < Languages.Length; i++)
        {
            int index = i;
            Button button = AddButton((index == LanguageIndex ? "•  " : "") + Languages[index],
                135 - i / 2 * 57, () =>
                {
                    if (LocalizationManager.Instance != null)
                    {
                        LocalizationManager.Instance.SetLanguage(index);
                        foreach (var localized in FindObjectsByType<LocalizedText>(FindObjectsSortMode.None))
                            localized.UpdateText();
                    }
                    else
                    {
                        PlayerPrefs.SetInt("Language", index);
                        PlayerPrefs.Save();
                    }
                    Show(Page.Languages);
                }, i % 2 == 0 ? -136 : 136, 250);
            first ??= button;
        }
        AddButton("Back", -177, GoBack);
        return first;
    }

    private static string DifficultyName()
    {
        int value = Mathf.Clamp(PlayerPrefs.GetInt("Difficulty", 1), 0, 2);
        return value == 0 ? "Easy" : value == 1 ? "Medium" : "Hard";
    }

    private void AddSlider(string caption, float y, float min, float max, float initialValue, Action<float> apply)
    {
        var label = Label("", new Vector2(-152, y), new Vector2(180, 40), 21, Color.white);
        var track = Rect(caption, content, new Vector2(290, 30), new Vector2(92, y));
        track.gameObject.AddComponent<Image>().color = new Color32(52, 39, 58, 255);
        var handleArea = Rect("Handle Area", track, Vector2.zero, Vector2.zero);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(11, 0);
        handleArea.offsetMax = new Vector2(-11, 0);
        var handle = Rect("Handle", handleArea, new Vector2(22, 30), Vector2.zero);
        var handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = Gold;
        var slider = track.gameObject.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.SetValueWithoutNotify(initialValue);
        label.text = $"{caption}  {slider.value:P0}";
        slider.onValueChanged.AddListener(value =>
        {
            apply(value);
            label.text = $"{caption}  {value:P0}";
        });
    }

    private void BuildOverlay()
    {
        if (EventSystem.current == null)
            new GameObject("Menu Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
        overlay = new GameObject("Shared Game Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1280, 720);
        var shade = Rect("Backdrop", overlay.transform, Vector2.zero, Vector2.zero);
        Stretch(shade);
        shade.gameObject.AddComponent<Image>().color = new Color32(9, 5, 13, 189);
        panel = Rect("Menu Card", shade, new Vector2(650, 505), Vector2.zero);
        panel.gameObject.AddComponent<Image>().color = new Color32(26, 17, 33, 255);
    }

    private Button AddButton(string caption, float y, Action onClick, float x = 0, float width = 495)
    {
        var rect = Rect(caption, content, new Vector2(width, 44), new Vector2(x, y));
        var graphic = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        var colors = button.colors;
        colors.normalColor = new Color32(52, 39, 58, 255);
        colors.highlightedColor = colors.selectedColor = new Color32(102, 60, 112, 255);
        colors.pressedColor = new Color32(132, 81, 139, 255);
        button.colors = colors;
        var label = Label(caption, Vector2.zero, new Vector2(width - 16, 40), 22, Color.white);
        label.transform.SetParent(rect, false);
        label.rectTransform.anchoredPosition = Vector2.zero;
        button.onClick.AddListener(() => onClick());
        return button;
    }

    private TMP_Text Label(string caption, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var text = Rect("Label", content, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        text.text = caption;
        text.color = color;
        text.fontSize = fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMin = 12;
        text.fontSizeMax = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
