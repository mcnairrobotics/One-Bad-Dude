using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Door : MonoBehaviour
{
    private const float TransferRange = 12f;
    private const float TransferVerticalRange = 1f;
    private static readonly HashSet<Door> ActiveDoors = new HashSet<Door>();
    public GameObject thugToSpawn;
    public GameObject gunnerToSpawn;
    public GameObject cyclopsToSpawn;
    public GameObject skeletonToSpawn;
    public GameObject skelegunnerToSpawn;
    public int gunnerSpawnChance;
    public int cyclopsSpawnChance;
    public int skeletonSpawnChance;
    public int skelegunnerSpawnChance;
    private Transform player;
    public float spawnDist;
    public int randomChanceToSpawn = 5;
    private Animator anim;
    public Transform spawnPoint;
    private PlayerMovement2D pm;
    private bool playerInDoor = false;
    private bool exitingDoor;
    private bool spawnQueued;
    private int heldTransferDirection;
    private TMP_Text transferIndicator;
    public bool avaliable = false;
    public bool giveAmmo = true;
    public bool giveHealth = false;
    public bool giveMagic = false;
    public bool giveMachinegun;
    public GameObject magicLight;

    private bool IsClosed => anim != null && anim.isActiveAndEnabled && !spawnQueued &&
        !anim.IsInTransition(0) && anim.GetCurrentAnimatorStateInfo(0).IsName("DoorChill");

    private void OnEnable() => ActiveDoors.Add(this);
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        anim = gameObject.GetComponent<Animator>();
        var target = GameObject.FindGameObjectWithTag("Player");
        if (target == null || !target.TryGetComponent(out pm))
            return;
        player = target.transform;
        if(PlayerPrefs.GetInt("Difficulty") == 2)
        {
            randomChanceToSpawn += 1;
            gunnerSpawnChance += 1;
        }
        InvokeRepeating("CheckToSpawn", .5f, .5f);
    }

    void CheckToSpawn()
    {
        if (pm == null || pm.Invulnerable || !pm.CanBeTargetedByEnemies)
            return;
        float distance = Vector2.Distance(transform.position, player.position);
        if (distance < spawnDist && distance > 3 && IsClosed && Random.Range(0, 10) < randomChanceToSpawn)
        {
            spawnQueued = true;
            if (Random.Range(0, 10) < cyclopsSpawnChance)
                anim.Play("DoorCyclops");
            else if (Random.Range(0, 10) < skelegunnerSpawnChance)
                anim.Play("DoorSkelegunner");
            else if (Random.Range(0, 10) < skeletonSpawnChance)
                anim.Play("DoorSkeleton");
            else if (Random.Range(0,10) < gunnerSpawnChance)
                anim.Play("DoorGunner");
            else
                anim.Play("Door");
        }
    }
    void Update()
    {
        if (pm == null || SharedGameMenu.BlocksGameplay || Time.timeScale <= 0f)
        {
            UpdateTransferIndicator(false, false);
            return;
        }
        if (pm.Invulnerable && !playerInDoor && !spawnQueued)
            anim.Play("DoorChill");
        Vector2 movement = pm.DoorMovement;
        if (playerInDoor)
        {
            if (!exitingDoor && movement.y < -0.5f)
            {
                exitingDoor = true;
                UpdateTransferIndicator(false, false);
                anim.Play("DoorPlayer");
            }
            else if (!exitingDoor)
            {
                int direction = HorizontalDirection(movement.x);
                Door left = IsClosed ? FindTransferDoor(-1) : null;
                Door right = IsClosed ? FindTransferDoor(1) : null;
                UpdateTransferIndicator(left != null, right != null);
                Door destination = direction < 0 ? left : right;
                if (direction != 0 && direction != heldTransferDirection &&
                    destination != null && TryTransfer(destination, direction))
                    return;
                heldTransferDirection = direction;
            }
            return;
        }

        if (!avaliable || !IsClosed)
            return;

        float distance = Vector2.Distance(transform.position, player.position);
        if (pm.isGrounded && distance < 1.5f && movement.y > 0.5f &&
            pm.idling && pm.TryEnterDoor(this))
        {
            //playerBait.SetActive(true)
            playerInDoor = true;
            heldTransferDirection = HorizontalDirection(movement.x);
            if(giveAmmo == true)
            {
                giveAmmo = false;
                if(PlayerPrefs.GetInt("Difficulty") == 2)
                {
                    pm.ammo += Random.Range(4, 10);
                }
                else
                {
                    pm.ammo += Random.Range(5, 12);
                }
                gameObject.GetComponent<AudioSource>().Play();
            }
            if(giveHealth == true && pm.health < 3){
                giveHealth = false;
                pm.health += 1;
                gameObject.GetComponent<AudioSource>().Play();
            }
            if(giveMagic == true){
                giveMagic = false;
                pm.magic += 3;
                gameObject.GetComponent<AudioSource>().Play();
            }
            if(giveMachinegun == true){
                giveMachinegun = false;
                pm.machinegunPowerup();
                gameObject.GetComponent<AudioSource>().Play();
            }
            pm.AmmoUpdate();
            anim.Play("DoorOpenPlayer");
            
        }
    }

    private static int HorizontalDirection(float x) => x > 0.5f ? 1 : x < -0.5f ? -1 : 0;

    private Door FindTransferDoor(int direction)
    {
        Door nearest = null;
        float nearestDistance = TransferRange;
        foreach (var door in ActiveDoors)
        {
            if (door == null || door == this || door.gameObject.scene != gameObject.scene ||
                door.pm != pm || door.playerInDoor || !door.IsClosed)
                continue;

            Vector3 offset = door.transform.position - transform.position;
            if (Mathf.Abs(offset.y) > TransferVerticalRange)
                continue;

            float distance = offset.x * direction;
            if (distance > 0f && distance <= nearestDistance)
            {
                nearest = door;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private bool TryTransfer(Door destination, int direction)
    {
        if (!pm.TryTransferDoor(this, destination))
            return false;

        playerInDoor = false;
        UpdateTransferIndicator(false, false);
        destination.playerInDoor = true;
        destination.heldTransferDirection = direction;
        return true;
    }

    private void UpdateTransferIndicator(bool left, bool right)
    {
        if (!left && !right)
        {
            if (transferIndicator != null)
                transferIndicator.gameObject.SetActive(false);
            return;
        }

        if (transferIndicator == null)
        {
            float top = transform.position.y + 1f;
            foreach (var renderer in GetComponentsInChildren<Renderer>())
            {
                if (renderer.enabled)
                    top = Mathf.Max(top, renderer.bounds.max.y);
            }

            var indicator = new GameObject("Door Transfer Arrows");
            indicator.transform.SetParent(transform, false);
            indicator.transform.position = new Vector3(transform.position.x, top + 0.35f, transform.position.z);
            var label = indicator.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = new Vector2(4.5f, 1.2f);
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 9f;
            label.fontStyle = FontStyles.Bold;
            label.color = new Color32(255, 220, 149, 255);
            label.richText = false;
            indicator.GetComponent<MeshRenderer>().sortingOrder = 100;
            transferIndicator = label;
        }

        TMP_FontAsset font = transferIndicator.font;
        string leftArrow = font != null && font.HasCharacter('←', true) ? "←" : "<-";
        string rightArrow = font != null && font.HasCharacter('→', true) ? "→" : "->";
        transferIndicator.text = left && right ? $"{leftArrow}   {rightArrow}" : left ? leftArrow : rightArrow;
        transferIndicator.gameObject.SetActive(true);
    }
    public void SpawnDude(int type)
    {
        if (type == -1)
        {
            if (!playerInDoor || pm == null)
                return;

            playerInDoor = false;
            exitingDoor = false;
            UpdateTransferIndicator(false, false);
            pm.ExitDoor(this);
            if (magicLight != null)
                magicLight.SetActive(false);
            return;
        }

        spawnQueued = false;
        if(type == 0)
            Instantiate(thugToSpawn, spawnPoint.position, spawnPoint.rotation);
        if(type == 1)
            Instantiate(gunnerToSpawn, spawnPoint.position, spawnPoint.rotation);
        if (type == 2)
            Instantiate(cyclopsToSpawn, spawnPoint.position, spawnPoint.rotation);
        if (type == 3)
            Instantiate(skeletonToSpawn, spawnPoint.position, spawnPoint.rotation);
        if (type == 4)
            Instantiate(skelegunnerToSpawn, spawnPoint.position, spawnPoint.rotation);
    }

    private void OnDisable()
    {
        ActiveDoors.Remove(this);
        if (playerInDoor && pm != null)
            pm.ExitDoor(this);
        playerInDoor = false;
        exitingDoor = false;
        spawnQueued = false;
        UpdateTransferIndicator(false, false);
    }
}
