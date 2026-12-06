using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class BikeCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 followStrength = new Vector2(0.14f, 0.08f);
    [SerializeField] private Vector2 maxOffset = new Vector2(0.7f, 0.25f);
    [SerializeField, Min(0.01f)] private float smoothTime = 0.22f;

    private Vector3 startingPosition;
    private Vector2 startingTargetPosition;
    private Vector2 offset;
    private Vector2 velocity;

    private void Start()
    {
        startingPosition = transform.localPosition;
        if (target != null)
            startingTargetPosition = GetTargetPosition();
    }

    private void LateUpdate()
    {
        if (target == null || Time.deltaTime <= 0f)
            return;

        Vector2 desired = Vector2.Scale(GetTargetPosition() - startingTargetPosition, followStrength);
        desired.x = Mathf.Clamp(desired.x, -maxOffset.x, maxOffset.x);
        desired.y = Mathf.Clamp(desired.y, -maxOffset.y, maxOffset.y);
        offset = Vector2.SmoothDamp(offset, desired, ref velocity, smoothTime);
        transform.localPosition = startingPosition + (Vector3)offset;
    }

    private Vector2 GetTargetPosition()
    {
        Transform cameraParent = transform.parent;
        return cameraParent != null ? cameraParent.InverseTransformPoint(target.position) : target.position;
    }
}
