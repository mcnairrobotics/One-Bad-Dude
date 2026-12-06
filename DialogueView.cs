using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class DialogueView : MonoBehaviour
{
    [Serializable]
    internal sealed class ReplyRow
    {
        public Image background;
        public TMP_Text label;
    }

    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private RectTransform conversationPanel;
    [SerializeField] private TMP_Text speaker;
    [SerializeField] private TMP_Text body;
    [SerializeField] private TMP_Text controls;
    [SerializeField] private ReplyRow[] replyRows;
    [SerializeField] private Color replyColor = new Color32(45, 31, 53, 255);
    [SerializeField] private Color selectedReplyColor = new Color32(107, 61, 113, 255);
    [SerializeField] private Color hoveredReplyTextColor = new Color32(255, 220, 149, 255);

    internal GameObject PromptRoot => promptRoot;
    internal TMP_Text Prompt => prompt;
    internal RectTransform ConversationPanel => conversationPanel;
    internal TMP_Text Speaker => speaker;
    internal TMP_Text Body => body;
    internal TMP_Text Controls => controls;
    internal ReplyRow[] ReplyRows => replyRows;
    internal Color ReplyColor => replyColor;
    internal Color SelectedReplyColor => selectedReplyColor;
    internal Color HoveredReplyTextColor => hoveredReplyTextColor;

    internal bool HasRequiredBindings()
    {
        var canvas = GetComponent<Canvas>();
        if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay ||
            promptRoot == null || prompt == null || conversationPanel == null ||
            speaker == null || body == null || controls == null ||
            replyRows == null || replyRows.Length == 0)
            return false;

        foreach (var row in replyRows)
            if (row == null || row.background == null || row.label == null)
                return false;

        return true;
    }
}
