using UnityEngine;

namespace Bastion.Player
{
    /// <summary>
    /// PlayerController의 상태를 Animator로 전달한다. 게임 로직은 애니메이션에 의존하지 않는다.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] Animator animator;

        static readonly int SpeedX = Animator.StringToHash("SpeedX");
        static readonly int VelocityY = Animator.StringToHash("VelocityY");
        static readonly int IsGrounded = Animator.StringToHash("IsGrounded");

        PlayerController player;

        void Awake() => player = GetComponent<PlayerController>();

        void LateUpdate()
        {
            animator.SetFloat(SpeedX, Mathf.Abs(player.Velocity.x));
            animator.SetFloat(VelocityY, player.Velocity.y);
            animator.SetBool(IsGrounded, player.IsGrounded);
        }
    }
}
