using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class CameraSizeVolume : MonoBehaviour
{
    public Camera targetCamera;

    [Header("Camera")]
    public float targetSize = 3f;
    public float defaultSize = 5f;

    [Header("Blend")]
    public float blendDistance = 3f;

    private BoxCollider2D box;
    public float smoothTime = 0.25f;

    private float velocity;
    private cameraFollow follow;

    void Awake()
    {
        box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;

    }

    void OnEnable()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        follow = targetCamera != null ? targetCamera.GetComponent<cameraFollow>() : null;
        if (follow != null)
            follow.RegisterSizeVolume(this);
    }

    void OnDisable()
    {
        if (follow != null)
            follow.UnregisterSizeVolume(this);
    }

    internal float GetBlend(Vector2 position)
    {
        Bounds bounds = box.bounds;
        var sample = new Vector3(position.x, position.y, bounds.center.z);
        float distance = Vector2.Distance(position, bounds.ClosestPoint(sample));
        return distance <= 0f ? 1f : Mathf.Clamp01(1f - distance / Mathf.Max(0.001f, blendDistance));
    }

    void Update()
    {
        if (targetCamera == null || (follow != null && follow.isActiveAndEnabled))
            return;

        float desired = Mathf.Lerp(defaultSize, targetSize, GetBlend(targetCamera.transform.position));
        targetCamera.orthographicSize =
            Mathf.SmoothDamp(
                targetCamera.orthographicSize,
                desired,
                ref velocity,
                smoothTime);
        }
}
