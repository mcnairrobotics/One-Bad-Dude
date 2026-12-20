using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Enemy : MonoBehaviour
{
    public int health;
    public bool dead;
    private Animator anim;
    [Header("Movement Settings")]
    public float moveSpeed = 2f;
    public float changeDirectionTime = 2f;
    [SerializeField, Range(0f, 1f)] private float painRecoilScale = 0.65f;
    [SerializeField] private float lungeSpeed = 12f;

    [Header("Step Assist")]
    [Min(0f)] public float maxStepHeight = 1.2f;
    [Min(0f)] public float stepProbeForward = 0.08f;
    [Min(0f)] public float stepSkin = 0.02f;

    [Header("Detection Settings")]
    public float visionRange = 8f;
    public float yVisionRange = 2f;
    public LayerMask playerLayer;
    public LayerMask obstacleLayer;

    [Header("Shooting Settings")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float shootCooldown = 1.5f;
    public float bulletSpeed = 10f;
    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.4f;
    public LayerMask groundLayer;
    private bool isGrounded;
    private Rigidbody2D rb;
    private Collider2D movementCollider;
    private Vector2 moveDirection;
    private Transform player;
    private float nextDirectionChangeTime;
    private float nextShootTime;
    private AudioSource audio;
    public AudioClip[] clips;
    public Transform Eyes;
    public bool inMyMeleeRange;
    public bool hasMeleeAttack;
    public bool disableParentAnimator;
    public float deathTime = 1;
    private bool playerInSight = false;
    public string sceneToSwitch;
    public bool alwaysLookTowardsPlayer;
    public UnityEngine.Rendering.Universal.Light2D spriteLight;
    public SpriteRenderer sr;
    public bool charge;
    private bool smellsPlayer;
    private float initalScale;
    private int painFrame = -1;
    private ContactFilter2D wallFilter;
    private readonly RaycastHit2D[] wallHits = new RaycastHit2D[1];
    private readonly Collider2D[] wallOverlaps = new Collider2D[1];
    private readonly RaycastHit2D[] lungeHits = new RaycastHit2D[8];
    private float lungeRemaining;
    private float lungeDirection;
    private bool lunging;
    public bool screwClearance = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        initalScale = transform.localScale.y;

        anim = gameObject.GetComponent<Animator>();
        audio = gameObject.GetComponent<AudioSource>();
        rb = GetComponent<Rigidbody2D>();
        foreach (var shape in GetComponents<Collider2D>())
        {
            if (!shape.isTrigger)
            {
                movementCollider = shape;
                break;
            }
        }
        wallFilter.SetLayerMask(obstacleLayer | LayerMask.GetMask("SolidGround"));
        wallFilter.useTriggers = false;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        PickRandomDirection();
        if(PlayerPrefs.GetInt("Difficulty") != 0 && health < 6)
            health += Random.Range(0, 2);//enemies have random extra 1 health on med/hard
        else if(PlayerPrefs.GetInt("Difficulty") == 1)//bosses on med get 3/2 health
        {
            health *= 3;
            health /= 2;
        }
        else if(PlayerPrefs.GetInt("Difficulty") == 2)//bosses on hard get double health
        {
            health *= 2;
        }
    }
    void Update()
    {
       // if(spriteLight != null)
        //    spriteLight.m_LightCookieSprite = sr.sprite;
        if (dead) return;
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player").transform;
            return;
        }
        if (alwaysLookTowardsPlayer)
        {
            if (Time.time >= nextDirectionChangeTime)
                PickRandomDirection();
        }
        // isGrounded = Physics2D.Raycast(groundCheck.position, Vector2.down, groundCheckDistance, groundLayer);
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        anim.SetBool("Falling", !isGrounded);
        if (IsRecoiling() || lunging)
            return;

        if (!isGrounded)
        {
            // Don’t try to walk while in air
            rb.linearVelocity = new Vector2(moveDirection.x * moveSpeed, rb.linearVelocity.y);
            return;
        }
        DetectPlayer();

        if (playerInSight)
        {
            // Stop walking when attacking
            if(charge == false)
            {
                rb.linearVelocity = Vector2.zero;
                anim.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));

            }
            else
            {
                anim.SetFloat("Speed", 0);
                rb.AddForce(new Vector2(moveDirection.x * moveSpeed * 1.2f, 0));

            }
            //FacePlayer();

            anim.SetTrigger("Attack");
            //anim.Play("ThugAttack");
            /*if (Time.time >= nextShootTime)
            {
                ShootAtPlayer();
                nextShootTime = Time.time + shootCooldown;
            }*/
        }
        else
        {
            // Wander randomly
            if (Time.time >= nextDirectionChangeTime)
                PickRandomDirection();

            rb.linearVelocity = moveDirection * moveSpeed;
            anim.SetFloat("Speed", Mathf.Abs(moveDirection.x));
        }
    }

    // Animation Event: the float argument is the maximum travel in world units.
    public void LungeTowardPlayer(float distance)
    {
        if (dead || rb == null || player == null || IsRecoiling() || !(distance > 0f))
            return;

        float deltaX = player.position.x - rb.position.x;
        lungeRemaining = Mathf.Min(distance, Mathf.Abs(deltaX));
        lungeDirection = Mathf.Sign(deltaX);
        lunging = lungeRemaining > 0.001f;
    }

    private void FixedUpdate()
    {
        if (!lunging)
        {
            if (!dead && isGrounded && !IsRecoiling())
                SmallStepAssist.TryStep(rb, movementCollider, rb.linearVelocity.x, groundLayer | obstacleLayer,
                    maxStepHeight, stepProbeForward, stepSkin);
            return;
        }

        float travel = Mathf.Min(lungeRemaining, lungeSpeed * Time.fixedDeltaTime);
        if (travel <= 0.001f)
        {
            lunging = false;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        int hitCount = rb.Cast(Vector2.right * lungeDirection, wallFilter, lungeHits, travel + 0.02f);
        for (int i = 0; i < hitCount; i++)
        {
            var hit = lungeHits[i];
            if (hit.normal.x * lungeDirection < -0.5f)
                travel = Mathf.Min(travel, Mathf.Max(0f, hit.distance - 0.02f));
        }

        rb.linearVelocity = new Vector2(lungeDirection * travel / Time.fixedDeltaTime, rb.linearVelocity.y);
        lungeRemaining = travel <= 0.001f ? 0f : lungeRemaining - travel;
    }

    private void OnDisable()
    {
        lunging = false;
    }

    void PickRandomDirection()
    {
        if (alwaysLookTowardsPlayer)
        {
            nextDirectionChangeTime = Time.time + changeDirectionTime;
            if(player.position.x > transform.position.x)
                transform.localScale = new Vector3(initalScale, initalScale, initalScale);
            else
                transform.localScale = new Vector3(-initalScale, initalScale, initalScale);
        }
        else
        {
            moveDirection = new Vector2(Random.Range(-1f, 1f),  rb.linearVelocity.y).normalized;
            if (smellsPlayer && Random.Range(0, 4) < 2)
                moveDirection.x = 0;
            nextDirectionChangeTime = Time.time + changeDirectionTime;
            if (moveDirection.x > 0) transform.localScale = new Vector3(initalScale, initalScale, initalScale);
            else if (moveDirection.x < 0) transform.localScale = new Vector3(-initalScale, initalScale, initalScale);
        }
        
    }

    void DetectPlayer()
    {
        Vector2 dirToPlayer = (player.position - Eyes.position).normalized;
        float distance = Vector2.Distance(transform.position, player.position);
        float yDistance = Mathf.Abs(transform.position.y - player.position.y);
        bool inAttackRange = distance <= visionRange && yDistance < yVisionRange;
        if(distance < 5f)
        {
            player.GetComponent<PlayerMovement2D>().Melee = true;
            inMyMeleeRange = true;
            if(hasMeleeAttack && HasClearPathToPlayer())
                anim.SetTrigger("Melee");
        }
        else
        {
            if(inMyMeleeRange == true)
                player.GetComponent<PlayerMovement2D>().Melee = false;
            inMyMeleeRange = false;
        }
        if (inAttackRange)
        {
            //print("within range");
            // Optional: add line of sight (no walls in the way)
            RaycastHit2D hit = Physics2D.Raycast(Eyes.position, dirToPlayer, visionRange, ~obstacleLayer);
            if (hit && hit.collider.CompareTag("Player"))
            {
                //print("spottted player");
                playerInSight = true;
                return;
            }
            
        }else if (distance <= visionRange)
        {
            smellsPlayer = true;
        }
        else
        {
            smellsPlayer = false;
        }
            playerInSight = false;
    }

    void FacePlayer()
    {
        Vector2 lookDir = player.position - transform.position;
        float angle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void ShootAtPlayer()
    {
        if (dead || (IsRecoiling() && !screwClearance) || bulletPrefab == null)//|| !HasMuzzleClearance()
            return;

        audio.PlayOneShot(clips[0]);
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        Vector3 scale = bullet.transform.localScale;
        scale.x *= transform.localScale.x;
        bullet.transform.localScale = scale;
        if(!screwClearance && !HasMuzzleClearance())
        {
            bullet.GetComponent<Bullet>().failOnStart = true;
        }
    }

    private bool IsRecoiling() =>
        Time.frameCount == painFrame || anim.GetCurrentAnimatorStateInfo(0).IsName("ThugPain");

    private bool HasClearPathToPlayer()
    {
        if (player == null)
            return false;

        Vector2 origin = new Vector2(rb.position.x, Eyes.position.y);
        return !WallBetween(origin, player.position);
    }

    private bool HasMuzzleClearance()
    {
        if (firePoint == null)
            return false;

        Vector2 muzzle = firePoint.position;
        Vector2 origin = new Vector2(rb.position.x, muzzle.y);
        Vector2 forward = firePoint.right * Mathf.Sign(transform.localScale.x);
        return !WallBetween(origin, muzzle) &&
               !WallBetween(muzzle, muzzle + forward * 0.15f) &&
               Physics2D.OverlapCircle(muzzle, 0.08f, wallFilter, wallOverlaps) == 0;
    }

    private bool WallBetween(Vector2 origin, Vector2 destination)
    {
        Vector2 path = destination - origin;
        return Physics2D.OverlapPoint(origin, wallFilter, wallOverlaps) > 0 ||
               Physics2D.Raycast(origin, path.normalized, wallFilter, wallHits, path.magnitude) > 0;
    }
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Danger") && dead == false)
        {
            TakeDamage(3);
        }
        if (collision.gameObject.CompareTag("DangerSmall") && dead == false)
        {
            TakeDamage(1);
        }
        
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name == "Melee")
        {
            audio.PlayOneShot(clips[5]);
            TakeDamage(1, 15f);

        }
        if (other.gameObject.name == "GodHitbox")
        {
            audio.PlayOneShot(clips[5]);
            TakeDamage(1, 15f);

        }
        if (other.gameObject.name == "KickHitbox")
        {
            audio.PlayOneShot(clips[5]);
            TakeDamage(3, 30f);

        }

    }
    void OnDrawGizmosSelected()
    {
        // Draw vision range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, visionRange);
    }
    public void TakeDamage(int damage) => TakeDamage(damage, 9f);

    private void TakeDamage(int damage, float deathRecoil)
    {
        if (dead)
            return;

        lunging = false;
        health -= damage;
        float direction = player == null ? -transform.localScale.x : transform.position.x - player.position.x;
        if (Mathf.Approximately(direction, 0f) && player != null)
            direction = player.localScale.x;
        float recoil = health < 1 ? deathRecoil : deathRecoil * painRecoilScale;
        rb.linearVelocity = new Vector2(Mathf.Sign(direction) * recoil, rb.linearVelocity.y);
        if (health < 1)
        {
            player.GetComponent<PlayerMovement2D>().kills += 1;
            dead = true;
            audio.PlayOneShot(clips[Random.Range(2,5)]);
            anim.Play("ThugDie");
            if(disableParentAnimator)
                transform.parent.GetComponent<Animator>().enabled = false;
            if(inMyMeleeRange == true)
                player.GetComponent<PlayerMovement2D>().Melee = false;
            inMyMeleeRange = false;
            if (sceneToSwitch != "")
                Invoke("NewScene", deathTime);
            else
                Destroy(gameObject, deathTime);
        }
        else
        {
            painFrame = Time.frameCount;
            anim.ResetTrigger("Attack");
            anim.ResetTrigger("Melee");
            audio.PlayOneShot(clips[6]);
            anim.Play("ThugPain");
        }
    }
    void NewScene()
    {
        SceneManager.LoadScene(sceneToSwitch);
    }
}
