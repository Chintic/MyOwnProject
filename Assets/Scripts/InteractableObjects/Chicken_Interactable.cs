using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Chicken_Interactable : Interactable
{
    // Audio
    [SerializeField] private AudioClip interactSfx;
    private AudioSource sfx;

    // References
    [SerializeField] private Animator anim;
    [SerializeField] private ChickenAppearance appearance;

    private PlayerInteraction interactor;
    private Nest nest;

    // Settings
    [SerializeField] private float layEggTimer = 5f;

    [Header("Movement Settings")]
    [SerializeField] private float maximumDistance = 5f;
    [SerializeField] private float defaultSpeed = 2f;
    [SerializeField] private float followDistance = 0.8f;
    [SerializeField] private float stopTolerance = 0.02f;

    // Movement
    private Vector3 spawnLocation;
    private Vector3 direction;
    private Vector3 targetPosition;

    private bool isMoving;

    // State
    private ChickenState state;
    public bool isHatched = false;

    // Shared data
    private static List<Chicken_Interactable> chickensList = new();

    // Properties
    public bool IsMoving => isMoving;
    public ChickenState State => state;
    public Vector3 Direction => direction;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        chickensList.Clear();
    }

    private void Awake()
    {
        spawnLocation = transform.position;
        sfx = GetComponent<AudioSource>();
    }

    private void OnDestroy()
    {
        chickensList.Remove(this);
    }

    public override void Interact(PlayerInteraction interactor)
    {
        sfx.PlayOneShot(interactSfx);

        DialogueManager.Instance?.ShowMessage("Piu!");

        this.interactor = interactor;

        if (!chickensList.Contains(this))
        {
            chickensList.Add(this);
        }

        state = ChickenState.Following;
    }

    private void Update()
    {
        switch (state)
        {
            case ChickenState.Idle:
                isMoving = false;
                break;

            case ChickenState.Following:
                Follow();
                break;

            case ChickenState.ReturningHome:
                ReturnHome();
                break;

            case ChickenState.ReturningNest:
                ReturnNest();
                break;

            case ChickenState.OnNest:
                isMoving = false;

                if (nest != null &&
                    nest.chicken == this &&
                    nest.Item == null)
                {
                    StartCoroutine(LayEgg());
                }
                else
                {
                    state = ChickenState.Sleeping;
                }

                break;

            case ChickenState.Sleeping:
                isMoving = false;

                if (nest != null &&
                    nest.chicken == this &&
                    nest.Item == null)
                {
                    state = ChickenState.OnNest;
                }

                break;

            case ChickenState.LayingEgg:
                isMoving = false;
                break;
        }
    }

    private void Follow()
    {
        int index = chickensList.IndexOf(this);

        if (index < 0 || interactor == null)
        {
            StopFollowing();
            return;
        }

        Transform followTarget = index == 0
            ? interactor.transform
            : chickensList[index - 1].transform;

        Vector3 offset = followTarget.position - transform.position;

        float distance = offset.magnitude;

        if (distance > maximumDistance)
        {
            StopFollowing();
            return;
        }

        float remainingDistance = distance - followDistance;

        if (remainingDistance <= stopTolerance)
        {
            isMoving = false;
            return;
        }

        direction = offset.normalized;

        float movement = Mathf.Min(
            defaultSpeed * Time.deltaTime,
            remainingDistance
        );

        transform.position += direction * movement;

        isMoving = true;
    }
    private void StopFollowing()
    {
        chickensList.Remove(this);

        isMoving = false;
        state = ChickenState.ReturningHome;
    }

    private void ReturnHome()
    {
        direction = (spawnLocation - transform.position).normalized;

        transform.position = Vector3.MoveTowards(
            transform.position,
            spawnLocation,
            defaultSpeed * Time.deltaTime
        );

        if (transform.position == spawnLocation)
        {
            state = ChickenState.Idle;
            isMoving = false;
        }
        else
        {
            isMoving = true;
        }
    }

    private void ReturnNest()
    {
        if (nest == null)
        {
            state = ChickenState.ReturningHome;
            return;
        }

        isMoving = true;

        direction = (targetPosition - transform.position).normalized;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            defaultSpeed * Time.deltaTime
        );

        if (transform.position == targetPosition)
        {
            isMoving = false;
            state = ChickenState.OnNest;
        }
    }

    public bool TryAssignNest(Nest newNest)
    {
        if (nest != null || newNest == null)
            return false;

        nest = newNest;

        targetPosition = nest.transform.position;

        chickensList.Remove(this);

        state = ChickenState.ReturningNest;

        return true;
    }

    public void LeaveNest(Nest oldNest)
    {
        if (nest != oldNest)
            return;

        nest = null;

        if (state == ChickenState.OnNest ||
            state == ChickenState.Sleeping ||
            state == ChickenState.LayingEgg ||
            state == ChickenState.ReturningNest)
        {
            state = ChickenState.ReturningHome;
        }
    }

    private IEnumerator LayEgg()
    {
        state = ChickenState.LayingEgg;

        Nest layingNest = nest;

        yield return new WaitForSeconds(layEggTimer);

        if (state == ChickenState.LayingEgg &&
            layingNest != null &&
            nest == layingNest &&
            layingNest.chicken == this)
        {
            if (layingNest.Item == null &&
                appearance != null &&
                appearance.Egg != null)
            {
                layingNest.Item = appearance.Egg;
            }

            state = ChickenState.OnNest;
        }
    }
}