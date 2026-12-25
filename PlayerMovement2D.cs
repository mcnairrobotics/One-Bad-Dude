using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.Rendering;
using Unity.VisualScripting;

public class PlayerMovement2D : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float jumpForce = 12f;
    [Range(0f, 1f)] public float airControlFactor = 0.3f; // how much control in the air

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;
    public LayerMask groundLayerSolid;
    public bool idling;

    private Rigidbody2D rb;
    private Animator animator;
    [HideInInspector]
    public bool isGrounded;
    private bool cantDrop;
    private float moveInput;
    public bool canMove;
    private float upDownInput;
    public bool justGotOffGround;
    private bool facingRight = true;
    public bool dead;
    private AudioSource audio;
    public AudioClip[] clips;
    public int ammo;
    private int clipAmmo;
    public int clipSize;
    public TMPro.TMP_Text ammoText;
    public Transform firePoint;
    public GameObject bulletPrefab;
    public int health = 3;
    public GameObject[] healthIcons;
    public GameObject[] magicIcons;
    public LocalizedText signText;
    public GameObject StatScreen;
    private int shotsTaken = 0;
    public int Keys = 0;
    public int kills = 0;
    public string[] ranks = { "Peaceful", "Self Defense",  "Survivor", "Killer", "Viscious Killer!", "Utter Terror!", "COMPLETE ANIMAL!", "Unstoppable"};
    public string[] timeRanks = { "Lightning Fast", "Swift", "Quick", "Average", "Cautious", "Slow" };
    public TMPro.TMP_Text shotsText;
    public TMPro.TMP_Text killsText;
    public TMPro.TMP_Text timeText;
    public TMPro.TMP_Text timeText2;
    public bool Melee;
    bool canBeHit = true;
    public TMPro.TMP_Text ranksText;
    private SpriteRenderer sr;
    public Color hitColor;
    private Color normalColor;
    public Camera cam;
    public Animator bikeAnim;
    public GameObject uiKey;
    public GameObject flash;
    public bool Invulnerable = false;
    [Header ("Magic Settings")]
    public int magic = 6;
    public int maxMagic = 10;
    public Slider magicSlider;
    public int magicIndex = 0;
    [Header("Magic Wheel Appearance")]
    [SerializeField] private Color magicWheelBackdropColor = new Color(0.03f, 0.02f, 0.05f, 0.62f);
    [SerializeField] private Color magicWheelBaseColor = new Color32(13, 10, 17, 120);
    [SerializeField] private Color magicWheelSlotColor = new Color32(46, 29, 58, 165);
    [SerializeField] private Color magicWheelHighlightColor = new Color32(0, 255, 129, 160);
    [SerializeField] private Color magicWheelLockedColor = new Color32(13, 10, 17, 120);
    [SerializeField] private Color magicWheelTextColor = new Color32(250, 212, 156, 255);
    [SerializeField] private Color magicWheelIconOutlineColor = new Color32(250, 212, 156, 255);
    internal Color MagicWheelBackdropColor => magicWheelBackdropColor;
    internal Color MagicWheelBaseColor => magicWheelBaseColor;
    internal Color MagicWheelSlotColor => magicWheelSlotColor;
    internal Color MagicWheelHighlightColor => magicWheelHighlightColor;
    internal Color MagicWheelLockedColor => magicWheelLockedColor;
    internal Color MagicWheelTextColor => magicWheelTextColor;
    internal Color MagicWheelIconOutlineColor => magicWheelIconOutlineColor;
    [SerializeField] private Texture2D magicWheelOutline;
    internal Texture2D MagicWheelOutline => magicWheelOutline;
    [System.Serializable]
    public class MagicData
    {
        public string displayName;
        public string animTriggerName;
        public Sprite icon;

        [Header("Usage")]
        public int magicCost = 2;
        public bool unlocked = false;

        [Header("Additional Settings")]
        public float cooldown = 0f;
        public AudioClip activationSound;
    }
    public MagicData[] magicDataArray;
    public bool machinegunMode = false;
    public bool waitTillNextFire = false;
    [SerializeField]
    private RuntimeAnimatorController standardController;
    [SerializeField]
    private RuntimeAnimatorController machinegunController;
    private InputManager input;
    private InputAction magicWheelAction;
    private PlayerInput playerInput;
    private MagicUnlockHint magicUnlockHint;
    private MagicSelectionWheel magicWheel;
    [Header("Dialogue UI")]
    [SerializeField] private DialogueView dialogueViewPrefab;
    private DialogueSession dialogue;
    private MagicData castingMagic;
    public Animator unlockMagicAnim;
    public Image UnlockImage;
    public TMPro.TMP_Text magicText;
    [Header("Step Assist")]
    public float maxStepHeight = 0.25f;
    public float stepProbeForward = 0.08f;
    public float stepSkin = 0.02f;
    [Header("Vault")]
    [SerializeField, Min(0f)] private float maxVaultHeight = 3.5f;
    [SerializeField, Min(0.01f)] private float vaultReach = 0.45f;
    [SerializeField, Min(0.05f)] private float vaultDuration = 0.333f;
    private static readonly int VaultAnimation = Animator.StringToHash("Base Layer.VaultOver");
    private readonly RaycastHit2D[] vaultHits = new RaycastHit2D[16];
    private Collider2D vaultObstacle;
    private bool vaulting;
    private float vaultElapsed;
    private float gravityBeforeVault;
    private RigidbodyInterpolation2D interpolationBeforeVault;
    private Vector2 vaultStart;
    private Vector2 vaultEnd;
    private Vector2 vaultBodyOffset;
    private Vector2 vaultBodySize;
    private Vector2 vaultStandingOffset;
    private Vector2 vaultStandingSize;
    private Vector2 vaultSafePosition;
    private readonly Collider2D[] vaultOverlaps = new Collider2D[16];
    private ContactFilter2D vaultFilter;
    public bool dynamicallyMovingX = false;
    public Image magicIcon;

    private Collider2D playerCollider;
    private Door hidingDoor;
    private readonly System.Collections.Generic.List<Renderer> doorHiddenRenderers = new();
    private bool simulatedBeforeDoor;
    private float doorSafetyUntil;
    private bool finishingLevel;
    internal bool IsInsideDoor => hidingDoor != null;
    internal Vector2 DoorMovement => input != null && input.Move.sqrMagnitude > 0.01f
        ? input.Move
        : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    internal bool CanBeTargetedByEnemies => isActiveAndEnabled && !BlocksEnemyDamage && Time.time >= doorSafetyUntil;
    private bool BlocksEnemyDamage => dead || IsInsideDoor || finishingLevel ||
        (animator != null && (IsFinishAnimation(animator.GetCurrentAnimatorStateInfo(0)) ||
         (animator.IsInTransition(0) && IsFinishAnimation(animator.GetNextAnimatorStateInfo(0)))));

    private static bool IsFinishAnimation(AnimatorStateInfo state) =>
        state.IsName("PlayerDisappear") || state.IsName("Win") || state.IsName("Win2");
    private readonly AirborneUnstick airborneUnstick = new AirborneUnstick();
    private Enemy grabber;
    private RigidbodyConstraints2D constraintsBeforeGrab;
    private int grabPressesRemaining;
    private bool playingGrabAnimation;
    private float grabTargetHeight;
    internal bool IsGrabbed => grabber != null;
    private readonly RaycastHit2D[] grabLiftHits = new RaycastHit2D[1];
    private static readonly int GrabbedAnimation = Animator.StringToHash("Base Layer.PlayerSquidGrabbed");
    private static readonly int IdleAnimation = Animator.StringToHash("Base Layer.Idle");
    private float startingTime;
    private int? finishTime;
    private bool waitingForBike;
    private bool winStarted;
    private static readonly int BikeHopOnAnimation = Animator.StringToHash("Base Layer.BikeHopOn");
    private bool tallJumpInProgress;
    private static readonly bool BlockTallJumpVaults = false;

    void Start()
    {
        input = GetComponent<InputManager>();
        playerInput = GetComponent<PlayerInput>();
        magicWheelAction = playerInput?.actions?.FindAction("Player/MagicWheel");
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        normalColor = sr.color;
        animator = GetComponent<Animator>();
        audio = gameObject.GetComponent<AudioSource>();
        clipAmmo = clipSize;
        if (CampaignInventory.Enabled)
        {
            ammo = CampaignInventory.Ammo;
            magic = CampaignInventory.Magic;
            clipAmmo = Mathf.Min(clipSize, ammo);
        }
        flash.SetActive(true);
        playerCollider = GetComponent<Collider2D>();
        signText.clearText();
        startingTime = Time.time;
    }
    public void PlayClip(int clipNum)
    {
        if (IsInsideDoor && clipNum != 1)
            return;

        if (clipNum == 0)
        {
            ammo -= 1;
            clipAmmo -= 1;
            shotsTaken += 1;
            GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
            Vector3 scale = bullet.transform.localScale;
            scale.x *= transform.localScale.x;
            bullet.transform.localScale = scale;
        }
        if (clipNum == 7)//eye power
        {
            magic -= (castingMagic ?? SelectedMagic)?.magicCost ?? 0;
            if (magic < 0)
                magic = 0;
            
        }
        if (clipNum == 9)//shadowkick
        {
            rb.linearVelocity = new Vector2(jumpForce * 4 * transform.localScale.x, 0);//jumpForce * 1.7f
            magic -= (castingMagic ?? SelectedMagic)?.magicCost ?? 0;
            if (magic < 0)
                magic = 0;

        }
        audio.PlayOneShot(clips[clipNum]);
    }

    void Update()
    {
        if (SharedGameMenu.BlocksGameplay)
        {
            input.ConsumeFire();
            input.ClearFrameInput();
            return;
        }

        if (IsInsideDoor)
        {
            if (input.ReloadPressed && Time.timeScale > 0f)
                ReloadWeapon(false);
            input.ConsumeFire();
            input.ClearFrameInput();
            return;
        }

        if (vaulting)
        {
            input.ConsumeFire();
            input.ClearFrameInput();
            return;
        }

        if (grabber != null)
        {
            grabPressesRemaining -= (input.FirePressed ? 1 : 0) + (input.JumpPressed ? 1 : 0) +
                (input.ReloadPressed ? 1 : 0) + (input.SpecialPressed ? 1 : 0);
            input.ConsumeFire();
            input.ClearFrameInput();
            if (dead || grabPressesRemaining <= 0)
                grabber.EndGrab();
            return;
        }

        if (dialogue == null)
            dialogue = new DialogueSession(this, dialogueViewPrefab);

        bool wheelHasInput = magicWheelAction?.IsPressed() == true || magicWheel?.IsOpen == true;
        bool dialogueHasInput = dialogue.Update(input, wheelHasInput);
        magicUnlockHint?.Update(magicWheelAction, playerInput?.currentControlScheme,
            dialogueHasInput || wheelHasInput || dead);
        if (dialogueHasInput)
        {
            moveInput = 0;
            upDownInput = 0;
            input.ConsumeFire();
            input.ClearFrameInput();
            return;
        }

        if (magicWheelAction != null && magicDataArray != null && magicDataArray.Length > 0)
        {
            magicWheel ??= new MagicSelectionWheel(this);
            if (magicWheel.Update(magicWheelAction, input))
            {
                moveInput = 0;
                upDownInput = 0;
                input.ClearFrameInput();
                return;
            }
        }
        if(Time.timeScale == 0.0f)
            return;
        AmmoUpdate();
        /**/
        if (dead) return;
        if (dynamicallyMovingX) return;
        // Input
        moveInput = input.Move.x;
        upDownInput = input.Move.y;
        animator.SetBool("Melee", Melee);
        animator.SetBool("Machinegun", machinegunMode);
        // Ground check
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        cantDrop = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayerSolid);
        if (isGrounded && rb.linearVelocity.y <= 0f)
            tallJumpInProgress = false;
        bool canVaultWithVerticalInput = BlockTallJumpVaults
            ? !tallJumpInProgress && Mathf.Approximately(upDownInput, 0f)
            : upDownInput >= 0f;
        if ((input.JumpHeld || input.JumpPressed) && canMove && canVaultWithVerticalInput &&
            Mathf.Abs(moveInput) >= 0.75f && TryBeginVault(Mathf.Sign(moveInput)))
        {
            input.ConsumeFire();
            input.ClearFrameInput();
            return;
        }

        // Jump
        if(input.FireHeld && machinegunMode && waitTillNextFire == false)
        {
            if(ammo < 0)
                ammo = 0;
            if(isGrounded || upDownInput < 0)
            {
                if ((ammo > 0 && clipAmmo > 0) || Melee == true)
                {
                    animator.SetBool("Melee", Melee);
                    animator.SetTrigger("Shooting");
                }
                else
                {
                    revertToPistol();
                    //PlayClip(2);
                }
            }
            
        }
        if (input.FirePressed && isGrounded && !machinegunMode)
        {
            if(ammo < 0)
                ammo = 0;
            if ((ammo > 0 && clipAmmo > 0) || Melee == true)
            {
                animator.SetBool("Melee", Melee);
                animator.SetTrigger("Shooting");
            }
            else
            {
                PlayClip(2);
            }
            // moveInput = 0;
        }
        else if (input.SpecialPressed && (isGrounded || magicIndex == 1) &&
                 SelectedMagic is { unlocked: true } spell && magic >= spell.magicCost && canMove)
        {
            castingMagic = spell;
            animator.SetTrigger(spell.animTriggerName);
        }
        else if (input.ReloadPressed && isGrounded && !machinegunMode)//reload
        {
            ReloadWeapon(true);
        }
        else if (input.JumpPressed && isGrounded)
        {
            animator.ResetTrigger("JumpKick");
            audio.PlayOneShot(clips[4]);
            if (moveInput == 0 && upDownInput > 0)
            {
                tallJumpInProgress = true;
                rb.linearVelocity = new Vector2(0, jumpForce * 1.7f);
            }
            else if (moveInput == 0 && upDownInput < 0 && !cantDrop)
            {
                //dip through platform
                groundLayer &= ~(1 << 6);
                gameObject.GetComponent<BoxCollider2D>().enabled = false;
                rb.linearVelocity = new Vector2(0, -jumpForce * 1.7f);
                Invoke("resetLayer", 0.15f);
            }
            else
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 1.2f);

            if (rb.linearVelocity.y > 0f && cam != null && cam.TryGetComponent<cameraFollow>(out var follow))
                follow.BeginJump();
        }
        else if (input.FirePressed && !isGrounded)//jump kick
        {
            if (!facingRight && moveInput > 0) Flip();
            else if (facingRight && moveInput < 0) Flip();
            if ((ammo > 0 && clipAmmo > 0) && upDownInput < 0)
            {
                animator.SetTrigger("Shooting");
            }
            else
            {
                animator.SetTrigger("JumpKick");
                rb.linearVelocity = new Vector2(jumpForce*2*transform.localScale.x, -jumpForce * 1.7f);
            }
            
        }

        // Flip sprite only when on ground
        if (isGrounded)
        {
            if (justGotOffGround)
            {
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y * 0.7f);
                groundLayer |= (1 << 6);
                gameObject.GetComponent<BoxCollider2D>().enabled = true;
                justGotOffGround = false;
            }
            if (!facingRight && moveInput > 0) Flip();
            else if (facingRight && moveInput < 0) Flip();
        }
        else
        {
            justGotOffGround = true;
        }

        // Animator parameters
        animator.SetFloat("Speed", Mathf.Abs(moveInput));
        animator.SetBool("isGrounded", isGrounded);
        animator.SetFloat("yVelocity", rb.linearVelocity.y);
        animator.SetFloat("Ducking", upDownInput * -1);
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        // Check if animator is currently in the "Idle" state
        bool isIdle = stateInfo.IsName("Idle");
        // Check if animator is NOT transitioning
        bool isNotTransitioning = !animator.IsInTransition(0);
        if (isIdle && isNotTransitioning)
        {
            idling = true;
        }
        else
        {
            idling = false;
        }
        input.ClearFrameInput();
    }

    private MagicData SelectedMagic => GetMagic(magicIndex);

    private MagicData GetMagic(int index) =>
        magicDataArray != null && index >= 0 && index < magicDataArray.Length
            ? magicDataArray[index]
            : null;

    public bool UnlockMagic(int index)
    {
        var spell = GetMagic(index);
        if (spell == null)
            return false;

        bool newlyUnlocked = !spell.unlocked;
        spell.unlocked = true;
        if (unlockMagicAnim != null)
            unlockMagicAnim.Play("MagicUnlock");
        if (UnlockImage != null)
            UnlockImage.sprite = spell.icon;
        if (magicText != null)
            magicText.text = spell.displayName;
        magicIndex = index;
        magic = maxMagic;//fill magic bar
        if (newlyUnlocked)
        {
            magicUnlockHint ??= new MagicUnlockHint(transform);
            magicUnlockHint.Schedule();
        }
        return true;
    }

    private void OnDisable()
    {
        if (hidingDoor != null)
            ExitDoor(hidingDoor);
        EndVault(false);
        if (grabber != null)
            grabber.EndGrab();
        magicWheel?.Close();
        dialogue?.Close();
        magicUnlockHint?.Close();
    }

    private void OnDestroy()
    {
        magicWheel?.Dispose();
    }

    private void ReloadWeapon(bool animate)
    {
        if (ammo <= 0 || machinegunMode)
            return;

        if (animate)
            animator.SetTrigger("Reload");
        clipAmmo = Mathf.Min(ammo, clipSize);
        PlayClip(1);
        AmmoUpdate();
    }

    internal bool TryEnterDoor(Door door)
    {
        if (!CanBeTargetedByEnemies || vaulting || grabber != null || rb == null)
            return false;

        magicWheel?.Close();
        dialogue?.Close();
        hidingDoor = door;
        simulatedBeforeDoor = rb.simulated;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        moveInput = 0f;
        upDownInput = 0f;
        Melee = false;
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.forceRenderingOff)
                continue;
            renderer.forceRenderingOff = true;
            doorHiddenRenderers.Add(renderer);
        }
        return true;
    }

    internal void ExitDoor(Door door)
    {
        if (hidingDoor != door)
            return;

        hidingDoor = null;
        doorSafetyUntil = Time.time + 0.25f;
        MoveToDoor(door);
        rb.simulated = simulatedBeforeDoor;
        foreach (var renderer in doorHiddenRenderers)
            if (renderer != null)
                renderer.forceRenderingOff = false;
        doorHiddenRenderers.Clear();
        justGotOffGround = true;
    }

    internal bool TryTransferDoor(Door source, Door destination)
    {
        if (hidingDoor != source)
            return false;

        hidingDoor = destination;
        MoveToDoor(destination);
        return true;
    }

    private void MoveToDoor(Door door)
    {
        var position = transform.position;
        position.x = door.transform.position.x;
        position.y = door.transform.position.y;
        transform.position = position;
        rb.position = position;
    }

    internal bool TryBeginGrab(Enemy enemy, int presses, float liftHeight)
    {
        if (grabber != null || vaulting || dead || dynamicallyMovingX || !isActiveAndEnabled ||
            SharedGameMenu.BlocksGameplay || rb == null || input == null)
            return false;

        grabber = enemy;
        grabPressesRemaining = Mathf.Max(1, presses);
        magicWheel?.Close();
        dialogue?.Close();
        input.ConsumeFire();
        input.ClearFrameInput();
        moveInput = 0f;
        upDownInput = 0f;
        constraintsBeforeGrab = rb.constraints;
        grabTargetHeight = rb.position.y + Mathf.Max(0f, liftHeight);
        rb.linearVelocity = Vector2.zero;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;
        playingGrabAnimation = animator.HasState(0, GrabbedAnimation);
        if (playingGrabAnimation)
            animator.Play(GrabbedAnimation, 0, 0f);
        signText?.ShowTemporaryText("Mash buttons to break free!");
        return true;
    }

    internal void EndGrab(Enemy enemy)
    {
        if (grabber != enemy)
            return;

        grabber = null;
        rb.constraints = constraintsBeforeGrab;
        signText?.ClearTemporaryText();
        if (playingGrabAnimation && !dead && animator.isActiveAndEnabled && animator.HasState(0, IdleAnimation))
            animator.Play(IdleAnimation, 0, 0f);
    }

    public void revertToPistol()
    {
        machinegunMode = false;
        animator.runtimeAnimatorController = standardController;
        clipSize = 10;
    }
    public void machinegunPowerup()
    {
        machinegunMode = true;
        animator.runtimeAnimatorController = machinegunController;
        clipSize = 25;
        clipAmmo = 25;
        ammo += 25;
    }
    public void win()
    {
        if (winStarted || waitingForBike)
            return;

        finishTime ??= Mathf.Max(0, (int)(Time.time - startingTime));
        winStarted = true;
        StartCoroutine(ShowLevelResults(finishTime.Value));
    }

    private IEnumerator ShowLevelResults(int elapsedSeconds)
    {
        SaveCampaignInventory();
        var scene = SceneManager.GetActiveScene();
        string bestTimeKey = scene.name + "_BestTime";
        bool newBestTime = elapsedSeconds < PlayerPrefs.GetInt(bestTimeKey, int.MaxValue);
        if (newBestTime)
        {
            PlayerPrefs.SetInt(bestTimeKey, elapsedSeconds);
            PlayerPrefs.Save();
        }

        int minutes = elapsedSeconds / 60;
        int seconds = elapsedSeconds % 60;
        timeText.text = $"Time " + elapsedSeconds;
        timeText2.text = (newBestTime ? "(new best time)" : "");
        killsText.text = "Kills " + kills;
        shotsText.text = "Shots " + shotsTaken;
        int rankValue = (kills+9)/10;
        if(rankValue > ranks.Length - 1)
            rankValue = ranks.Length - 1;
        int timeRankValue = elapsedSeconds / 45;
        if(timeRankValue > timeRanks.Length - 1)
            timeRankValue = timeRanks.Length - 1;
        ranksText.text = timeRanks[timeRankValue] + " " + ranks[rankValue];
        StatScreen.SetActive(true);
        dead = true;
        yield return new WaitForSeconds(6);
        SceneManager.LoadSceneAsync(scene.buildIndex + 1);

    }

    internal void SaveCampaignInventory() => CampaignInventory.Save(ammo, magic);
    public void disappear()
    {
        if (winStarted || waitingForBike)
            return;

        finishTime = Mathf.Max(0, (int)(Time.time - startingTime));
        waitingForBike = true;
        dead = true;
        StatScreen.SetActive(false);
        if (cam != null)
            cam.gameObject.SetActive(false);
        if (bikeAnim == null || !bikeAnim.isActiveAndEnabled || !bikeAnim.HasState(0, BikeHopOnAnimation))
        {
            waitingForBike = false;
            win();
            return;
        }

        StartCoroutine(WinAfterBikeAnimation());
    }

    private IEnumerator WinAfterBikeAnimation()
    {
        var previousCullingMode = bikeAnim.cullingMode;
        bikeAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        bikeAnim.Play(BikeHopOnAnimation, 0, 0f);
        bikeAnim.Update(0f);
        yield return null;
        while (bikeAnim != null && bikeAnim.isActiveAndEnabled)
        {
            var state = bikeAnim.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash == BikeHopOnAnimation && state.normalizedTime >= 1f)
                break;
            yield return null;
        }

        if (bikeAnim != null)
            bikeAnim.cullingMode = previousCullingMode;
        waitingForBike = false;
        win();
    }
    void resetLayer()
    {
        groundLayer |= (1 << 6);
    }
void FixedUpdate()
{
    if (IsInsideDoor)
        return;

    if (vaulting)
    {
        if (dead || dynamicallyMovingX)
            EndVault(false);
        else
            MoveVault();
        return;
    }

    if (grabber != null)
    {
        airborneUnstick.Reset();
        LiftDuringGrab();
        return;
    }
    if (dead || dynamicallyMovingX)
    {
        airborneUnstick.Reset();
        return;
    }
    if (!canMove)
        moveInput = 0;

    if (isGrounded)
    {
        airborneUnstick.Reset();
        if (upDownInput >= 0 &&
            !(animator.GetCurrentAnimatorStateInfo(0).IsName("Duck") ||
              animator.GetCurrentAnimatorStateInfo(0).IsName("DuckShoot") ||
              animator.GetCurrentAnimatorStateInfo(0).IsName("DuckKick")))
        {
            // Automatically climb small floor-height differences.
            if (moveInput != 0)
                TryStepUp(Mathf.Sign(moveInput));

            rb.linearVelocity = new Vector2(
                moveInput * moveSpeed,
                rb.linearVelocity.y
            );
        }
    }
    else
    {
        if (airborneUnstick.TryPush(rb, playerCollider, groundLayer | groundLayerSolid))
            return;

        // Reduced air control.
        float targetXVel = moveInput * moveSpeed;

        float smoothedXVel = Mathf.Lerp(
            rb.linearVelocity.x,
            targetXVel,
            airControlFactor * Time.fixedDeltaTime * 10f
        );

        rb.linearVelocity = new Vector2(
            smoothedXVel,
            rb.linearVelocity.y
        );
    }
}
    private void TryStepUp(float direction)
    {
        SmallStepAssist.TryStep(rb, playerCollider, direction * Mathf.Abs(moveInput * moveSpeed),
            groundLayer | groundLayerSolid, maxStepHeight, stepProbeForward, stepSkin);
    }

    private bool TryBeginVault(float direction)
    {
        if (maxVaultHeight <= maxStepHeight || playerCollider == null || !playerCollider.enabled ||
            !animator.HasState(0, VaultAnimation))
            return false;

        Bounds bounds = playerCollider.bounds;
        float feet = bounds.min.y;
        float edge = bounds.center.x + bounds.extents.x * direction;
        Vector2 forward = Vector2.right * direction;
        vaultFilter = new ContactFilter2D { useTriggers = false };
        vaultFilter.SetLayerMask(groundLayer | groundLayerSolid);
        var floor = vaultFilter;
        floor.SetNormalAngle(50f, 130f);
        const float airReachBelowFeet = 0.6f;
        float minimumHeight = isGrounded ? maxStepHeight + 0.025f : -airReachBelowFeet;
        var probe = new Vector2(edge + direction * vaultReach, feet + maxVaultHeight + 0.05f);
        if (Physics2D.Raycast(probe, Vector2.down, floor, vaultHits,
                maxVaultHeight + 0.05f - minimumHeight) == 0)
            return false;

        float height = vaultHits[0].point.y - feet;
        if (height < minimumHeight || height > maxVaultHeight)
            return false;

        vaultObstacle = vaultHits[0].collider;
        if (!isGrounded && Physics2D.Raycast(new Vector2(bounds.center.x, feet + 0.04f),
                Vector2.down, floor, vaultHits, airReachBelowFeet + 0.04f) > 0 &&
            vaultHits[0].collider == vaultObstacle)
            return false;
        Vector2 lift = Vector2.up * (height + 0.12f);
        Vector2 cross = forward * (bounds.extents.x + vaultReach);
        vaultStandingOffset = (Vector2)bounds.center - rb.position;
        vaultStandingSize = new Vector2(Mathf.Max(0.01f, bounds.size.x - 0.06f),
            Mathf.Max(0.01f, bounds.size.y - 0.06f));
        // Approximate the tucked VaultOver pose while the real collider is disabled.
        vaultBodySize = new Vector2(vaultStandingSize.x, vaultStandingSize.y * 0.42f);
        vaultBodyOffset = vaultStandingOffset + Vector2.up * (vaultStandingSize.y - vaultBodySize.y) * 0.4f;
        vaultStart = rb.position;
        vaultEnd = vaultStart + lift + cross;
        vaultSafePosition = vaultStart;
        if (!VaultStandingPositionClear(vaultEnd))
            return false;

        Vector2 previous = vaultStart;
        int steps = Mathf.Max(1, Mathf.CeilToInt(vaultDuration / Time.fixedDeltaTime));
        for (int step = 1; step <= steps; step++)
        {
            Vector2 next = VaultPosition(Mathf.Min(1f, step * Time.fixedDeltaTime / vaultDuration));
            if (VaultPathBlocked(previous, next - previous))
                return false;
            previous = next;
        }

        if ((direction > 0f) != facingRight)
            Flip();
        vaultElapsed = 0f;
        gravityBeforeVault = rb.gravityScale;
        interpolationBeforeVault = rb.interpolation;
        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.linearVelocity = Vector2.zero;
        playerCollider.enabled = false;
        vaulting = true;
        airborneUnstick.Reset();
        animator.Play(VaultAnimation, 0, 0f);
        return true;
    }

    private bool VaultPathBlocked(Vector2 position, Vector2 displacement)
    {
        float distance = displacement.magnitude;
        if (distance <= 0f)
            return false;

        int count = Physics2D.BoxCast(position + vaultBodyOffset, vaultBodySize, 0f,
            displacement / distance, vaultFilter, vaultHits, distance);
        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = vaultHits[i];
            if (hit.collider != vaultObstacle && BlocksVaultMotion(hit, displacement))
                return true;
        }
        return false;
    }

    private bool BlocksVaultMotion(RaycastHit2D hit, Vector2 displacement)
    {
        if (!TryGetOneWayEffector(hit.collider, out var effector))
            return true;

        Vector2 up = Quaternion.Euler(0f, 0f, effector.rotationalOffset) * effector.transform.up;
        float minDot = Mathf.Cos(effector.surfaceArc * 0.5f * Mathf.Deg2Rad);
        return Vector2.Dot(displacement, up) < 0f && Vector2.Dot(hit.normal, up) >= minDot;
    }

    private bool TryGetOneWayEffector(Collider2D collider, out PlatformEffector2D effector)
    {
        effector = null;
        return collider.usedByEffector && collider.TryGetComponent(out effector) &&
            effector.isActiveAndEnabled && effector.useOneWay &&
            (!effector.useColliderMask || (effector.colliderMask & (1 << playerCollider.gameObject.layer)) != 0);
    }

    private void MoveVault()
    {
        if (VaultStandingPositionClear(rb.position))
            vaultSafePosition = rb.position;

        // Let the final MovePosition reach its target before restoring collisions.
        if (vaultElapsed >= vaultDuration)
        {
            bool landed = VaultStandingPositionClear(rb.position);
            EndVault(true);
            if (landed)
                rb.linearVelocity = new Vector2(input.Move.x * moveSpeed, 0f);
            return;
        }

        vaultElapsed = Mathf.Min(vaultDuration, vaultElapsed + Time.fixedDeltaTime);
        Vector2 next = VaultPosition(vaultElapsed / vaultDuration);
        if (VaultPathBlocked(rb.position, next - rb.position))
        {
            EndVault(true);
            return;
        }

        rb.MovePosition(next);
    }

    private Vector2 VaultPosition(float progress)
    {
        float across = Mathf.SmoothStep(0f, 1f, progress);
        float arcHeight = 0.15f + Mathf.Max(0f, vaultEnd.y - vaultStart.y) * 0.12f;
        float arc = 4f * arcHeight * progress * (1f - progress);
        return new Vector2(Mathf.Lerp(vaultStart.x, vaultEnd.x, across),
            Mathf.Lerp(vaultStart.y, vaultEnd.y, progress) + arc);
    }

    private bool VaultStandingPositionClear(Vector2 position)
    {
        int count = Physics2D.OverlapBox(position + vaultStandingOffset, vaultStandingSize, 0f,
            vaultFilter, vaultOverlaps);
        for (int i = 0; i < count; i++)
            if (!TryGetOneWayEffector(vaultOverlaps[i], out _))
                return false;
        return true;
    }

    private void EndVault(bool returnToIdle)
    {
        if (!vaulting)
            return;

        vaulting = false;
        vaultObstacle = null;
        rb.gravityScale = gravityBeforeVault;
        rb.interpolation = interpolationBeforeVault;
        rb.linearVelocity = Vector2.zero;
        if (!VaultStandingPositionClear(rb.position))
            rb.position = vaultSafePosition;
        if (playerCollider != null)
            playerCollider.enabled = true;
        if (returnToIdle && animator.HasState(0, IdleAnimation))
            animator.Play(IdleAnimation, 0, 0f);
    }

    private void LiftDuringGrab()
    {
        float rise = Mathf.Min(grabTargetHeight - rb.position.y, 6.5f * Time.fixedDeltaTime);
        if (rise <= 0f)
            return;

        if (playerCollider != null && playerCollider.enabled)
        {
            const float clearance = 0.02f;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundLayerSolid);
            Bounds bounds = playerCollider.bounds;
            var size = new Vector2(Mathf.Max(0.01f, bounds.size.x - 2f * clearance), bounds.size.y);
            var center = (Vector2)bounds.center + Vector2.up * clearance;
            if (Physics2D.BoxCast(center, size, 0f, Vector2.up, filter, grabLiftHits, rise) > 0)
                rise = Mathf.Min(rise, Mathf.Max(0f, grabLiftHits[0].distance));
        }
        rb.position += Vector2.up * rise;
    }

    private void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();

        if (col == null)
            return;

        Bounds bounds = col.bounds;

        // Draw the actual collider bounds in white.
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(bounds.center, bounds.size);

        // Draw the bottom of the collider in yellow.
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(
            new Vector3(bounds.center.x, bounds.min.y, 0),
            0.06f
        );

        // Draw the step detection point in cyan.
        float direction = facingRight ? 1f : -1f;

        float probeX = bounds.center.x +
                       direction * (bounds.extents.x + stepProbeForward);

        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(
            new Vector3(probeX, bounds.min.y, 0),
            0.06f
        );

        // Draw the maximum step height in blue.
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(
            new Vector3(probeX, bounds.min.y, 0),
            new Vector3(probeX, bounds.min.y + maxStepHeight, 0)
        );
    }

    void Flip()
    {
        facingRight = !facingRight;
        Vector3 scaler = transform.localScale;
        scaler.x *= -1;
        transform.localScale = scaler;
    }
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (BlocksEnemyDamage)
            return;

        if (collision.gameObject.CompareTag("Danger"))
        {
            health = 1;
            takeDmg();
        }
        if (collision.gameObject.CompareTag("DangerSmall"))
        {
            takeDmg();
        }

    }
    public void takeDmg()
    {
        if (canBeHit && !Invulnerable && !BlocksEnemyDamage)
        {
            EndVault(false);
            StartCoroutine("takeDamage");
        }
    }
    IEnumerator takeDamage()
    {
        canBeHit = false;
        if (!dead)
        {
           health -= 1;
            if (grabber != null)
                grabber.EndGrab();
            animator.Play("Pain");
            audio.PlayOneShot(clips[3]);
            if (health < 1)
            {
                dead = true;
                
                animator.Play("Die");
                yield return new WaitForSeconds(1f);
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            } 
        }
        sr.color = hitColor;
        yield return new WaitForSeconds(0.6f / (PlayerPrefs.GetInt("Difficulty")*2+1));
        canBeHit = true;
        sr.color = normalColor;
        
    }
    void OnTriggerEnter2D(Collider2D collision)
    {
        if(Invulnerable)
          return;
        if (collision.gameObject.CompareTag("Ammo"))
        {
            ammo += Random.Range(6, 9);
            Destroy(collision.gameObject);
            PlayClip(1);
        }
        if (collision.gameObject.CompareTag("Key"))
        {
            Keys += 1;
            uiKey.SetActive(true);
            Destroy(collision.gameObject);
            PlayClip(5);
        }
        if (collision.gameObject.CompareTag("LockedDoor") && Keys > 0)
        {
            Keys -= 1;
            uiKey.SetActive(false);
            collision.gameObject.GetComponent<Animator>().enabled = true;
            //Destroy(collision.gameObject);
            PlayClip(6);
        }
        if (collision.gameObject.CompareTag("Sign"))
        {
            signText.updateKey(collision.gameObject.name); //;
        }
        if (collision.gameObject.name == ("Win"))
        {
            finishingLevel = true;
            if (Random.Range(0, 2) == 0)
                animator.Play("Win");
            else
                animator.Play("Win2");
        }
        if (collision.gameObject.name == ("WinBike"))
        {
            finishingLevel = true;
            animator.Play("PlayerDisappear");
        }
        if (collision.gameObject.CompareTag("DangerSmall") && !BlocksEnemyDamage)
        {
            rb.linearVelocity = new Vector2(jumpForce*-2*transform.localScale.x, jumpForce * 1.7f);
            PlayClip(8);
            takeDmg();
        }
    }
    private void OnEnable() {
        justGotOffGround = true;
        sr.color = normalColor;
        canBeHit = true;
    }
    void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Sign"))
        {
            signText.clearText();
            //signText.text = "";
        }
    }
    public void AmmoUpdate()
    {
        if (LocalizationManager.Instance == null)
            return;
        ammoText.text = LocalizationManager.Instance.GetText("CLIP") + " " + clipAmmo +"i" +clipSize+ "\n"+ LocalizationManager.Instance.GetText("AMMO") + " "  + ammo;
        for (int i = 0; i < healthIcons.Length; i++)
        {
            if (health > i)
                healthIcons[i].SetActive(true);
            else
                healthIcons[i].SetActive(false);

        }
        if(magic > maxMagic)
            magic = maxMagic;
        magicSlider.value = (float)magic / maxMagic;
        if (magicIcon != null)
        {
            magicIcon.sprite = SelectedMagic?.icon;
            magicIcon.color = SelectedMagic is { unlocked: true } ? Color.white : Color.black;
        }
        //old magic system
        /*for (int i = 0; i < magicIcons.Length; i++)
        {
            if (magic > i*2)
                magicIcons[i].SetActive(true);
            else
                magicIcons[i].SetActive(false);

        }*/

    }
}
