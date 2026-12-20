using System.Collections.Generic;
using UnityEngine;

public class cameraFollow : MonoBehaviour
{
    public Transform player;
    [SerializeField, Tooltip("Hold the authored camera height until the player first jumps.")]
    private bool holdStartingHeightUntilJump = true;
    [SerializeField, Tooltip("Ease horizontally toward the player.")]
    private bool horizontalDrift;
    [SerializeField, Min(0.01f)] private float horizontalSmoothTime = 0.01f;
    [Min(0), Tooltip("Maximum vertical dead zone in world units.")]
    public int threshold = 15;
    [SerializeField, Range(0f, 0.65f)] private float verticalDeadZone = 0.32f;
    [SerializeField, Min(0.01f)] private float verticalSmoothTime = 0.2f;
    [SerializeField, Min(0.01f)] private float dialogueBlendTime = 0.28f;
    [SerializeField, Range(-0.36f, 0.36f), Tooltip("Normal vertical framing as a fraction of the view's half-height. Negative places the player higher on screen.")]
    private float verticalFramingOffset = 0.05f;
    [SerializeField, Range(0f, 0.2f)] private float jumpZoom = 0.07f;
    [SerializeField, Range(0f, 0.4f)] private float grabZoom = 0.16f;

    private readonly List<CameraSizeVolume> sizeVolumes = new List<CameraSizeVolume>();
    private Camera followCamera;
    private PlayerMovement2D playerMovement;
    private Rigidbody2D playerBody;
    private float defaultSize;
    private float baseSize;
    private float sizeVelocity;
    private float jumpBlend;
    private float jumpVelocity;
    private float grabBlend;
    private float grabZoomVelocity;
    private bool jumping;
    private float followY;
    private float followVelocity;
    private float followX;
    private float horizontalVelocity;
    private Vector2 previousPlayerPosition;
    private bool snapPending;
    private bool zoomInitialized;
    private bool verticalFollowStarted;
    private Transform dialogueTarget;
    private Vector2 dialoguePosition;
    private float dialogueBlend;
    private float dialogueVelocity;

    private void Awake()
    {
        followCamera = GetComponent<Camera>();
        defaultSize = followCamera != null ? followCamera.orthographicSize : 5f;
        baseSize = defaultSize;
        followY = transform.position.y;
        if (player != null)
        {
            followX = player.position.x;
            playerMovement = player.GetComponent<PlayerMovement2D>();
            playerBody = player.GetComponent<Rigidbody2D>();
            previousPlayerPosition = player.position;
        }
    }

    internal void RegisterSizeVolume(CameraSizeVolume volume) => sizeVolumes.Add(volume);
    internal void UnregisterSizeVolume(CameraSizeVolume volume) => sizeVolumes.Remove(volume);
    internal void BeginJump()
    {
        verticalFollowStarted = true;
        jumping = true;
    }

    private float UpdateZoom(Vector2 position, bool snap)
    {
        bool grabbed = playerMovement != null && playerMovement.IsGrabbed;
        if (grabbed)
            jumping = false;

        float targetSize = defaultSize;
        float smoothTime = 0.25f;
        float strongestBlend = -1f;
        foreach (var volume in sizeVolumes)
        {
            float blend = volume.GetBlend(position);
            if (blend <= strongestBlend)
                continue;

            strongestBlend = blend;
            targetSize = Mathf.Lerp(volume.defaultSize, volume.targetSize, blend);
            smoothTime = volume.smoothTime;
        }

        if (snap || !zoomInitialized)
        {
            zoomInitialized = true;
            baseSize = targetSize;
            sizeVelocity = 0f;
            jumpBlend = 0f;
            jumpVelocity = 0f;
            if (snap)
                jumping = false;
        }
        else
        {
            baseSize = Mathf.SmoothDamp(baseSize, targetSize, ref sizeVelocity, smoothTime);
            if (jumping && playerMovement != null && playerMovement.isGrounded &&
                (playerBody == null || playerBody.linearVelocity.y <= 0.1f))
                jumping = false;

            jumpBlend = Mathf.SmoothDamp(jumpBlend, jumping && dialogueTarget == null ? 1f : 0f,
                ref jumpVelocity, jumping ? 0.18f : 0.28f);
        }

        grabBlend = Mathf.SmoothDamp(grabBlend, grabbed ? 1f : 0f,
            ref grabZoomVelocity, grabbed ? 0.16f : 0.28f);
        float size = baseSize * (1f + jumpZoom * jumpBlend - grabZoom * grabBlend);
        if (followCamera != null)
            followCamera.orthographicSize = size;
        return size;
    }

    internal void SetDialogueTarget(Transform target)
    {
        dialogueTarget = target;
    }

    internal void SnapToPlayer()
    {
        snapPending = true;
    }

    private void LateUpdate()
    {
        if (player == null || Time.deltaTime <= 0f)
            return;

        Vector2 playerPosition = player.position;
        Vector2 travel = playerPosition - previousPlayerPosition;
        previousPlayerPosition = playerPosition;
        float halfWidth = baseSize * (followCamera != null ? followCamera.aspect : 1f);
        bool snap = snapPending || Mathf.Abs(travel.x) >= halfWidth || Mathf.Abs(travel.y) >= baseSize;
        float halfHeight = UpdateZoom(playerPosition, snap);
        // Keep a screen-space margin for the player's sprite, even when zooming or moving quickly.
        float safeRange = halfHeight * 0.72f;
        float deadZone = Mathf.Min(threshold, halfHeight * verticalDeadZone);
        float playerY = playerPosition.y;
        float preferredY = playerY + halfHeight * verticalFramingOffset;
        bool trackVertically = !holdStartingHeightUntilJump || verticalFollowStarted;
        if (snap)
        {
            snapPending = false;
            followY = trackVertically ? preferredY : followY + travel.y;
            followX = playerPosition.x;
            horizontalVelocity = 0f;
            followVelocity = 0f;
            dialogueBlend = 0f;
            dialogueVelocity = 0f;
            transform.position = new Vector3(playerPosition.x, followY, transform.position.z);
            return;
        }

        if (trackVertically)
        {
            float targetY = Mathf.Clamp(followY, preferredY - deadZone, preferredY + deadZone);
            followY = Mathf.SmoothDamp(followY, targetY, ref followVelocity, verticalSmoothTime);

            float visibleY = Mathf.Clamp(followY, playerY - safeRange, playerY + safeRange);
            if (visibleY != followY)
            {
                followY = visibleY;
                followVelocity = 0f;
            }
        }

        if (dialogueTarget != null)
        {
            dialoguePosition = dialogueTarget.position;
            // Leave room under the speaker for the bottom-aligned dialogue panel.
            dialoguePosition.y -= halfHeight * 0.34f;
        }
        dialogueBlend = Mathf.SmoothDamp(dialogueBlend, dialogueTarget != null ? 1f : 0f,
            ref dialogueVelocity, dialogueBlendTime);

        if (horizontalDrift)
            followX = Mathf.SmoothDamp(followX, playerPosition.x, ref horizontalVelocity, horizontalSmoothTime);
        else
        {
            followX = playerPosition.x;
            horizontalVelocity = 0f;
        }

        var normalPosition = new Vector2(followX, followY);
        Vector2 position = Vector2.Lerp(normalPosition, dialoguePosition, dialogueBlend);
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }
}
