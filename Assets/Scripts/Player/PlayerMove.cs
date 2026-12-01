using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    public float speed = 1f;
    public float runSpeed = 8f;
    public float jumpForce = 6.5f;
    public float dashEnergyCost = 20f;
    [SerializeField, Min(0.01f)] private float animationFadeDuration = 0.18f;
    private InputActions input;
    private Rigidbody rb;
    private PlayerEnergy energy;
    private Animator animator;
    private static readonly int SpeedParameter = Animator.StringToHash("Speed");
    private static readonly int JumpStartState = Animator.StringToHash("Base Layer.JumpStart");
    private static readonly int JumpLoopState = Animator.StringToHash("Base Layer.JumpLoop");
    private static readonly int JumpLandState = Animator.StringToHash("Base Layer.JumpLand");
    private bool isGrounded = true;
    private bool jumpRequested;
    private bool isJumping;
    private bool isLanding;
    public bool CanAttack => isGrounded && !isJumping;

    private void Awake()
    {
        input = new InputActions();
        rb = GetComponent<Rigidbody>();
        energy = GetComponent<PlayerEnergy>();
        animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        input.Enable();
    }

    private void OnDisable()
    {
        input.Disable();
    }

    private void OnCollisionEnter(Collision collision)
    {
        isGrounded = true;
    }

    private void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
    }


    private void FixedUpdate()
    {
        Vector2 moveInput = input.Player.Move.ReadValue<Vector2>();

        // プレイヤーの向きを基準に移動方向を作成
        Vector3 moveDirection =
            transform.right * moveInput.x +
            transform.forward * moveInput.y;

        moveDirection.Normalize();

        bool dash =
        input.Player.Dash.IsPressed() &&
        energy.HasEnergy(dashEnergyCost * Time.fixedDeltaTime);

        bool isMoving = moveInput.sqrMagnitude > 0.01f;

        if (dash)
        {
            energy.Consume(
                dashEnergyCost * Time.fixedDeltaTime
            );
        }

        float currentSpeed =
            dash ? runSpeed : speed;

        if (animator != null)
        {
            // Blend Tree: Speed 0 is Idle, Speed 5 is Walk, Speed 10 is Sprint.
            // The state speed is fixed in the controller, so this only selects the clip.
            float targetAnimationSpeed = isMoving ? (dash ? 10f : 5f) : 0f;
            animator.SetFloat(SpeedParameter, targetAnimationSpeed, animationFadeDuration, Time.fixedDeltaTime);
        }

        
        rb.linearVelocity = new Vector3(
            moveDirection.x * currentSpeed,
            rb.linearVelocity.y,
            moveDirection.z * currentSpeed
        );

        if (jumpRequested)
        {
            jumpRequested = false;
            isGrounded = false;
            isJumping = true;
            isLanding = false;
            if (animator != null)
            {
                animator.CrossFadeInFixedTime(JumpStartState, animationFadeDuration);
            }
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }
    private void Update()
    {
        UpdateJumpAnimation();

        if (input.Player.Jump.IsPressed() && isGrounded)
        {
            jumpRequested = true;
        }
    }

    private void UpdateJumpAnimation()
    {
        if (animator == null || !isJumping)
        {
            return;
        }

        bool hasMoveInput = input.Player.Move.ReadValue<Vector2>().sqrMagnitude > 0.01f;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);

        if (isGrounded && rb.linearVelocity.y <= 0.1f && !isLanding)
        {
            isLanding = true;
            if (hasMoveInput)
            {
                isJumping = false;
                isLanding = false;
                animator.CrossFadeInFixedTime("Walk", animationFadeDuration);
                return;
            }
            animator.CrossFadeInFixedTime(JumpLandState, animationFadeDuration);
            return;
        }

        // If the player moves during the landing pose, return to locomotion to avoid foot sliding.
        if (isLanding && hasMoveInput)
        {
            isJumping = false;
            isLanding = false;
            animator.CrossFadeInFixedTime("Walk", animationFadeDuration);
            return;
        }

        if (!isLanding && state.shortNameHash == Animator.StringToHash("JumpStart") && state.normalizedTime >= 1f)
        {
            animator.CrossFadeInFixedTime(JumpLoopState, animationFadeDuration);
        }
        else if (isLanding && state.shortNameHash == Animator.StringToHash("JumpLand") && state.normalizedTime >= 1f)
        {
            isJumping = false;
            isLanding = false;
            animator.CrossFadeInFixedTime("Walk", animationFadeDuration);
        }
    }

}
