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
    public TMPro.TMP_Text shotsText;
    public TMPro.TMP_Text killsText;
    public TMPro.TMP_Text timeText;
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
    public bool dynamicallyMovingX = false;
    public Image magicIcon;

    private Collider2D playerCollider;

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
        flash.SetActive(true);
        playerCollider = GetComponent<Collider2D>();
        signText.clearText();
    }
    public void PlayClip(int clipNum)
    {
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
            if(ammo > 0)
            {
                animator.SetTrigger("Reload");
                PlayClip(1);
                if(ammo < clipSize)
                    clipAmmo = ammo;
                else
                    clipAmmo = clipSize;
            }
            
            // moveInput = 0;
        }
        else if (input.JumpPressed && isGrounded)
        {
            animator.ResetTrigger("JumpKick");
            audio.PlayOneShot(clips[4]);
            if (moveInput == 0 && upDownInput > 0)
                rb.linearVelocity = new Vector2(0, jumpForce * 1.7f);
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
        magicWheel?.Close();
        dialogue?.Close();
        magicUnlockHint?.Close();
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
    public IEnumerator win()
    {
        timeText.text = "Time " + (int)Time.time;
        killsText.text = "Kills " + kills;
        shotsText.text = "Shots " + shotsTaken;
        int rankValue = (kills+9)/10;
        if(rankValue > ranks.Length - 1)
            rankValue = ranks.Length - 1;
        ranksText.text = ranks[rankValue];
        StatScreen.SetActive(true);
        dead = true;
        yield return new WaitForSeconds(6);
        SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex+1);

    }
    public void disappear()
    {
        dead = true;
        cam.gameObject.SetActive(false);
        bikeAnim.Play("BikeHopOn");
    }
    void resetLayer()
    {
        groundLayer |= (1 << 6);
    }
void FixedUpdate()
{
    if (dead) return;
    if (dynamicallyMovingX) return;
    if (!canMove)
        moveInput = 0;

    if (isGrounded)
    {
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
        if (!isGrounded || direction == 0 || playerCollider == null)
            return;

        Bounds bounds = playerCollider.bounds;

        // Position just beyond the player's feet.
        float probeX = bounds.center.x +
                       direction * (bounds.extents.x + stepProbeForward);

        Vector2 rayOrigin = new Vector2(
            probeX,
            bounds.min.y + maxStepHeight + stepSkin
        );

        float rayDistance = maxStepHeight + stepSkin * 2f;

        LayerMask stepLayers = groundLayer | groundLayerSolid;

        RaycastHit2D hit = Physics2D.Raycast(
            rayOrigin,
            Vector2.down,
            rayDistance,
            stepLayers
        );

        // Visualize the detection ray.
        Debug.DrawRay(
            rayOrigin,
            Vector2.down * rayDistance,
            hit.collider ? Color.green : Color.red
        );

        if (!hit.collider)
            return;

        float stepHeight = hit.point.y - bounds.min.y;

        // Ignore surfaces that are not small upward steps.
        if (stepHeight <= stepSkin || stepHeight > maxStepHeight)
            return;

        // Check space above the new position.
        Vector2 newCenter = (Vector2)bounds.center +
                            Vector2.up * stepHeight;

        Vector2 checkSize = new Vector2(
            bounds.size.x - stepSkin * 2f,
            bounds.size.y - stepSkin * 2f
        );

        Collider2D[] overlaps = Physics2D.OverlapBoxAll(
            newCenter,
            checkSize,
            0f,
            stepLayers
        );

        foreach (Collider2D col in overlaps)
        {
            if (col != playerCollider &&
                col != hit.collider &&
                !col.isTrigger)
            {
                return;
            }
        }

        rb.position += Vector2.up * stepHeight;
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
        if (collision.gameObject.CompareTag("Danger") && dead == false)
        {
            health = 1;
            takeDmg();
        }
        if (collision.gameObject.CompareTag("DangerSmall") && dead == false)
        {
            takeDmg();
        }

    }
    public void takeDmg()
    {
        if(canBeHit && !Invulnerable)
            StartCoroutine("takeDamage");
    }
    IEnumerator takeDamage()
    {
        canBeHit = false;
        if (!dead)
        {
           health -= 1;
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
            animator.Play("Win");
        }
        if (collision.gameObject.name == ("WinBike"))
        {
            animator.Play("PlayerDisappear");
        }
        if (collision.gameObject.CompareTag("DangerSmall") && dead == false)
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
