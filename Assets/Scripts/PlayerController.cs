using NUnit.Framework.Constraints;
using System.Collections.Specialized;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float WalkSpeed = 5.0f;
    [SerializeField] private float RunningSpeed = 9.0f;
    public Image StaminaBar;
    public float Stamina, MaxStamina, StaminaRegen;
    public float RunCost;
    [SerializeField] public float MinSprintStamina;
    [Header("Stamina Bar Colors")]
    [SerializeField] private Color FullStaminaColor = Color.green;
    [SerializeField] private Color LowStaminaColor = Color.red;
    private bool canSprint = true;
    private bool hasPantedThisDrain = false;

    [Header("Crouching")]
    [SerializeField] private float CrouchSpeed = 2.5f;
    [SerializeField] private float CrouchHeight = 1.0f;
    [SerializeField] private float CrouchCameraHeight = 0.5f;
    [SerializeField] private float CrouchTransitionSpeed = 8f;

    private float standingHeight;
    private Vector3 standingCenter;
    private float standingCameraHeight;
    private bool isCrouching = false;
    private InputAction crouchInput;

    [SerializeField] private float JumpForce = 8.0f;
    [SerializeField] private float Gravity = 28.0f;

    [SerializeField] private float LookSensitivity = 0.2f;
    [SerializeField] private float LookAngleLimit = 80.0f;

    private Camera mainCamera;
    private CharacterController characterController;

    private InputAction moveInput;
    private InputAction runInput;

    private float currentMoveSpeed = 0f;
    private Vector3 moveDirection = Vector3.zero;
    private float lookAngle = 0f;

    //Camera Movement
    [Header("Camera Bobbing")]
    [SerializeField] private float WalkBobSpeed = 8f;
    [SerializeField] private float RunBobSpeed = 13f;

    [SerializeField] private float WalkBobAmount = 0.04f;
    [SerializeField] private float RunBobAmount = 0.09f;
    [SerializeField] private float BobSmoothness = 8f;
    private Vector3 cameraStartPosition;
    private Vector3 currentCameraPosition;
    private float bobTimer = 0f;

    [Header("Footsteps")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip[] FootstepSounds;
    [SerializeField] private float WalkStepInterval = 0.5f;
    [SerializeField] private float RunStepInterval = 0.3f;
    [SerializeField] private float CrouchStepInterval = 0.8f;
    private float footstepTimer = 0f;
    private int lastFootstepIndex = -1;

    [Header("Movement Noise")]
    [SerializeField] private float CrouchNoiseRadius = 3f;
    [SerializeField] private float WalkNoiseRadius = 8f;
    [SerializeField] private float RunNoiseRadius = 15f;

    private PlayerNoise playerNoise;

    [Header("Panting")]
    [SerializeField] private AudioSource pantingSource;
    [SerializeField] private AudioClip[] PantingSounds;
    [SerializeField] private float PantingThreshold = 0f;
    [SerializeField] private float PantingStopThreshold = 40f;
    private int lastPantingIndex = -1;

    [Header("Catch")]
    [SerializeField] private Transform respawnPoint;   // optional; leave empty to use the starting position
    [SerializeField] private float lockLookSpeed = 6f;
    private bool isLocked;
    private Transform lockLookTarget;
    private Vector3 startPosition;
    private Quaternion startRotation;

    public bool IsLocked => isLocked;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mainCamera = GetComponentInChildren<Camera>();
        characterController = GetComponentInChildren<CharacterController>();
        cameraStartPosition = mainCamera.transform.localPosition;
        currentCameraPosition = cameraStartPosition;

        playerNoise = GetComponent<PlayerNoise>();

        moveInput = InputSystem.actions.FindAction("Move");
        runInput = InputSystem.actions.FindAction("Sprint");

        crouchInput = InputSystem.actions.FindAction("Crouch");

        // Store original standing dimensions
        standingHeight = characterController.height;
        standingCenter = characterController.center;
        standingCameraHeight = cameraStartPosition.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        currentMoveSpeed = WalkSpeed;
        Stamina = MaxStamina;
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    // Update is called once per frame
    void Update()
    {
        if (isLocked)
        {
            HandleLockedState();
            return;
        }

        Vector2 moveVector = moveInput.ReadValue<Vector2>();
        Vector2 mouseDelta = new Vector2(Mouse.current.delta.x.ReadValue(), Mouse.current.delta.y.ReadValue());

        // Check if player is moving and holding sprint
        bool isMoving = moveVector.magnitude > 0.1f;

        // Stop sprinting when stamina is depleted to 10
        if (Stamina <= MinSprintStamina)
        {
            canSprint = false;
        }

        // Allow sprinting again when stamina recovers to 45
        if (Stamina >= 45f)
        {
            canSprint = true;
        }

        bool isRunning = runInput.IsPressed() && isMoving && canSprint && !isCrouching;

        if (isRunning)
        {
            Stamina -= RunCost * Time.deltaTime;
        }
        else
        {
            Stamina += StaminaRegen * Time.deltaTime;
        }

        Stamina = Mathf.Clamp(Stamina, 0, MaxStamina);

        if (isCrouching)
        {
            currentMoveSpeed = CrouchSpeed;
        }
        else
        {
            currentMoveSpeed = isRunning ? RunningSpeed : WalkSpeed;
        }

        float staminaPercentage = MaxStamina > 0 ? Stamina / MaxStamina : 0;

        StaminaBar.fillAmount = staminaPercentage;
        StaminaBar.color = Color.Lerp(LowStaminaColor, FullStaminaColor, staminaPercentage);

        HandleMovement(moveVector);
        HandleLooking(mouseDelta);
        HandleCrouching();
        HandleCameraBobbing(isMoving, isRunning);
        HandleFootsteps(isMoving, isRunning);
        HandlePanting();
    }

    private void HandleMovement(Vector2 moveVector)
    {
        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        Vector2 newSpeed = new Vector2(
            moveVector.y * currentMoveSpeed,
            moveVector.x * currentMoveSpeed
        );

        Vector3 horizontalMovement =
            (forward * newSpeed.x) + (right * newSpeed.y);

        moveDirection.x = horizontalMovement.x;
        moveDirection.z = horizontalMovement.z;

        // Apply gravity
        if (characterController.isGrounded)
        {
            moveDirection.y = -2f;
        }
        else
        {
            moveDirection.y -= Gravity * Time.deltaTime;
        }

        characterController.Move(moveDirection * Time.deltaTime);
    }

    private void HandleLooking(Vector2 mouseDelta)
    {
        lookAngle += -mouseDelta.y * LookSensitivity;
        lookAngle = Mathf.Clamp(lookAngle, -LookAngleLimit, LookAngleLimit);

        mainCamera.transform.localRotation = Quaternion.Euler(lookAngle, 0, 0);
        transform.rotation *= Quaternion.Euler(0, mouseDelta.x * LookSensitivity, 0);
    }

    private void HandleCameraBobbing(bool isMoving, bool isRunning)
    {
        float bobSpeed = isRunning ? RunBobSpeed : WalkBobSpeed;
        float bobAmount = isRunning ? RunBobAmount : WalkBobAmount;

        Vector3 targetPosition = currentCameraPosition;

        if (isMoving && characterController.isGrounded)
        {
            bobTimer += Time.deltaTime * bobSpeed;

            targetPosition.y += Mathf.Sin(bobTimer) * bobAmount;
            targetPosition.x += Mathf.Cos(bobTimer / 2f) * bobAmount * 0.5f;
        }
        else
        {
            bobTimer = 0f;
        }

        mainCamera.transform.localPosition = Vector3.Lerp(
            mainCamera.transform.localPosition,
            targetPosition,
            Time.deltaTime * BobSmoothness
        );
    }
    private void HandleFootsteps(bool isMoving, bool isRunning)
    {
        if (footstepSource == null || FootstepSounds == null)
            return;

        if (isMoving && characterController.isGrounded)
        {
            float stepInterval;
            float noiseRadius;

            if (isCrouching)
            {
                stepInterval = CrouchStepInterval;
                noiseRadius = CrouchNoiseRadius;
            }
            else if (isRunning)
            {
                stepInterval = RunStepInterval;
                noiseRadius = RunNoiseRadius;
            }
            else
            {
                stepInterval = WalkStepInterval; 
                noiseRadius = WalkNoiseRadius;
            }

            footstepTimer += Time.deltaTime;

            if (footstepTimer >= stepInterval)
            {
                PlayRandomFootstep();
                playerNoise?.GenerateNoise(noiseRadius);
                footstepTimer = 0f;
            }
        }
        else
        {
            footstepTimer = 0f;
        }
    }
    private void PlayRandomFootstep()
    {
        if (FootstepSounds.Length == 0)
            return;

        int randomIndex;

        do
        {
            randomIndex = Random.Range(0, FootstepSounds.Length);
        }
        while (randomIndex == lastFootstepIndex && FootstepSounds.Length > 1);

        lastFootstepIndex = randomIndex;

        footstepSource.PlayOneShot(FootstepSounds[randomIndex]);
    }
    private void HandlePanting()
    {
        if (pantingSource == null || PantingSounds.Length == 0)
            return;

        // Play panting only once when stamina reaches zero
        if (Stamina <= PantingThreshold && !hasPantedThisDrain)
        {
            PlayRandomPanting();
            hasPantedThisDrain = true;
        }

        // Stop panting when stamina recovers
        if (Stamina >= PantingStopThreshold)
        {
            if (pantingSource.isPlaying)
            {
                pantingSource.Stop();
            }

            hasPantedThisDrain = false;
        }
    }
    private void PlayRandomPanting()
    {
        int randomIndex;

        do
        {
            randomIndex = Random.Range(0, PantingSounds.Length);
        }
        while (randomIndex == lastPantingIndex && PantingSounds.Length > 1);

        lastPantingIndex = randomIndex;

        pantingSource.clip = PantingSounds[randomIndex];
        pantingSource.loop = true;
        pantingSource.Play();
    }

    private void HandleCrouching()
    {
        isCrouching = crouchInput.IsPressed();

        float targetHeight = isCrouching ? CrouchHeight : standingHeight;
        float targetCameraHeight = isCrouching
            ? CrouchCameraHeight
            : cameraStartPosition.y;

        // Adjust Character Controller height
        characterController.height = Mathf.Lerp(
            characterController.height,
            targetHeight,
            Time.deltaTime * CrouchTransitionSpeed
        );

        // Keep feet in the same position
        characterController.center = new Vector3(
            standingCenter.x,
            standingCenter.y - (standingHeight - characterController.height) / 2f,
            standingCenter.z
        );

        // Adjust camera position
        currentCameraPosition.y = Mathf.Lerp(
            currentCameraPosition.y,
            targetCameraHeight,
            Time.deltaTime * CrouchTransitionSpeed
        );
    }

    public void LockPlayer(Transform lookAt = null)
    {
        isLocked = true;
        lockLookTarget = lookAt;
        moveDirection = Vector3.zero;
        footstepTimer = 0f;
    }

    public void UnlockPlayer()
    {
        isLocked = false;
        lockLookTarget = null;
    }

    private void HandleLockedState()
    {
        // Turn to face the enemy
        if (lockLookTarget != null)
        {
            Vector3 toTarget = (lockLookTarget.position + Vector3.up * 1.5f) - mainCamera.transform.position;
            Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);

            if (flat.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, Quaternion.LookRotation(flat), Time.deltaTime * lockLookSpeed);

                float pitch = -Mathf.Atan2(toTarget.y, flat.magnitude) * Mathf.Rad2Deg;
                lookAngle = Mathf.Lerp(lookAngle, Mathf.Clamp(pitch, -LookAngleLimit, LookAngleLimit),
                    Time.deltaTime * lockLookSpeed);
                mainCamera.transform.localRotation = Quaternion.Euler(lookAngle, 0, 0);
            }
        }

        // No horizontal movement, but still obey gravity
        moveDirection.x = 0f;
        moveDirection.z = 0f;
        moveDirection.y = characterController.isGrounded ? -2f : moveDirection.y - Gravity * Time.deltaTime;
        characterController.Move(moveDirection * Time.deltaTime);
    }

    public void Respawn()
    {
        Vector3 pos = respawnPoint != null ? respawnPoint.position : startPosition;
        Quaternion rot = respawnPoint != null ? respawnPoint.rotation : startRotation;

        // CharacterController overrides direct teleports unless disabled first
        characterController.enabled = false;
        transform.SetPositionAndRotation(pos, rot);
        characterController.enabled = true;

        moveDirection = Vector3.zero;
        lookAngle = 0f;
        mainCamera.transform.localRotation = Quaternion.identity;

        Stamina = MaxStamina;
        canSprint = true;
        hasPantedThisDrain = false;
        if (pantingSource != null) pantingSource.Stop();
    }

    public void TeleportTo(Vector3 pos, float yaw)
    {
        characterController.enabled = false;
        transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        characterController.enabled = true;

        moveDirection = Vector3.zero;
        lookAngle = 0f;
        mainCamera.transform.localRotation = Quaternion.identity;
    }
}