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

    [SerializeField] private float JumpForce = 8.0f;
    [SerializeField] private float Gravity = 28.0f;

    [SerializeField] private float LookSensitivity = 0.2f;
    [SerializeField] private float LookAngleLimit = 80.0f;

    private Camera mainCamera;
    private CharacterController characterController;

    private InputAction moveInput;
    private InputAction runInput;
    private InputAction jumpInput;
    private bool jumped = false;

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
    private float bobTimer = 0f;

    [Header("Footsteps")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip[] FootstepSounds;
    [SerializeField] private float WalkStepInterval = 0.5f;
    [SerializeField] private float RunStepInterval = 0.3f;
    private float footstepTimer = 0f;
    private int lastFootstepIndex = -1;

    [Header("Panting")]
    [SerializeField] private AudioSource pantingSource;
    [SerializeField] private AudioClip[] PantingSounds;
    [SerializeField] private float PantingThreshold = 0f;
    [SerializeField] private float PantingStopThreshold = 40f;
    private int lastPantingIndex = -1;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mainCamera = GetComponentInChildren<Camera>();
        characterController = GetComponentInChildren<CharacterController>();
        cameraStartPosition = mainCamera.transform.localPosition;

        moveInput = InputSystem.actions.FindAction("Move");
        runInput = InputSystem.actions.FindAction("Sprint");

        jumpInput = InputSystem.actions.FindAction("Jump");
        jumpInput.started += Jumped;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        currentMoveSpeed = WalkSpeed;
        Stamina = MaxStamina;
       }

    // Update is called once per frame
    void Update()
    {
        Vector2 moveVector = moveInput.ReadValue<Vector2>();
        Vector2 mouseDelta = new Vector2(Mouse.current.delta.x.ReadValue(), Mouse.current.delta.y.ReadValue());

        if (!characterController.isGrounded)
            jumped = false;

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

        bool isRunning = runInput.IsPressed() && isMoving && canSprint;

        if (isRunning)
        {
            Stamina -= RunCost * Time.deltaTime;
        }
        else
        {
            Stamina += StaminaRegen * Time.deltaTime;
        }

        Stamina = Mathf.Clamp(Stamina, 0, MaxStamina);

        currentMoveSpeed = isRunning ? RunningSpeed : WalkSpeed;

        float staminaPercentage = MaxStamina > 0 ? Stamina / MaxStamina : 0;

        StaminaBar.fillAmount = staminaPercentage;
        StaminaBar.color = Color.Lerp(LowStaminaColor, FullStaminaColor, staminaPercentage);

        HandleCameraBobbing(isMoving, isRunning);
        HandleFootsteps(isMoving, isRunning);
        HandlePanting();
        HandleMovement(moveVector);
        HandleLooking(mouseDelta);
    }

    private void HandleMovement(Vector2 moveVector)
    {
        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        float oldY = moveDirection.y;

        Vector2 newSpeed = new Vector2(moveVector.y * currentMoveSpeed, moveVector.x * currentMoveSpeed);

        moveDirection = (forward * newSpeed.x) + (right * newSpeed.y);

        if (jumped && characterController.isGrounded)
            moveDirection.y = JumpForce;
        else
            moveDirection.y = oldY;

        if (!characterController.isGrounded)
        {
            moveDirection.y -= Gravity * Time.deltaTime;
        }

        characterController.Move(moveDirection * Time.deltaTime);
    }

    private void Jumped(InputAction.CallbackContext context)
    {
        if (characterController.isGrounded)
        {
            jumped = true;
        }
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

        Vector3 targetPosition = cameraStartPosition;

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
        if (isMoving && characterController.isGrounded)
        {
            float stepInterval = isRunning ? RunStepInterval : WalkStepInterval;

            footstepTimer += Time.deltaTime;

            if (footstepTimer >= stepInterval)
            {
                PlayRandomFootstep();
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

        // Start panting when stamina reaches zero
        if (Stamina <= PantingThreshold)
        {
            if (!pantingSource.isPlaying)
            {
                PlayRandomPanting();
            }
        }
        // Stop panting when stamina recovers
        else if (Stamina >= PantingStopThreshold)
        {
            if (pantingSource.isPlaying)
            {
                pantingSource.Stop();
            }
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
}