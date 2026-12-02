using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float animationFadeDuration = 0.18f;

    private Animator animator;
    private PlayerMove playerMove;
    private bool isPunching;

    public bool IsPunching => isPunching;

    private static readonly int PunchState = Animator.StringToHash("Base Layer.PunchJab");
    private static readonly int PunchShortName = Animator.StringToHash("PunchJab");

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        playerMove = GetComponent<PlayerMove>();
    }

    private void Update()
    {
        UpdatePunchAnimation();

        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame ||
            playerMove == null || !playerMove.CanAttack || animator == null || isPunching)
        {
            return;
        }

        isPunching = true;
        animator.CrossFadeInFixedTime(PunchState, animationFadeDuration);
    }

    private void UpdatePunchAnimation()
    {
        if (!isPunching || animator == null)
        {
            return;
        }

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.shortNameHash == PunchShortName && state.normalizedTime >= 1f)
        {
            isPunching = false;
            animator.CrossFadeInFixedTime("Walk", animationFadeDuration);
        }
    }
}
