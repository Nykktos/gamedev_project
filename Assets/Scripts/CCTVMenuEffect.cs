using System.Collections;
using UnityEngine;
using UnityEngine.Video;
using TMPro;

public class CCTVMenuEffect : MonoBehaviour
{
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");

    [System.Serializable]
    public class CameraFeed
    {
        public string label = "CAM 01 - MAIN HALL";
        public Transform cameraSpot;
        public Transform[] roamWaypoints;
    }

    [Header("3 CCTV Camera Feeds")]
    [SerializeField] private Camera cctvCamera;
    [SerializeField] private CameraFeed[] feeds;
    [SerializeField] private TMP_Text camLabelText;

    [Header("Invisible Roaming Enemy")]
    [SerializeField] private Transform decoyEnemy;
    [SerializeField] private Animator enemyAnimator;
    [SerializeField] private float roamSpeed = 1.4f;

    [Header("VHS & Additional Glitch VFX")]
    [SerializeField] private RectTransform vhsRect;           // Drag VHSVideoUI here so VHS jitters during glitches
    [SerializeField] private GameObject glitchVFXObject;      // Drag GlitchVFX here (works for Option A or B)
    [SerializeField] private VideoPlayer glitchVideoPlayer; // Option A only: drag GlitchVFX's VideoPlayer here (leave empty for Option B)

    [Header("Glitch Audio")]
    [SerializeField] private AudioSource staticSource;
    [SerializeField] private AudioClip[] glitchClips;

    [Header("Timing & Flicker")]
    [SerializeField] private float switchInterval = 4.5f;
    [SerializeField] private float glitchDuration = 0.45f;
    [SerializeField] private int rapidFlickers = 5;
    [SerializeField] private float fovKick = 4f;

    private Renderer[] _enemyRenderers;
    private Light[] _enemyLights;
    private int _currentFeedIndex = 0;
    private int _waypointIndex = 0;
    private float _baseFov;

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

        if (glitchVFXObject != null) glitchVFXObject.SetActive(false);
        if (glitchVideoPlayer != null) glitchVideoPlayer.Prepare();
    }

    private void Start()
    {
        SetEnemyVisible(false);
        ApplyFeed(0, snapEnemyToStart: true);
        StartCoroutine(CCTVCycleRoutine());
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
            decoyEnemy.rotation = Quaternion.Slerp(decoyEnemy.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 5f);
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

    private IEnumerator GlitchAndSwitchRoutine()
    {
        if (glitchVFXObject != null) glitchVFXObject.SetActive(true);
        if (glitchVideoPlayer != null)
        {
            glitchVideoPlayer.time = 0;
            glitchVideoPlayer.Play();
        }
        if (staticSource != null && glitchClips != null && glitchClips.Length > 0)
            staticSource.PlayOneShot(glitchClips[Random.Range(0, glitchClips.Length)]);

        float stepTime = glitchDuration / Mathf.Max(1, rapidFlickers);
        int nextFeed = (feeds != null && feeds.Length > 0)
            ? (_currentFeedIndex + 1) % feeds.Length
            : 0;

        for (int i = 0; i < rapidFlickers; i++)
        {
            if (i == rapidFlickers / 2)
                ApplyFeed(nextFeed, snapEnemyToStart: true);

            SetEnemyVisible(true);
            if (glitchVFXObject != null) glitchVFXObject.SetActive(true);
            if (cctvCamera != null) cctvCamera.fieldOfView = _baseFov + Random.Range(-fovKick, fovKick);
            if (vhsRect != null) vhsRect.anchoredPosition = new Vector2(Random.Range(-15f, 15f), Random.Range(-8f, 8f));
            yield return new WaitForSeconds(stepTime * 0.5f);

            SetEnemyVisible(false);
            if (glitchVideoPlayer == null && glitchVFXObject != null) glitchVFXObject.SetActive(false);
            yield return new WaitForSeconds(stepTime * 0.5f);
        }

        SetEnemyVisible(false);
        if (glitchVideoPlayer != null) glitchVideoPlayer.Stop();
        if (glitchVFXObject != null) glitchVFXObject.SetActive(false);
        if (cctvCamera != null) cctvCamera.fieldOfView = _baseFov;
        if (vhsRect != null) vhsRect.anchoredPosition = Vector2.zero;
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
            foreach (var r in _enemyRenderers)
                if (r != null) r.enabled = visible;

        if (_enemyLights != null)
            foreach (var l in _enemyLights)
                if (l != null) l.enabled = visible;
    }
}