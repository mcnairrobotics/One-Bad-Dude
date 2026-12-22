using UnityEngine;

internal sealed class AirborneUnstick
{
    private const float StuckTime = 0.10f;
    private const float StationarySpeed = 0.25f;
    private const float PushTime = 0.12f;
    private const float PushSpeed = 2f;
    private static readonly ContactPoint2D[] Contacts = new ContactPoint2D[16];

    private Vector2 previousPosition;
    private bool hasPreviousPosition;
    private float stationaryTime;
    private float pushRemaining;
    private int direction;

    public void Reset()
    {
        hasPreviousPosition = false;
        stationaryTime = 0f;
        pushRemaining = 0f;
        direction = 0;
    }

    // Run before air movement so steering cannot immediately cancel the brief push.
    public bool TryPush(Rigidbody2D body, Collider2D shape, LayerMask surfaces)
    {
        if (shape == null || !shape.enabled || body.bodyType != RigidbodyType2D.Dynamic)
        {
            Reset();
            return false;
        }

        float dt = Time.fixedDeltaTime;
        Vector2 position = body.position;
        bool stationary = hasPreviousPosition &&
            (position - previousPosition).sqrMagnitude <= Mathf.Pow(StationarySpeed * dt, 2f);
        hasPreviousPosition = true;
        previousPosition = position;

        if (pushRemaining > 0f)
        {
            pushRemaining -= dt;
            body.linearVelocity = new Vector2(direction * PushSpeed, Mathf.Min(-0.6f, body.linearVelocity.y));
            return true;
        }

        int away = stationary ? GetContactDirection(body, shape, surfaces) : 0;
        if (away == 0 || away != direction)
            stationaryTime = 0f;
        direction = away;
        if (away == 0)
            return false;

        stationaryTime += dt;
        if (stationaryTime < StuckTime)
            return false;

        stationaryTime = 0f;
        pushRemaining = Mathf.Max(0f, PushTime - dt);
        body.linearVelocity = new Vector2(direction * PushSpeed, Mathf.Min(-0.6f, body.linearVelocity.y));
        return true;
    }

    private static int GetContactDirection(Rigidbody2D body, Collider2D shape, LayerMask surfaces)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(surfaces);
        int count = body.GetContacts(filter, Contacts);
        Bounds bounds = shape.bounds;
        int side = 0;
        int edge = 0;
        bool sideOnLeft = false;
        bool sideOnRight = false;
        bool supportedAtCenter = false;
        for (int i = 0; i < count; i++)
        {
            var contact = Contacts[i];
            if (Mathf.Abs(contact.normal.x) >= 0.65f)
            {
                side = contact.normal.x > 0f ? 1 : -1;
                sideOnLeft |= side > 0;
                sideOnRight |= side < 0;
            }
            else if (contact.normal.y >= 0.65f)
            {
                float offset = bounds.center.x - contact.point.x;
                if (Mathf.Abs(offset) >= bounds.extents.x * 0.65f)
                    edge = offset > 0f ? 1 : -1;
                else
                    supportedAtCenter = true;
            }
        }

        if (sideOnLeft && sideOnRight || supportedAtCenter)
            return 0;
        return side != 0 ? side : edge;
    }
}
