using System.Collections;
using UnityEngine;
using TMPro;

public class CCTVMenuEffect : MonoBehaviour
{
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");

    [System.Serializable]
    public class CameraFeed
    {
        public string label = "CAM 01 - MAIN HALL";
        public Transform cameraSpot;        // Drag CamSpot_1, CamSpot_2, or CamSpot_3 here
        public Transform[] roamWaypoints;   // Waypoints in this camera's area for him to walk between
    }

    [Header("3 CCTV Camera Feeds")]
    [SerializeField] private Camera cctvCamera;
    [SerializeField] private CameraFeed[] feeds;
    [SerializeField] private TMP_Text camLabelText;

    [Header("Invisible Roaming Enemy")]
    [SerializeField] private Transform decoyEnemy;
    [SerializeField] private Animator enemyAnimator;
    [SerializeField] private float roamSpeed = 1.4f;

    [Header("Glitch & Flicker Settings")]
    [SerializeField] private float switchInterval = 4.5f;   // Switches camera & triggers full glitch every 4.5s
    [SerializeField] private float glitchDuration = 0.4f;
    [SerializeField] private int rapidFlickers = 6;
    [SerializeField] private float fovKick = 5f;
    [SerializeField] private CanvasGroup glitchOverlay;     // Static UI image (Blocks Raycasts OFF)
    [SerializeField] private RectTransform glitchRect;

    [Header("Stray Mid-Roam Flickers (Optional)")]
    [SerializeField] private bool randomStrayFlickers = true;
    [SerializeField] private float minStrayDelay = 1.2f;
    [SerializeField] private float maxStrayDelay = 2.6f;

    [Header("Audio")]
    [SerializeField] private AudioSource staticSource;
    [SerializeField] private AudioClip[] glitchClips;

    private Renderer[] _enemyRenderers;
    private Light[] _enemyLights;
    private int _currentFeedIndex = 0;
    private int _waypointIndex = 0;
    private float _baseFov;
    private bool _isGlitching;

    private void Awake()
    {
        if (cctvCamera == null) cctvCamera = Camera.main;
        if (cctvCamera != null) _baseFov = cctvCamera.fieldOfView;

        if (decoyEnemy != null)
        {
            if (enemyAnimator == null) enemyAnimator = decoyEnemy.GetComponent<Animator>();
            _enemyRenderers = decoyEnemy.GetComponentsInChildren<Renderer>(true);
            _enemyLights = decoyEnemy.GetComponentsInChildren<Light>(true);
        }

        if (glitchOverlay != null)
        {
            glitchOverlay.alpha = 0f;
            glitchOverlay.blocksRaycasts = false;
        }
    }

    private void Start()
    {
        SetEnemyVisible(false);
        ApplyFeed(0, snapEnemyToStart: true);

        StartCoroutine(CCTVCycleRoutine());
        if (randomStrayFlickers)
            StartCoroutine(StrayFlickerRoutine());
    }

    private void Update()
    {
        RoamEnemyContinuously();
    }

    private void RoamEnemyContinuously()
    {
        if (decoyEnemy == null || feeds == null || feeds.Length == 0) return;

        Transform[] points = feeds[_currentFeedIndex].roamWaypoints;
        if (points == null || points.Length < 2)
        {
            if (enemyAnimator != null) enemyAnimator.SetBool(IsWalking, false);
            return;
        }

        Transform target = points[_waypointIndex % points.Length];
        if (target == null) return;

        Vector3 targetPos = new Vector3(target.position.x, decoyEnemy.position.y, target.position.z);
        Vector3 dir = targetPos - decoyEnemy.position;

        if (dir.sqrMagnitude > 0.05f)
        {
            decoyEnemy.position = Vector3.MoveTowards(decoyEnemy.position, targetPos, roamSpeed * Time.deltaTime);
            Quaternion lookRot = Quaternion.LookRotation(dir.normalized);
            decoyEnemy.rotation = Quaternion.Slerp(decoyEnemy.rotation, lookRot, Time.deltaTime * 5f);

            if (enemyAnimator != null) enemyAnimator.SetBool(IsWalking, true);
        }
        else
        {
            _waypointIndex = (_waypointIndex + 1) % points.Length;
        }
    }

    private IEnumerator CCTVCycleRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(switchInterval);
            yield return StartCoroutine(GlitchAndSwitchRoutine());
        }
    }

    // Occasional 1-frame apparition flicker while walking invisibly between camera switches
    private IEnumerator StrayFlickerRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minStrayDelay, maxStrayDelay));
            if (_isGlitching) continue;

            SetEnemyVisible(true);
            if (glitchOverlay != null) glitchOverlay.alpha = 0.25f;
            if (glitchRect != null) glitchRect.anchoredPosition = new Vector2(Random.Range(-15f, 15f), 0f);

            yield return new WaitForSeconds(0.07f);

            SetEnemyVisible(false);
            if (glitchOverlay != null) glitchOverlay.alpha = 0f;
            if (glitchRect != null) glitchRect.anchoredPosition = Vector2.zero;
        }
    }

    private IEnumerator GlitchAndSwitchRoutine()
    {
        _isGlitching = true;

        if (staticSource != null && glitchClips != null && glitchClips.Length > 0)
            staticSource.PlayOneShot(glitchClips[Random.Range(0, glitchClips.Length)]);

        float stepTime = glitchDuration / Mathf.Max(1, rapidFlickers);
        int nextFeed = (feeds != null && feeds.Length > 0)
            ? (_currentFeedIndex + 1) % feeds.Length
            : 0;

        for (int i = 0; i < rapidFlickers; i++)
        {
            // Switch camera feed mid-glitch and start enemy walking in the new room
            if (i == rapidFlickers / 2)
                ApplyFeed(nextFeed, snapEnemyToStart: true);

            // Flicker ON at his current walking position (no random teleporting)
            SetEnemyVisible(true);
            if (glitchOverlay != null) glitchOverlay.alpha = Random.Range(0.55f, 0.95f);
            if (glitchRect != null) glitchRect.anchoredPosition = new Vector2(Random.Range(-35f, 35f), Random.Range(-20f, 20f));
            if (cctvCamera != null) cctvCamera.fieldOfView = _baseFov + Random.Range(-fovKick, fovKick);

            yield return new WaitForSeconds(stepTime * 0.5f);

            // Flicker OFF while he keeps walking invisibly
            SetEnemyVisible(false);
            if (glitchOverlay != null) glitchOverlay.alpha = 0.15f;
            yield return new WaitForSeconds(stepTime * 0.5f);
        }

        // Return to clean feed with enemy invisible again
        SetEnemyVisible(false);
        if (glitchOverlay != null) glitchOverlay.alpha = 0f;
        if (glitchRect != null) glitchRect.anchoredPosition = Vector2.zero;
        if (cctvCamera != null) cctvCamera.fieldOfView = _baseFov;

        _isGlitching = false;
    }

    private void ApplyFeed(int feedIndex, bool snapEnemyToStart)
    {
        if (feeds == null || feeds.Length == 0 || cctvCamera == null) return;

        _currentFeedIndex = Mathf.Clamp(feedIndex, 0, feeds.Length - 1);
        CameraFeed feed = feeds[_currentFeedIndex];

        if (feed.cameraSpot != null)
        {
            cctvCamera.transform.position = feed.cameraSpot.position;
            cctvCamera.transform.rotation = feed.cameraSpot.rotation;
        }

        if (camLabelText != null)
            camLabelText.text = feed.label;

        if (snapEnemyToStart && decoyEnemy != null && feed.roamWaypoints != null && feed.roamWaypoints.Length > 0)
        {
            Transform startWp = feed.roamWaypoints[0];
            if (startWp != null)
            {
                decoyEnemy.position = startWp.position;
                decoyEnemy.rotation = startWp.rotation;
                _waypointIndex = feed.roamWaypoints.Length > 1 ? 1 : 0;
            }
        }
    }

    private void SetEnemyVisible(bool visible)
    {
        if (_enemyRenderers != null)
        {
            foreach (var r in _enemyRenderers)
                if (r != null) r.enabled = visible;
        }
        if (_enemyLights != null)
        {
            foreach (var l in _enemyLights)
                if (l != null) l.enabled = visible;
        }
    }
}