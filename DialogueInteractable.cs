using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class DialogueInteractable : MonoBehaviour
{
    [Serializable]
    public sealed class Line
    {
        [Tooltip("Leave blank to use the character name and color above.")]
        public string speaker;
        public Color speakerColor = Color.white;
        [TextArea(2, 5)] public string text;
        [Tooltip("-2 continues to the next line. -1 ends the conversation. -3 ends it and disables future conversations. Other values are zero-based line indices.")]
        public int nextLine = -2;
        public Choice[] choices;
        [Tooltip("Queued when the player reaches this line and granted when the conversation closes.")]
        public Reward[] rewards;
    }

    [Serializable]
    public sealed class Choice
    {
        public string text;
        [Tooltip("Zero-based line index. Use -1 to end the conversation or -3 to end it and disable future conversations with this character.")]
        public int nextLine = -1;
        [Tooltip("Queued when the player selects this reply and granted when the conversation closes.")]
        public Reward[] rewards;
    }

    public enum RewardType { Ammo, MachineGun, UnlockMagic }

    [Serializable]
    public sealed class Reward
    {
        public RewardType type;
        [Min(1)] public int ammoAmount = 10;
        [Min(0), Tooltip("Zero-based index in the player's Magic Data Array.")]
        public int magicIndex;
        [Tooltip("Allow this reward to be earned more than once from this character.")]
        public bool repeatable;

        internal bool Grant(PlayerMovement2D player)
        {
            switch (type)
            {
                case RewardType.Ammo:
                    player.ammo += Mathf.Max(1, ammoAmount);
                    return true;
                case RewardType.MachineGun:
                    player.machinegunPowerup();
                    return true;
                case RewardType.UnlockMagic:
                    return player.UnlockMagic(magicIndex);
                default:
                    return false;
            }
        }
    }

    [SerializeField] private string characterName;
    [SerializeField] private Color characterColor = new Color32(247, 201, 131, 255);
    [SerializeField, Min(0.1f)] private float interactionRadius = 2f;
    [SerializeField, Tooltip("Optional camera focus point. Defaults to the character's transform.")]
    private Transform cameraFocus;
    [SerializeField] private Line[] lines;

    private static readonly List<DialogueInteractable> Active = new List<DialogueInteractable>();
    private readonly HashSet<Reward> claimedRewards = new HashSet<Reward>();
    private bool dialogueClosedPermanently;

    internal string CharacterName => string.IsNullOrWhiteSpace(characterName) ? gameObject.name : characterName;
    internal Color CharacterColor => characterColor;
    internal Transform CameraFocus => cameraFocus != null ? cameraFocus : transform;
    internal void DisableFutureConversations() => dialogueClosedPermanently = true;

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    internal Line GetLine(int index) =>
        lines != null && index >= 0 && index < lines.Length ? lines[index] : null;

    internal void GrantRewards(Reward[] rewards, PlayerMovement2D player)
    {
        if (rewards == null)
            return;

        foreach (var reward in rewards)
        {
            if (reward == null || (!reward.repeatable && claimedRewards.Contains(reward)))
                continue;

            if (reward.Grant(player) && !reward.repeatable)
                claimedRewards.Add(reward);
        }
    }

    internal bool IsNearby(Vector2 position) =>
        !dialogueClosedPermanently && isActiveAndEnabled &&
        ((Vector2)transform.position - position).sqrMagnitude <= interactionRadius * interactionRadius;

    internal static DialogueInteractable FindNearest(Vector2 position)
    {
        DialogueInteractable nearest = null;
        float distanceSquared = float.PositiveInfinity;
        foreach (var candidate in Active)
        {
            if (candidate.GetLine(0) == null || !candidate.IsNearby(position))
                continue;

            float candidateDistance = ((Vector2)candidate.transform.position - position).sqrMagnitude;
            if (candidateDistance < distanceSquared)
            {
                nearest = candidate;
                distanceSquared = candidateDistance;
            }
        }
        return nearest;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = characterColor;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
