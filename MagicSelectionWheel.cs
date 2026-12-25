using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class MagicSelectionWheel
{
    private const float InnerRadius = 81f;
    private const float OuterRadius = 238f;
    private const float IconRadius = 157f;
    private const float Slowdown = 0.2f;

    private readonly PlayerMovement2D player;
    private Canvas canvas;
    private RectTransform plate;
    private TMP_Text label;
    private TMP_Text heading;
    private TMP_Text controls;
    private Image backdrop;
    private MagicWheelSector wheelBase;
    private MagicWheelSector[] sectors;
    private UnityEngine.UI.Image[] icons;
    private Outline[] iconOutlines;
    private bool open;
    private bool waitForRelease;
    private int focused;
    private float previousScale;
    private float wheelScale;
    private float previousStep;

    public bool IsOpen => open;

    public MagicSelectionWheel(PlayerMovement2D player)
    {
        this.player = player;
    }

    public bool Update(InputAction action, InputManager input)
    {
        bool held = action.IsPressed();
        if (waitForRelease)
        {
            waitForRelease = held;
            return false;
        }

        bool available = Time.timeScale > 0f && !player.dead && !player.dynamicallyMovingX;
        if (open && !available)
        {
            Close();
            waitForRelease = held;
            return true;
        }

        if (!open)
        {
            if (!held || !available)
                return false;
            Open();
        }

        if (!held)
        {
            Select(focused);
            Close();
            return true;
        }

        if (input.Move.sqrMagnitude >= 0.25f)
            focused = SectorAt(input.Move);

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            input.ConsumeFire();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                plate, mouse.position.ReadValue(), null, out Vector2 point);
            float radius = point.magnitude;
            if (radius >= InnerRadius && radius <= OuterRadius)
            {
                focused = SectorAt(point);
                if (Select(focused))
                {
                    Close();
                    waitForRelease = true;
                    return true;
                }
            }
        }

        Refresh();
        return true;
    }

    private float Slice => 360f / sectors.Length;
    private float FirstAngle => sectors.Length == 2 ? 0f : 90f;

    private int SectorAt(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        return Mathf.FloorToInt(Mathf.Repeat(FirstAngle - angle + Slice / 2f, 360f) / Slice);
    }

    private bool Select(int index)
    {
        if (index < 0 || index >= player.magicDataArray.Length ||
            player.magicDataArray[index] is not { unlocked: true })
            return false;

        player.magicIndex = index;
        return true;
    }

    private void Open()
    {
        if (canvas == null)
            Build();

        focused = player.magicIndex;
        canvas.gameObject.SetActive(true);
        previousScale = Time.timeScale;
        previousStep = Time.fixedDeltaTime;
        wheelScale = previousScale * Slowdown;
        Time.timeScale = wheelScale;
        Time.fixedDeltaTime = previousStep * Slowdown;
        open = true;
    }

    public void Close()
    {
        if (!open)
            return;

        open = false;
        if (canvas != null)
            canvas.gameObject.SetActive(false);
        if (Time.timeScale == wheelScale)
            Time.timeScale = previousScale;
        Time.fixedDeltaTime = previousStep;
    }

    public void Dispose()
    {
        Close();
        if (canvas != null)
            Object.Destroy(canvas.gameObject);
    }

    private void Refresh()
    {
        backdrop.color = player.MagicWheelBackdropColor;
        wheelBase.color = player.MagicWheelBaseColor;
        label.color = heading.color = controls.color = player.MagicWheelTextColor;
        for (int i = 0; i < sectors.Length; i++)
        {
            var spell = player.magicDataArray[i];
            bool unlocked = spell is { unlocked: true };
            bool selected = unlocked && i == focused;
            sectors[i].color = unlocked ? (selected ? player.MagicWheelHighlightColor : player.MagicWheelSlotColor) : player.MagicWheelLockedColor;
            icons[i].sprite = spell?.icon;
            icons[i].enabled = icons[i].sprite != null;
            icons[i].color = unlocked ? (selected ? Color.white : new Color(0.8f, 0.8f, 0.8f)) : Color.black;
            icons[i].rectTransform.localScale = Vector3.one * (selected ? 1.15f : 1f);
            iconOutlines[i].effectColor = player.MagicWheelIconOutlineColor;
            iconOutlines[i].enabled = selected;
        }

        var highlighted = focused >= 0 && focused < sectors.Length ? player.magicDataArray[focused] : null;
        label.text = highlighted is { unlocked: true }
            ? highlighted.displayName + "\n<size=70%>" + highlighted.magicCost + " magic</size>"
            : highlighted != null ? "Locked" : "Choose magic";
    }

    private void Build()
    {
        var overlay = new GameObject("Magic Selection Wheel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(overlay, player.gameObject.scene);
        canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        backdrop = Create<UnityEngine.UI.Image>("Backdrop", overlay.transform, Vector2.zero, Vector2.zero);
        backdrop.rectTransform.anchorMin = Vector2.zero;
        backdrop.rectTransform.anchorMax = Vector2.one;
        backdrop.rectTransform.sizeDelta = Vector2.zero;

        plate = Rect("Wheel", overlay.transform, new Vector2(480, 480), Vector2.zero);
        sectors = new MagicWheelSector[player.magicDataArray.Length];
        icons = new UnityEngine.UI.Image[sectors.Length];
        iconOutlines = new Outline[sectors.Length];
        var frame = Create<RawImage>("Wheel Outline", plate, Vector2.one * 522f, Vector2.zero);
        frame.texture = player.MagicWheelOutline != null
            ? player.MagicWheelOutline
            : Resources.Load<Texture2D>("MagicWheelOutline");
        frame.enabled = frame.texture != null;
        wheelBase = AddSector("Base", 0f, 360f, 0f, OuterRadius);

        for (int i = 0; i < sectors.Length; i++)
        {
            float angle = FirstAngle - Slice * i;
            sectors[i] = AddSector($"Slot {i + 1}", angle, Slice - Mathf.Min(2f, Slice / 5f),
                InnerRadius, OuterRadius - 4f);
            float radians = angle * Mathf.Deg2Rad;
            Vector2 center = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * IconRadius;
            float iconSize = Mathf.Min(116f, IconRadius * Mathf.Sin(Mathf.Min(Slice / 2f, 90f) * Mathf.Deg2Rad));
            icons[i] = Create<UnityEngine.UI.Image>($"Icon {i + 1}", plate, Vector2.one * iconSize, center);
            icons[i].preserveAspect = true;
            iconOutlines[i] = icons[i].gameObject.AddComponent<Outline>();
            iconOutlines[i].effectDistance = new Vector2(2f, 2f);
            iconOutlines[i].enabled = false;
        }

        label = AddText("Selection", new Vector2(147, 110), Vector2.zero, 21);
        label.enableAutoSizing = true;
        label.fontSizeMin = 14;
        label.fontSizeMax = 21;
        heading = AddText("Heading", new Vector2(360, 44), new Vector2(0, 277), 28);
        heading.text = "MAGIC";
        controls = AddText("Controls", new Vector2(560, 32), new Vector2(0, -274), 18);
        controls.text =
            "Aim and release, or click a spell";
    }

    private TMP_Text AddText(string name, Vector2 size, Vector2 position, float fontSize)
    {
        var text = Create<TextMeshProUGUI>(name, plate, size, position);
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = fontSize;
        return text;
    }

    private MagicWheelSector AddSector(string name, float angle, float sweep, float inner, float outer)
    {
        var rect = Rect(name, plate, Vector2.one * outer * 4f, Vector2.zero);
        rect.gameObject.AddComponent<CanvasRenderer>();
        var sector = rect.gameObject.AddComponent<MagicWheelSector>();
        sector.raycastTarget = false;
        sector.Configure(angle, sweep, inner, outer);
        return sector;
    }

    private static T Create<T>(string name, Transform parent, Vector2 size, Vector2 position) where T : Graphic
    {
        var graphic = Rect(name, parent, size, position).gameObject.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }
}

internal sealed class MagicWheelSector : MaskableGraphic
{
    private float angle;
    private float sweep;
    private float inner;
    private float outer;

    public void Configure(float angle, float sweep, float inner, float outer)
    {
        this.angle = angle;
        this.sweep = sweep;
        this.inner = inner;
        this.outer = outer;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        int steps = Mathf.Max(1, Mathf.CeilToInt(sweep / 4f));
        for (int i = 0; i <= steps; i++)
        {
            float radians = (angle - sweep / 2f + sweep * i / steps) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            vertices.AddVert(direction * inner, color, Vector2.zero);
            vertices.AddVert(direction * outer, color, Vector2.zero);
            if (i == 0)
                continue;

            int index = i * 2;
            vertices.AddTriangle(index - 2, index, index - 1);
            vertices.AddTriangle(index - 1, index, index + 1);
        }
    }
}
