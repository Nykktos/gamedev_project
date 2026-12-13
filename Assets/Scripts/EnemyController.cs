using System.Collections;
using System.Collections.Generic;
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
    [SerializeField] private float patrolSpeed = 2f;

    [Header("Hearing")]
    [SerializeField] private float closeHearingRange = 2.5f;  // this close, he notices you outright and chases
    [SerializeField] private float wallMuffle = 0.5f;         // radius multiplier when a wall is between you
    [SerializeField] private float investigateWaitTime = 4f;
    private bool _isInvestigating;
    private bool _isInvestigateWaiting;
    private Vector3 _noisePos;

    [Header("Chase Settings")]
    [SerializeField] private float playerRunSpeed = 5f;       // Match this to your player's run speed
    [SerializeField] private float slowerThanPlayer = 0.5f;   // Enemy stays 0.5 slower than player
    [SerializeField] private float boostDuration = 1.5f;      // How long the quick start boost lasts
    [SerializeField] private float sightRange = 10f;          // Distance to spot the player
    [SerializeField] private float losePlayerRange = 15f;     // Distance to stop chasing
    [SerializeField] private float viewAngle = 110f;        // Total field of view in degrees
    [SerializeField] private float eyeHeight = 1.6f;        // Where the enemy "looks" from
    [SerializeField] private float playerTargetHeight = 1f; // Aim at the player's chest, not their feet
    [SerializeField] private LayerMask obstacleMask;        // Walls, doors, etc. that block sight

    [Header("Chase Memory")]
    [SerializeField] private float loseSightTime = 6f;     // Give up if he hasn't seen you for this long
    [SerializeField] private float doorNoticeRadius = 2.5f; // A door this close to you counts as "the one you went through"
    [SerializeField] private float doorOpenRange = 1.8f;    // Must be bigger than the agent's Stopping Distance

    private Vector3 _lastKnownPos;
    private Collider _lastSeenDoor;
    private float _lostSightTimer;

    private static readonly int AttackTrigger = Animator.StringToHash("Attack");

    [Header("Attack Settings")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackDuration = 1.2f;  // match your attack clip length
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackHitDelay = 0.4f;  // when the hit lands during the animation

    private bool _isAttacking;
    private float _nextAttackTime;

    [Header("Door Settings")]
    [SerializeField] private float doorCheckDistance = 1.5f;
    [SerializeField] private LayerMask doorLayer;
    [SerializeField] private float closeDoorDistance = 2.5f;  // how far past the door he is before closing it
    [SerializeField] private float playerNearDoorRange = 1.5f; // won't close a door the player is standing at

    private readonly List<Collider> _openedDoors = new List<Collider>();

    [Header("Audio")]
    [SerializeField] private AudioSource nearSource;       // looping "he's close" sound
    [SerializeField] private AudioSource stingSource;      // one-shot at chase start
    [SerializeField] private AudioSource chaseLoopSource;  // looping chase sound
    [SerializeField] private AudioClip stingClip;
    [SerializeField] private float nearRange = 12f;        // distance where the near sound starts
    [SerializeField] private float nearMaxVolume = 0.8f;
    [SerializeField] private float chaseLoopMaxVolume = 1f;
    [SerializeField] private float audioFadeSpeed = 1.5f;  // volume units per second
    [SerializeField] private float slowestBeatInterval = 1.4f;  // seconds between beats at the edge of nearRange
    [SerializeField] private float fastestBeatInterval = 0.4f;  // seconds between beats when he's right next to you

    [Header("Catch Settings")]
    [SerializeField] private LifeSystem lifeSystem;          // auto-found if empty
    [SerializeField] private float gameOverHoldTime = 2f;    // black screen time before the restart
    [SerializeField] private GameOverMenu gameOverMenu;      // auto-found if empty
    [SerializeField] private PlayerController playerController;  // auto-found if empty
    [SerializeField] private Inventory inventory;                // auto-found if empty
    [SerializeField] private CanvasGroup fadeCanvas;             // full-screen black image, alpha 0
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private float blackHoldTime = 0.5f;
    private bool _catchInProgress;
    [SerializeField] private float alarmGraceAfterCatch = 6f;
    private float _chaseAllowedTime;

    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private float _beatTimer;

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
        _startPosition = transform.position;
        _startRotation = transform.rotation;

        if (playerController == null && player != null)
            playerController = player.GetComponentInParent<PlayerController>();
        if (inventory == null)
            inventory = FindAnyObjectByType<Inventory>();
        if (lifeSystem == null)
            lifeSystem = FindAnyObjectByType<LifeSystem>();
        if (lifeSystem == null)
            lifeSystem = FindAnyObjectByType<LifeSystem>();
        if (gameOverMenu == null)
            gameOverMenu = FindAnyObjectByType<GameOverMenu>();
    }

    private void Start()
    {
        if (nearSource != null)
        {
            nearSource.loop = false;
            nearSource.volume = 0f;
        }

        if (chaseLoopSource != null)
        {
            chaseLoopSource.loop = true;
            chaseLoopSource.volume = 0f;
        }
        _agent.speed = patrolSpeed;
        GoToNextPatrolPoint();
    }

    private void Update()
    {
        if (_catchInProgress)
        {
            UpdateAnimations();
            UpdateAudio();
            return;
        }

        CheckForPlayer();
        CheckForDoors();

        if (_isAttacking)
        {
            FacePlayer();
            UpdateAnimations();
            UpdateAudio();
            return;
        }

        if (_isChasing)
            ChasePlayer();
        else
        {
            CloseDoorsBehindMe();

            if (_isInvestigating)
                Investigate();
            else
                Patrol();
        }

        UpdateAnimations();
        UpdateAudio();
    }

    private void OnEnable() { PlayerNoise.OnNoiseGenerated += OnNoiseHeard; }
    private void OnDisable()
    {
        PlayerNoise.OnNoiseGenerated -= OnNoiseHeard;
        if (nearSource != null) nearSource.Stop();
        if (chaseLoopSource != null) chaseLoopSource.Stop();
    }

    private void CheckForPlayer()
    {
        if (player == null) return;

        // Alarm: he always hunts the player, no sight needed, no giving up
        if (AlarmSystem.IsActive)
        {
            if (!_isChasing && !_isAttacking && Time.time >= _chaseAllowedTime) StartChase();
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (!_isChasing)
        {
            if (distanceToPlayer <= sightRange && CanSeePlayer())
                StartChase();
        }
        else if (distanceToPlayer >= losePlayerRange)
        {
            StopChase();
        }
    }

    private bool CanSeePlayer(bool ignoreAngle = false)
    {
        Vector3 eyePos = transform.position + Vector3.up * eyeHeight;
        Vector3 targetPos = player.position + Vector3.up * playerTargetHeight;
        Vector3 dirToPlayer = targetPos - eyePos;

        if (!ignoreAngle)
        {
            Vector3 flatDir = new Vector3(dirToPlayer.x, 0f, dirToPlayer.z);
            if (Vector3.Angle(transform.forward, flatDir) > viewAngle * 0.5f)
                return false;
        }

        if (Physics.Raycast(eyePos, dirToPlayer.normalized, dirToPlayer.magnitude, obstacleMask))
            return false;

        return true;
    }

    private void StartChase()
    {
        _isChasing = true;
        _isWaiting = false;
        _isInvestigating = false;
        _isInvestigateWaiting = false;
        StopAllCoroutines();
        _agent.isStopped = false;

        if (stingSource != null && stingClip != null)
            stingSource.PlayOneShot(stingClip);

        if (chaseLoopSource != null && !chaseLoopSource.isPlaying)
            chaseLoopSource.Play();

        // Start the quick boost timer
        _boostTimer = boostDuration;

        _lastKnownPos = player.position;
        _lastSeenDoor = null;
        _lostSightTimer = 0f;
    }

    private void StopChase()
    {
        _isChasing = false;
        _agent.speed = patrolSpeed;
        _isAttacking = false;
        _agent.isStopped = false;
        GoToNextPatrolPoint();
    }

    private void ChasePlayer()
    {
        TryAttack();
        if (_isAttacking) return;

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

        UpdateChaseTarget();
    }

    private void CheckForDoors()
    {
        // Cast a short ray from the enemy's chest forward to detect doors
        Vector3 rayOrigin = transform.position + Vector3.up * 1f;
        if (Physics.Raycast(rayOrigin, transform.forward, out RaycastHit hit, doorCheckDistance, doorLayer))
        {
            // Calls "OpenDoor" on whatever door script is attached to the door
            hit.collider.SendMessageUpwards("OpenDoor", SendMessageOptions.DontRequireReceiver);
            TrackDoor(hit.collider);
        }
    }

    private void Patrol()
    {
        if (_isWaiting || _agent.pathPending) return;

        if (_agent.remainingDistance <= _agent.stoppingDistance + 0.1f)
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
        bool isMoving = _agent.velocity.sqrMagnitude > 0.01f && !_agent.isStopped;

        _animator.SetBool(IsWalking, isMoving && !_isChasing);
        _animator.SetBool(IsRunning, isMoving && _isChasing);
        _animator.speed = 1f;
    }

    private void UpdateChaseTarget()
    {
        if (AlarmSystem.IsActive)
        {
            _lostSightTimer = 0f;
            _lastKnownPos = player.position;
            _lastSeenDoor = null;
            _agent.SetDestination(player.position);
            return;
        }

        if (CanSeePlayer(true))
        {
            _lostSightTimer = 0f;
            _lastKnownPos = player.position;
            _lastSeenDoor = FindDoorNear(player.position); // remember any door you're passing through
            _agent.SetDestination(player.position);
            return;
        }

        // Can't see the player: follow his trail instead of cheating
        _lostSightTimer += Time.deltaTime;

        if (_lastSeenDoor != null)
        {
            Vector3 doorCenter = _lastSeenDoor.bounds.center;

            // Walk to the nearest walkable spot beside the door, not the hinge
            if (NavMesh.SamplePosition(doorCenter, out NavMeshHit navHit, 2f, NavMesh.AllAreas))
                _agent.SetDestination(navHit.position);
            else
                _agent.SetDestination(doorCenter);

            // Distance to the door's surface, not its pivot
            Vector3 closestPoint = _lastSeenDoor.bounds.ClosestPoint(transform.position);
            if (Vector3.Distance(transform.position, closestPoint) <= doorOpenRange)
            {
                _lastSeenDoor.SendMessageUpwards("OpenDoor", SendMessageOptions.DontRequireReceiver);
                TrackDoor(_lastSeenDoor);
                _lastSeenDoor = null;
                _lostSightTimer = 0f;
                _agent.SetDestination(_lastKnownPos);
            }
        }
        else
        {
            _agent.SetDestination(_lastKnownPos);
        }

        if (_lostSightTimer >= loseSightTime)
            StopChase();
    }

    private Collider FindDoorNear(Vector3 position)
    {
        Collider[] doors = Physics.OverlapSphere(position, doorNoticeRadius, doorLayer);
        Collider closest = null;
        float best = float.MaxValue;

        foreach (var d in doors)
        {
            float dist = (d.bounds.center - position).sqrMagnitude;
            if (dist < best)
            {
                best = dist;
                closest = d;
            }
        }
        return closest;
    }

    // Attack Methods
    private void TryAttack()
    {
        if (_isAttacking || Time.time < _nextAttackTime) return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= attackRange && CanSeePlayer(true))
            StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        _isAttacking = true;
        _catchInProgress = true;
        _agent.isStopped = true;
        _agent.velocity = Vector3.zero;

        // Freeze the player and make them look at the enemy
        if (playerController != null) playerController.LockPlayer(transform);

        _animator.SetTrigger(AttackTrigger);

        // Let the attack/catch animation play out
        yield return new WaitForSeconds(attackDuration);

        yield return StartCoroutine(Fade(1f));   // to black

        bool gameOver = lifeSystem != null && lifeSystem.LoseLife();

        if (gameOver)
        {
            if (gameOverMenu != null)
            {
                gameOverMenu.ShowGameOver();
            }
            else
            {
                SaveSystem.StartNewRun();
                yield return new WaitForSeconds(gameOverHoldTime);
                lifeSystem.RestartGame();
            }
            yield break;
        }

        ResetAfterCatch();

        yield return new WaitForSeconds(blackHoldTime);

        if (playerController != null) playerController.UnlockPlayer();
        yield return StartCoroutine(Fade(0f));   // back to the game
        _catchInProgress = false;
        _chaseAllowedTime = Time.time + alarmGraceAfterCatch;
    }

    private void ResetAfterCatch()
    {
        // Reset the enemy (don't call StopAllCoroutines here, it would kill this routine)
        _agent.Warp(_startPosition);
        transform.rotation = _startRotation;
        _currentPatrolIndex = 0;
        _isWaiting = false;
        _isInvestigating = false;
        _isInvestigateWaiting = false;
        _animator.ResetTrigger(AttackTrigger);
        StopChase();   // clears chasing/attacking and resumes patrol
        _nextAttackTime = Time.time + attackCooldown;

        // Reset the player and items
        if (inventory != null) inventory.ReturnAllItems();
        if (playerController != null) playerController.Respawn();
        DoorResetManager.ResetAllDoors();
        _openedDoors.Clear();
    }

    private IEnumerator Fade(float target)
    {
        if (fadeCanvas == null)
        {
            yield return new WaitForSeconds(fadeDuration);
            yield break;
        }

        float start = fadeCanvas.alpha;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            fadeCanvas.alpha = Mathf.Lerp(start, target, t / fadeDuration);
            yield return null;
        }
        fadeCanvas.alpha = target;
    }

    private void FacePlayer()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;

        transform.rotation = Quaternion.Slerp(
            transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
    }

    private void OnNoiseHeard(Vector3 noisePos, float radius)
    {

        if (_isAttacking || _catchInProgress) return;

        // Walls muffle sound
        Vector3 earPos = transform.position + Vector3.up * eyeHeight;
        if (Physics.Linecast(earPos, noisePos + Vector3.up * playerTargetHeight, obstacleMask))
            radius *= wallMuffle;

        float dist = Vector3.Distance(transform.position, noisePos);
        if (dist > radius) return;

        // Already chasing: the noise updates where he thinks you are
        if (_isChasing)
        {
            _lastKnownPos = noisePos;
            _lostSightTimer = 0f;
            return;
        }

        // Very close: he notices you directly
        if (dist <= closeHearingRange)
        {
            StartChase();
            return;
        }

        // Otherwise go investigate
        StartInvestigating(noisePos);
    }

    private void StartInvestigating(Vector3 noisePos)
    {
        StopAllCoroutines();
        _isWaiting = false;
        _isInvestigateWaiting = false;
        _isInvestigating = true;

        _noisePos = NavMesh.SamplePosition(noisePos, out NavMeshHit hit, 3f, NavMesh.AllAreas)
            ? hit.position
            : noisePos;

        _agent.isStopped = false;
        _agent.speed = patrolSpeed;
        _agent.SetDestination(_noisePos);
    }

    private void Investigate()
    {
        if (_isInvestigateWaiting || _agent.pathPending) return;

        if (_agent.remainingDistance <= _agent.stoppingDistance + 0.1f)
            StartCoroutine(InvestigateRoutine());
    }

    private IEnumerator InvestigateRoutine()
    {
        _isInvestigateWaiting = true;
        _agent.isStopped = true;

        yield return new WaitForSeconds(investigateWaitTime);

        _agent.isStopped = false;
        _isInvestigating = false;
        _isInvestigateWaiting = false;

        // Go back to the patrol point he was heading to before
        int len = patrolPoints.Length;
        if (len > 0)
            _currentPatrolIndex = (_currentPatrolIndex - 1 + len) % len;
        GoToNextPatrolPoint();
    }

    private void UpdateAudio()
    {
        float step = audioFadeSpeed * Time.deltaTime;

        // Near sound: only when NOT chasing, louder the closer he is
        if (nearSource != null && nearSource.clip != null)
        {
            float nearTarget = 0f;
            float closeness = 0f;   // 0 = edge of range, 1 = on top of you

            if (!_isChasing && player != null)
            {
                float dist = Vector3.Distance(transform.position, player.position);
                if (dist <= nearRange)
                {
                    closeness = 1f - dist / nearRange;
                    nearTarget = closeness * nearMaxVolume;
                }
            }

            nearSource.volume = Mathf.MoveTowards(nearSource.volume, nearTarget, step);

            if (closeness > 0f)
            {
                _beatTimer -= Time.deltaTime;
                if (_beatTimer <= 0f)
                {
                    nearSource.PlayOneShot(nearSource.clip);
                    _beatTimer = Mathf.Lerp(slowestBeatInterval, fastestBeatInterval, closeness);
                }
            }
            else
            {
                _beatTimer = 0f;   // first beat plays immediately when he comes into range
            }
        }

        // Chase loop: fades in while chasing, fades out and stops when the chase ends
        if (chaseLoopSource != null)
        {
            float chaseTarget = _isChasing ? chaseLoopMaxVolume : 0f;
            chaseLoopSource.volume = Mathf.MoveTowards(chaseLoopSource.volume, chaseTarget, step);

            if (!_isChasing && chaseLoopSource.volume <= 0f && chaseLoopSource.isPlaying)
                chaseLoopSource.Stop();
        }
    }

    private void TrackDoor(Collider door)
    {
        if (door != null && !_openedDoors.Contains(door))
            _openedDoors.Add(door);
    }

    private void CloseDoorsBehindMe()
    {
        for (int i = _openedDoors.Count - 1; i >= 0; i--)
        {
            Collider door = _openedDoors[i];
            if (door == null) { _openedDoors.RemoveAt(i); continue; }

            // Still close to the door: he hasn't finished passing through
            Vector3 enemyClosest = door.bounds.ClosestPoint(transform.position);
            if (Vector3.Distance(transform.position, enemyClosest) < closeDoorDistance) continue;

            // Don't shut a door on the player
            if (player != null)
            {
                Vector3 playerClosest = door.bounds.ClosestPoint(player.position);
                if (Vector3.Distance(player.position, playerClosest) < playerNearDoorRange) continue;
            }

            door.SendMessageUpwards("CloseDoor", SendMessageOptions.DontRequireReceiver);
            _openedDoors.RemoveAt(i);
        }
    }
}