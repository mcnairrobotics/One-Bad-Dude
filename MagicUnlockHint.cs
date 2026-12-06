using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class MagicUnlockHint
{
    private const float Delay = 3f;
    private const float Duration = 4f;

    private readonly Transform owner;
    private CanvasGroup panel;
    private TMP_Text label;
    private float elapsed;
    private bool pending;

    public MagicUnlockHint(Transform owner) => this.owner = owner;

    public void Schedule()
    {
        elapsed = 0f;
        pending = true;
        Hide();
    }

    public void Update(InputAction action, string bindingGroup, bool covered)
    {
        if (!pending || action == null)
            return;

        if (covered || Time.timeScale <= 0f)
        {
            Hide();
            return;
        }

        elapsed += Time.unscaledDeltaTime;
        if (elapsed < Delay)
            return;

        if (elapsed >= Delay + Duration)
        {
            Close();
            return;
        }

        string binding = action.GetBindingDisplayString(group: bindingGroup);
        if (string.IsNullOrWhiteSpace(binding))
        {
            Hide();
            return;
        }

        if (panel == null)
            Build();

        panel.gameObject.SetActive(true);
        label.text = $"Press {binding} to view your magic options";
        panel.alpha = Mathf.Lerp(0.58f, 1f, 0.5f + 0.5f * Mathf.Cos((elapsed - Delay) * 7f));
    }

    public void Close()
    {
        pending = false;
        Hide();
    }

    private void Hide()
    {
        if (panel != null)
            panel.gameObject.SetActive(false);
    }

    private void Build()
    {
        var root = new GameObject("Magic Unlock Hint", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(owner, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 99;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var banner = new GameObject("Banner", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        var rect = (RectTransform)banner.transform;
        rect.SetParent(root.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -76f);
        rect.sizeDelta = new Vector2(560f, 52f);
        var background = banner.GetComponent<Image>();
        background.color = new Color32(25, 16, 33, 245);
        background.raycastTarget = false;
        panel = banner.GetComponent<CanvasGroup>();

        label = new GameObject("Binding", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(18f, 4f);
        label.rectTransform.offsetMax = new Vector2(-18f, -4f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16;
        label.fontSizeMax = 23;
        label.color = new Color32(255, 220, 149, 255);
        label.richText = false;
        label.raycastTarget = false;
    }
}
