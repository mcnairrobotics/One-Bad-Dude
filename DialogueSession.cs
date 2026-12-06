using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class DialogueSession
{
    private const float CharactersPerSecond = 45f;
    private const int VisibleChoices = 4;
    private static readonly Color PanelColor = new Color32(21, 15, 29, 248);
    private static readonly Color ChoiceColor = new Color32(45, 31, 53, 255);
    private static readonly Color SelectedColor = new Color32(107, 61, 113, 255);
    private static readonly Color HintColor = new Color32(204, 184, 214, 255);

    private readonly PlayerMovement2D player;
    private readonly DialogueView viewPrefab;
    private readonly List<DialogueInteractable.Choice> choices = new List<DialogueInteractable.Choice>();
    private readonly List<DialogueInteractable.Reward[]> pendingRewards = new List<DialogueInteractable.Reward[]>();
    private Image[] choiceRows;
    private TMP_Text[] choiceLabels;
    private Color[] replyTextColors;
    private RectTransform overlay;
    private RectTransform panel;
    private GameObject promptRoot;
    private DialogueView customView;
    private TMP_Text prompt;
    private TMP_Text speaker;
    private TMP_Text body;
    private TMP_Text hint;
    private DialogueInteractable conversation;
    private cameraFollow dialogueCamera;
    private DialogueInteractable.Line line;
    private int lineIndex;
    private int characterCount;
    private float revealedCharacters;
    private int selectedChoice;
    private int firstChoice;
    private int hoveredChoice = -1;
    private bool navigationHeld;
    private int NextLine => line.nextLine == -2 ? lineIndex + 1 : line.nextLine;

    public DialogueSession(PlayerMovement2D player, DialogueView viewPrefab)
    {
        this.player = player;
        this.viewPrefab = viewPrefab;
    }

    public bool Update(InputManager input, bool wheelHasInput)
    {
        bool canTalk = !player.dead && !player.dynamicallyMovingX;
        if (line != null)
        {
            if (input.ReloadPressed || !canTalk || conversation == null ||
                !conversation.IsNearby(player.transform.position))
            {
                Close(grantRewards: canTalk && conversation != null);
                return true;
            }

            bool paused = Time.timeScale == 0f;
            panel.gameObject.SetActive(!paused);
            if (!paused)
                UpdateConversation(input);

            return true;
        }

        var nearby = canTalk && !wheelHasInput && Time.timeScale > 0f
            ? DialogueInteractable.FindNearest(player.transform.position)
            : null;
        if (nearby == null)
        {
            if (prompt != null)
                promptRoot.SetActive(false);
            return false;
        }

        Build();
        promptRoot.SetActive(!input.FirePressed);
        if (!input.FirePressed)
        {
            prompt.text = "Attack  ·  Talk to " + nearby.CharacterName;
            return false;
        }

        conversation = nearby;
        Camera camera = player.cam != null ? player.cam : Camera.main;
        if (camera != null)
        {
            dialogueCamera = camera.GetComponent<cameraFollow>();
            if (dialogueCamera != null)
                dialogueCamera.SetDialogueTarget(conversation.CameraFocus);
        }
        ShowLine(0);
        return true;
    }

    private void UpdateConversation(InputManager input)
    {
        var mouse = Mouse.current;
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        if (revealedCharacters < characterCount)
        {
            revealedCharacters = input.FirePressed
                ? characterCount
                : Mathf.Min(characterCount, revealedCharacters + CharactersPerSecond * Time.unscaledDeltaTime);
            body.maxVisibleCharacters = Mathf.FloorToInt(revealedCharacters);
            if (revealedCharacters >= characterCount)
                RenderResponses();
            return;
        }

        if (choices.Count == 0)
        {
            if (input.FirePressed)
                ShowLine(NextLine);
            return;
        }

        float direction = input.Move.y;
        bool moving = Mathf.Abs(direction) >= 0.5f;
        if (moving && !navigationHeld)
            MoveSelection(direction > 0f ? -1 : 1);
        navigationHeld = moving;

        if (mouse != null && Mathf.Abs(mouse.scroll.ReadValue().y) > 0f)
            MoveSelection(mouse.scroll.ReadValue().y > 0f ? -1 : 1);

        int hover = mouse != null ? FindHoveredReply(mouse.position.ReadValue()) : -1;
        if (hover != hoveredChoice)
        {
            hoveredChoice = hover;
            RenderResponses();
        }

        if (click && hover >= 0)
            ChooseReply(hover);
        else if (!click && input.FirePressed)
            ChooseReply(selectedChoice);
    }

    private int FindHoveredReply(Vector2 pointer)
    {
        for (int i = 0; i < choiceRows.Length; i++)
        {
            var row = choiceRows[i];
            if (row.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(row.rectTransform, pointer))
                return firstChoice + i;
        }

        return -1;
    }

    private void ChooseReply(int index)
    {
        var choice = choices[index];
        QueueRewards(choice.rewards);
        ShowLine(choice.nextLine);
    }

    private void ShowLine(int index)
    {
        if (index == -3)
        {
            conversation.DisableFutureConversations();
            Close(grantRewards: true);
            return;
        }

        line = conversation.GetLine(index);
        if (line == null)
        {
            Close(grantRewards: true);
            return;
        }

        panel.gameObject.SetActive(true);
        QueueRewards(line.rewards);
        lineIndex = index;
        bool usesCharacter = string.IsNullOrWhiteSpace(line.speaker);
        speaker.text = usesCharacter ? conversation.CharacterName : line.speaker;
        speaker.color = usesCharacter ? conversation.CharacterColor : line.speakerColor;
        body.color = speaker.color;
        body.text = line.text ?? string.Empty;
        body.maxVisibleCharacters = int.MaxValue;
        body.ForceMeshUpdate();
        characterCount = body.textInfo.characterCount;
        body.maxVisibleCharacters = 0;
        revealedCharacters = 0f;

        choices.Clear();
        if (line.choices != null)
        {
            foreach (var choice in line.choices)
                if (choice != null && !string.IsNullOrWhiteSpace(choice.text))
                    choices.Add(choice);
        }

        selectedChoice = 0;
        firstChoice = 0;
        hoveredChoice = -1;
        if (customView == null)
            panel.sizeDelta = new Vector2(840f, 196f + 40f * Mathf.Min(choices.Count, choiceRows.Length));
        RenderResponses();
    }

    private void MoveSelection(int direction)
    {
        selectedChoice = (selectedChoice + direction + choices.Count) % choices.Count;
        firstChoice = Mathf.Clamp(firstChoice, Mathf.Max(0, selectedChoice - choiceRows.Length + 1), selectedChoice);
        RenderResponses();
    }

    private void RenderResponses()
    {
        bool complete = revealedCharacters >= characterCount;
        for (int i = 0; i < choiceRows.Length; i++)
        {
            int index = firstChoice + i;
            bool visible = complete && index < choices.Count;
            choiceRows[i].gameObject.SetActive(visible);
            if (!visible)
                continue;

            choiceRows[i].color = index == selectedChoice
                ? (customView != null ? customView.SelectedReplyColor : SelectedColor)
                : (customView != null ? customView.ReplyColor : ChoiceColor);
            choiceLabels[i].text = choices[index].text;
            choiceLabels[i].color = index == hoveredChoice
                ? (customView != null ? customView.HoveredReplyTextColor : new Color32(255, 220, 149, 255))
                : replyTextColors[i];
        }

        if (!complete)
            hint.text = "Attack  ·  Show full line";
        else if (choices.Count == 0 && NextLine == -3)
            hint.text = "Attack  ·  End conversation for good";
        else if (choices.Count == 0)
            hint.text = conversation.GetLine(NextLine) == null
                ? "Attack  ·  End conversation" : "Attack  ·  Continue";
        else
            hint.text = "Move ↑ / ↓ and attack to choose, or click a reply";
        hint.text += "  ·  Reload to exit";
    }

    private void QueueRewards(DialogueInteractable.Reward[] rewards)
    {
        if (rewards != null && rewards.Length > 0)
            pendingRewards.Add(rewards);
    }

    public void Close(bool grantRewards = false)
    {
        var rewardSource = conversation;
        conversation = null;
        if (dialogueCamera != null)
            dialogueCamera.SetDialogueTarget(null);
        dialogueCamera = null;
        line = null;
        navigationHeld = false;
        if (panel != null)
            panel.gameObject.SetActive(false);
        if (promptRoot != null)
            promptRoot.SetActive(false);

        if (grantRewards && rewardSource != null)
        {
            foreach (var rewards in pendingRewards)
                rewardSource.GrantRewards(rewards, player);
        }
        pendingRewards.Clear();
    }

    private void Build()
    {
        if (overlay != null)
            return;

        if (viewPrefab != null && viewPrefab.HasRequiredBindings())
        {
            BuildCustomView();
            return;
        }

        choiceRows = new Image[VisibleChoices];
        choiceLabels = new TMP_Text[VisibleChoices];
        replyTextColors = new Color[VisibleChoices];
        var root = new GameObject("Dialogue", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(player.transform, false);
        overlay = (RectTransform)root.transform;
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var promptBackground = Graphic<Image>("Talk Prompt", overlay, new Vector2(480, 44),
            new Vector2(0, 94), new Vector2(0.5f, 0f));
        promptRoot = promptBackground.gameObject;
        promptBackground.color = PanelColor;
        prompt = Text("Interaction", promptBackground.rectTransform, new Vector2(456, 38),
            Vector2.zero, new Vector2(0.5f, 0.5f), 20, TextAlignmentOptions.Center);

        var background = Graphic<Image>("Conversation", overlay, new Vector2(840, 196),
            new Vector2(0, 30), new Vector2(0.5f, 0f));
        background.color = PanelColor;
        panel = background.rectTransform;
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0, 30);

        var topCenter = new Vector2(0.5f, 1f);
        speaker = Text("Speaker", panel, new Vector2(792, 32), new Vector2(0, -26), topCenter, 24);
        speaker.fontStyle = FontStyles.Bold;
        body = Text("Line", panel, new Vector2(792, 100), new Vector2(0, -96), topCenter, 24, TextAlignmentOptions.TopLeft);
        body.enableAutoSizing = true;
        body.fontSizeMin = 14;
        body.fontSizeMax = 24;
        body.overflowMode = TextOverflowModes.Ellipsis;

        for (int i = 0; i < VisibleChoices; i++)
        {
            choiceRows[i] = Graphic<Image>($"Choice {i + 1}", panel, new Vector2(792, 35),
                new Vector2(0, -170 - 40 * i), topCenter);
            choiceLabels[i] = Text("Reply", choiceRows[i].rectTransform, new Vector2(766, 32),
                Vector2.zero, new Vector2(0.5f, 0.5f), 19);
            choiceLabels[i].enableAutoSizing = true;
            choiceLabels[i].fontSizeMin = 12;
            choiceLabels[i].fontSizeMax = 19;
            choiceLabels[i].overflowMode = TextOverflowModes.Ellipsis;
            replyTextColors[i] = choiceLabels[i].color;
        }

        hint = Text("Controls", panel, new Vector2(792, 28), new Vector2(0, 18),
            new Vector2(0.5f, 0f), 15, TextAlignmentOptions.MidlineRight);
        hint.color = HintColor;
        panel.gameObject.SetActive(false);
    }

    private void BuildCustomView()
    {
        customView = Object.Instantiate(viewPrefab, player.transform, false);
        overlay = (RectTransform)customView.transform;
        promptRoot = customView.PromptRoot;
        prompt = customView.Prompt;
        panel = customView.ConversationPanel;
        speaker = customView.Speaker;
        body = customView.Body;
        hint = customView.Controls;
        choiceRows = new Image[customView.ReplyRows.Length];
        choiceLabels = new TMP_Text[choiceRows.Length];
        replyTextColors = new Color[choiceRows.Length];
        for (int i = 0; i < choiceRows.Length; i++)
        {
            choiceRows[i] = customView.ReplyRows[i].background;
            choiceLabels[i] = customView.ReplyRows[i].label;
            replyTextColors[i] = choiceLabels[i].color;
        }
        panel.gameObject.SetActive(false);
    }

    private static TMP_Text Text(string name, Transform parent, Vector2 size, Vector2 position,
        Vector2 anchor, float fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var text = Graphic<TextMeshProUGUI>(name, parent, size, position, anchor);
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.richText = false;
        return text;
    }

    private static T Graphic<T>(string name, Transform parent, Vector2 size, Vector2 position, Vector2 anchor)
        where T : Graphic
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var graphic = rect.gameObject.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }
}
