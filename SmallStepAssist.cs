using UnityEngine;

internal static class SmallStepAssist
{
    private static readonly RaycastHit2D[] Hits = new RaycastHit2D[1];
    private static readonly Collider2D[] Overlaps = new Collider2D[1];

    public static void TryStep(Rigidbody2D body, Collider2D collider, float walkVelocity,
        LayerMask layers, float maxHeight, float probeForward, float skin)
    {
        if (collider == null || !collider.enabled || Mathf.Abs(walkVelocity) < 0.001f ||
            maxHeight <= 0f || body.linearVelocity.y > 0.1f)
            return;

        Bounds bounds = collider.bounds;
        skin = Mathf.Max(0.005f, skin);
        float direction = Mathf.Sign(walkVelocity);
        float edge = bounds.center.x + direction * bounds.extents.x;
        float near = Mathf.Min(0.01f, skin);
        float reach = Mathf.Max(near, Mathf.Min(probeForward,
            Mathf.Abs(walkVelocity) * Time.fixedDeltaTime + near));
        var solid = new ContactFilter2D { useTriggers = false };
        solid.SetLayerMask(layers);
        var floor = solid;
        floor.SetNormalAngle(50f, 130f);

        // Compare floor surfaces so the collider's contact skin does not hide tiny rises.
        float feet = bounds.min.y;
        float support = feet;
        if (Physics2D.Raycast(new Vector2(edge - direction * skin, feet + skin * 2f),
                Vector2.down, floor, Hits, skin * 3f) > 0)
            support = Hits[0].point.y;

        float probeY = Mathf.Max(support, feet) + maxHeight + skin;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            float advance = attempt == 0 ? near : reach;
            var origin = new Vector2(edge + direction * advance, probeY);
            if (Physics2D.Raycast(origin, Vector2.down, floor, Hits, probeY - feet + skin) == 0)
                continue;

            float top = Hits[0].point.y;
            float rise = top - support;
            float lift = top - feet + skin;
            if (rise < 0.0005f || rise > maxHeight || lift <= 0f)
                continue;

            Vector2 center = bounds.center;
            Vector2 raised = center + Vector2.up * lift;
            Vector2 forward = Vector2.right * direction;
            var size = new Vector2(Mathf.Max(0.001f, bounds.size.x - 2f * skin),
                Mathf.Max(0.001f, bounds.size.y - 2f * skin));
            if (Physics2D.BoxCast(center, size, 0f, Vector2.up, solid, Hits, lift) > 0 ||
                Physics2D.BoxCast(raised, size, 0f, forward, solid, Hits, advance) > 0 ||
                Physics2D.OverlapBox(raised + forward * advance, size, 0f, solid, Overlaps) > 0)
                continue;

            body.position += Vector2.up * lift + forward * advance;
            body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
            return;
        }
    }
}
