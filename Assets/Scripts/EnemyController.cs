using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyController : MonoBehaviour
{
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");
    private static readonly int IsRunning = Animator.StringToHash("IsRunning");

    [Header("References")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private Transform player;

    [Header("Patrol Settings")]
    [SerializeField] private float patrolWaitTime = 2f;
    [SerializeField] private float stopAtDistance = 0.5f;
    [SerializeField] private float patrolSpeed = 2f;

    [Header("Chase Settings")]
    [SerializeField] private float playerRunSpeed = 5f;       // Match this to your player's run speed
    [SerializeField] private float slowerThanPlayer = 0.5f;   // Enemy stays 0.5 slower than player
    [SerializeField] private float boostDuration = 1.5f;      // How long the quick start boost lasts
    [SerializeField] private float sightRange = 10f;          // Distance to spot the player
    [SerializeField] private float losePlayerRange = 15f;     // Distance to stop chasing

    [Header("Door Settings")]
    [SerializeField] private float doorCheckDistance = 1.5f;
    [SerializeField] private LayerMask doorLayer;

    private NavMeshAgent _agent;
    private Animator _animator;
    private int _currentPatrolIndex;
    private bool _isWaiting;
    private bool _isChasing;
    private float _boostTimer;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        _agent.speed = patrolSpeed;
        GoToNextPatrolPoint();
    }

    private void Update()
    {
        CheckForPlayer();
        CheckForDoors();

        if (_isChasing)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
        }

        UpdateAnimations();
    }

    private void CheckForPlayer()
    {
        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (!_isChasing && distanceToPlayer <= sightRange)
        {
            StartChase();
        }
        else if (_isChasing && distanceToPlayer >= losePlayerRange)
        {
            StopChase();
        }
    }

    private void StartChase()
    {
        _isChasing = true;
        _isWaiting = false;
        StopAllCoroutines();
        _agent.isStopped = false;

        // Start the quick boost timer
        _boostTimer = boostDuration;
    }

    private void StopChase()
    {
        _isChasing = false;
        _agent.speed = patrolSpeed;
        GoToNextPatrolPoint();
    }

    private void ChasePlayer()
    {
        // During the quick boost, match player speed (never faster).
        // After the boost ends, drop to 0.5 slower than the player.
        if (_boostTimer > 0f)
        {
            _boostTimer -= Time.deltaTime;
            _agent.speed = playerRunSpeed;
        }
        else
        {
            _agent.speed = Mathf.Max(0.5f, playerRunSpeed - slowerThanPlayer);
        }

        _agent.SetDestination(player.position);
    }

    private void CheckForDoors()
    {
        // Cast a short ray from the enemy's chest forward to detect doors
        Vector3 rayOrigin = transform.position + Vector3.up * 1f;
        if (Physics.Raycast(rayOrigin, transform.forward, out RaycastHit hit, doorCheckDistance, doorLayer))
        {
            // Calls "OpenDoor" on whatever door script is attached to the door
            hit.collider.SendMessage("OpenDoor", SendMessageOptions.DontRequireReceiver);
        }
    }

    private void Patrol()
    {
        if (_isWaiting) return;
        if (!_agent.pathPending && _agent.remainingDistance <= stopAtDistance)
        {
            StartCoroutine(WaitAtPatrolPoint());
        }
    }

    private IEnumerator WaitAtPatrolPoint()
    {
        _isWaiting = true;
        _agent.isStopped = true;

        yield return new WaitForSeconds(patrolWaitTime);

        _agent.isStopped = false;
        GoToNextPatrolPoint();
        _isWaiting = false;
    }

    private void GoToNextPatrolPoint()
    {
        if (patrolPoints.Length == 0) return;

        _agent.SetDestination(patrolPoints[_currentPatrolIndex].position);
        _currentPatrolIndex = (_currentPatrolIndex + 1) % patrolPoints.Length;
    }

    private void UpdateAnimations()
{
    bool isMoving = _agent.velocity.sqrMagnitude > 0.01f;
    _animator.SetBool(IsWalking, isMoving);

    // Speed up the walk animation slightly while chasing so it doesn't look like it's sliding
    _animator.speed = _isChasing ? 1.5f : 1f;
}
}