using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    public float speed = 1.0f;
    public float runSpeed = 8f;
    public float jumpForce = 6.5f;
    [SerializeField, Range(0f, 89f)] private float maxClimbSlopeAngle = 45f;
    [SerializeField, Min(0.01f)] private float animationFadeDuration = 0.18f;
    private InputActions input;
    private Rigidbody rb;
    private Animator animator;
    private PlayerAttack playerAttack;
    private static readonly int SpeedParameter = Animator.StringToHash("Speed");
    private static readonly int JumpStartState = Animator.StringToHash("Base Layer.JumpStart");
    private static readonly int JumpLoopState = Animator.StringToHash("Base Layer.JumpLoop");
    private static readonly int JumpLandState = Animator.StringToHash("Base Layer.JumpLand");
    private bool isGrounded = true;
    private Vector3 groundNormal = Vector3.up;
    private bool hasGroundContact;
    private bool jumpRequested;
    private bool isJumping;
    private bool isLanding;
    public bool CanAttack => isGrounded && !isJumping;

    private void Awake()
    {
        input = new InputActions();
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
        playerAttack = GetComponent<PlayerAttack>();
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
        UpdateGroundInfo(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        UpdateGroundInfo(collision);
    }

    private void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
        hasGroundContact = false;
        groundNormal = Vector3.up;
    }

    private void UpdateGroundInfo(Collision collision)
    {
        float highestNormalY = -1f;
        Vector3 bestNormal = Vector3.up;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y > highestNormalY)
            {
                highestNormalY = contact.normal.y;
                bestNormal = contact.normal;
            }
        }

        if (highestNormalY <= 0f) return;

        groundNormal = bestNormal.normalized;
        hasGroundContact = true;
        isGrounded = Vector3.Angle(groundNormal, Vector3.up) <= maxClimbSlopeAngle;
    }


    private void FixedUpdate()
    {
        Vector2 moveInput = input.Player.Move.ReadValue<Vector2>();
        if (playerAttack != null && playerAttack.IsPunching)
        {
            moveInput = Vector2.zero;
        }

        // プレイヤーの向きを基準に移動方向を作成
        Vector3 moveDirection =
            transform.right * moveInput.x +
            transform.forward * moveInput.y;

        moveDirection.Normalize();

        if (hasGroundContact && Vector3.Angle(groundNormal, Vector3.up) > maxClimbSlopeAngle)
        {
            Vector3 uphillDirection = Vector3.ProjectOnPlane(-groundNormal, Vector3.up).normalized;
            if (uphillDirection.sqrMagnitude > 0f && Vector3.Dot(moveDirection, uphillDirection) > 0f)
            {
                moveDirection = Vector3.ProjectOnPlane(moveDirection, uphillDirection).normalized;
            }
        }

        bool dash = input.Player.Dash.IsPressed();

        bool isMoving = moveInput.sqrMagnitude > 0.01f;

        float currentSpeed =
            dash ? runSpeed : speed;

        if (animator != null)
        {
            // ブレンドtツリーを調整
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

        if (input.Player.Jump.IsPressed() && isGrounded &&
            (playerAttack == null || !playerAttack.IsPunching))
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
