using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SceneSwitch : MonoBehaviour
{
    private bool isPaused;
    public GameObject pauseObject;
    int difficulty;
    string[] diffNames = {"Easy", "Medium", "Hard"};
    string[] csvDiffs = {"EASY", "MEDI", "HARD"};
    public TMP_Text difficultyText;
    public Animator TitleAnimator;
    public Slider volumeSlider;
    [Header("Cutscene Controls")]
    [SerializeField] private InputActionAsset cutsceneInput;
    private float reloadSpeedMultiplier = 3.5f;
    [SerializeField] private TMP_Text continuePrompt;

    private Animator cutsceneAnimator;
    private InputAction fireAction;
    private InputAction reloadAction;
    private GameObject continuePromptPanel;
    private float normalAnimationSpeed;
    private int pauseFrame = -1;
    private SharedGameMenu sharedMenu;

    void OnEnable()
    {
        cutsceneAnimator = TitleAnimator;
        if (cutsceneAnimator == null && !TryGetComponent<PlayerMovement2D>(out _) &&
            !TryGetComponent<BikeController>(out _))
            TryGetComponent(out cutsceneAnimator);
        if(cutsceneAnimator == null)
            cutsceneAnimator = GetComponentInParent<Animator>();
        if (cutsceneAnimator == null)
            return;

        normalAnimationSpeed = cutsceneAnimator.speed;
        RefreshCutsceneBindings();
        SetContinuePromptVisible(false);
    }

    private void RefreshCutsceneBindings()
    {
        fireAction?.Dispose();
        reloadAction?.Dispose();
        var actions = cutsceneInput != null ? cutsceneInput : InputSystem.actions;
        SharedGameMenu.LoadBindings(actions);
        fireAction = actions?.FindAction("Player/Fire")?.Clone();
        reloadAction = actions?.FindAction("Player/Reload")?.Clone();
        fireAction?.Enable();
        reloadAction?.Enable();
    }

    void OnDisable()
    {
        if (cutsceneAnimator != null)
            cutsceneAnimator.speed = normalAnimationSpeed;
        pauseFrame = -1;
        SetContinuePromptVisible(false);
        fireAction?.Dispose();
        reloadAction?.Dispose();
        fireAction = null;
        reloadAction = null;
    }

    // Call this from an Animation Event on the cutscene Animator.
    public void PauseAnimationUntilFire()
    {
        if (cutsceneAnimator == null || fireAction == null || pauseFrame >= 0)
            return;

        pauseFrame = Time.frameCount;
        cutsceneAnimator.speed = 0f;
        if (continuePrompt == null)
            continuePrompt = CreateContinuePrompt();
        SetContinuePromptVisible(true);
    }

    private TMP_Text CreateContinuePrompt()
    {
        var root = new GameObject("Cutscene Continue Prompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        var panel = new GameObject("Prompt", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)panel.transform;
        rect.SetParent(root.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-24f, 24f);
        rect.sizeDelta = new Vector2(245f, 42f);
        var background = panel.GetComponent<Image>();
        background.color = new Color32(21, 15, 29, 235);
        background.raycastTarget = false;

        var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.text = "Press Fire to continue";
        label.fontSize = 20f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(255, 220, 149, 255);
        label.raycastTarget = false;
        // Hide the complete banner when the label is hidden.
        continuePromptPanel = panel;
        return label;
    }

#if UNITY_EDITOR
    private void Reset()
    {
        cutsceneInput = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
    }
#endif
    void Start()
    {
        if (TryGetComponent<PlayerMovement2D>(out _) || TryGetComponent<BikeController>(out _))
        {
            sharedMenu = gameObject.AddComponent<SharedGameMenu>();
            sharedMenu.ConfigureGameplay(GetComponent<PlayerInput>()?.actions ?? cutsceneInput);
        }
        UpdateText();
        difficulty = PlayerPrefs.GetInt("Difficulty", 1);
        if(difficultyText != null)
            difficultyText.text = diffNames[difficulty];
        LoadSettings();
    }

    public void OpenSharedOptions(GameObject titleMenu)
    {
        if (sharedMenu == null)
            sharedMenu = gameObject.AddComponent<SharedGameMenu>();
        sharedMenu.OpenTitleOptions(titleMenu, cutsceneInput, RefreshCutsceneBindings);
    }
    public void UpdateLanguage(int languageNum)
    {
        if (LocalizationManager.Instance == null)
            return;

        LocalizationManager.Instance.SetLanguage(languageNum);
        SceneManager.LoadScene("Title");
        //loadScene("Title");
    }
    public void UpdateText()
    {
        if (LocalizationManager.Instance == null)
            return;
        for(int i = 0; i < diffNames.Length; i++)
        {
            diffNames[i] = LocalizationManager.Instance.GetText(csvDiffs[i]);
        }
    }
    public void loadScene(string sceneName){
        if (CampaignInventory.Enabled && SceneManager.GetActiveScene().name == "BikeScene" && sceneName == "Cutscene2")
        {
            var bike = FindFirstObjectByType<BikeController>();
            if (bike != null)
                CampaignInventory.Save(bike.ammo, CampaignInventory.Magic);
        }
        Time.timeScale = 1.0f;
        AudioListener.pause = false;
        SceneManager.LoadSceneAsync(sceneName);
    }
    public void quit(){
        Application.Quit();
        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
    public void pause(){
        isPaused = !isPaused;

        if (isPaused)
        {
            pauseObject.SetActive(true);
            Time.timeScale = 0.0f; // Pause the game
            // Optional: Pause audio
            AudioListener.pause = true;
        }
        else
        {
            pauseObject.SetActive(false);
            Time.timeScale = 1.0f; // Resume normal time
            // Optional: Resume audio
            AudioListener.pause = false;
        }
    }
    void Update()
    {
        if (sharedMenu == null && pauseObject != null && Input.GetKeyDown(KeyCode.Escape))
            pause();

        if (cutsceneAnimator == null)
            return;

        /*if (pauseFrame >= 0)
        {
            if (isPaused || fireAction == null || Time.frameCount == pauseFrame || !fireAction.WasPressedThisFrame())
                return;

            pauseFrame = -1;
            SetContinuePromptVisible(false);
        }*/
        if (SharedGameMenu.CutsceneSpeedControlsEnabled && fireAction?.IsPressed() == true)
        {
            cutsceneAnimator.speed = normalAnimationSpeed * reloadSpeedMultiplier;
        }
        else if (SharedGameMenu.CutsceneSpeedControlsEnabled && reloadAction?.IsPressed() == true)
        {
            cutsceneAnimator.speed = normalAnimationSpeed / reloadSpeedMultiplier;
        } else {
            cutsceneAnimator.speed = normalAnimationSpeed;
        }
        //cutsceneAnimator.speed = normalAnimationSpeed * (reloadAction?.IsPressed() == true ? reloadSpeedMultiplier : 1f);
    }

    private void SetContinuePromptVisible(bool visible)
    {
        if (continuePromptPanel != null)
            continuePromptPanel.SetActive(visible);
        else if (continuePrompt != null)
            continuePrompt.gameObject.SetActive(visible);
    }
    public void changeDifficulty()
    {
        difficulty += 1;
        difficulty %= 3;
        PlayerPrefs.SetInt("Difficulty", difficulty);
        difficultyText.text = diffNames[difficulty];
    }
    public void startAnim(){
        if (SceneManager.GetActiveScene().name == "Title")
            CampaignInventory.ResetForNewGame();
        if (cutsceneAnimator != null)
            cutsceneAnimator.Play("TitleCutscene");
    }
        public void SetVolume()
    {
        float volume = volumeSlider.value;
        // Set global Unity audio volume
        AudioListener.volume = volume;

        // Save the setting
        PlayerPrefs.SetFloat("Vol", volume);
        PlayerPrefs.Save();
    }

    private void LoadSettings()
    {
        // Default to full volume if no setting has been saved
        float volume = PlayerPrefs.GetFloat("Vol", 1f);

        AudioListener.volume = volume;

        // Update the slider to match the saved volume
        if (volumeSlider != null)
            volumeSlider.value = volume;
    }


}
