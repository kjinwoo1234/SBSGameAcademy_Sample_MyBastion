using UnityEngine;
using UnityEngine.InputSystem;

namespace Bastion.Player
{
    /// <summary>
    /// Input System 액션을 읽어 다른 스크립트가 쓰기 쉬운 값으로 바꿔 둔다.
    /// 버튼은 "눌린 시각"을 기록해 두고, 쓰는 쪽에서 보관 시간 안에 눌렸는지 판단한다.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionReference moveAction;
        [SerializeField] InputActionReference jumpAction;
        [SerializeField] InputActionReference dashAction;
        [SerializeField] InputActionReference attackAction;
        [SerializeField] InputActionReference interactAction;
        [Tooltip("상호작용 입력을 보관하는 시간 (실시간)")]
        [SerializeField, Min(0f)] float interactBufferTime = 0.2f;

        const float NotPressed = float.NegativeInfinity;

        public float MoveX { get; private set; }
        public bool JumpHeld { get; private set; }
        public float LastJumpPressedTime { get; private set; } = NotPressed;
        public float LastDashPressedTime { get; private set; } = NotPressed;
        public float LastAttackPressedTime { get; private set; } = NotPressed;
        public float LastInteractPressedTime { get; private set; } = NotPressed;

        void OnEnable()
        {
            moveAction.action.Enable();
            jumpAction.action.Enable();
            jumpAction.action.performed += OnJumpPerformed;
            dashAction.action.Enable();
            attackAction.action.Enable();
            dashAction.action.performed += OnDashPerformed;
            attackAction.action.performed += OnAttackPerformed;
            if (interactAction != null)
            {
                interactAction.action.Enable();
                interactAction.action.performed += OnInteractPerformed;
            }
        }

        void OnDisable()
        {
            jumpAction.action.performed -= OnJumpPerformed;
            dashAction.action.performed -= OnDashPerformed;
            attackAction.action.performed -= OnAttackPerformed;
            if (interactAction != null)
                interactAction.action.performed -= OnInteractPerformed;
            // 꺼지는 순간의 이동 값이 남지 않게 비운다.
            MoveX = 0f;
            JumpHeld = false;
        }

        void Update()
        {
            MoveX = moveAction.action.ReadValue<float>();
            JumpHeld = jumpAction.action.IsPressed();
        }

        void OnJumpPerformed(InputAction.CallbackContext context) => LastJumpPressedTime = Time.time;
        void OnDashPerformed(InputAction.CallbackContext context) => LastDashPressedTime = Time.time;
        void OnAttackPerformed(InputAction.CallbackContext context) => LastAttackPressedTime = Time.time;
        void OnInteractPerformed(InputAction.CallbackContext _) => LastInteractPressedTime = Time.unscaledTime;

        public void ConsumeJump() => LastJumpPressedTime = NotPressed;
        public void ConsumeDash() => LastDashPressedTime = NotPressed;
        public void ConsumeAttack() => LastAttackPressedTime = NotPressed;

        /// <summary>상호작용 키가 보관 시간 안에 눌렸으면 true를 돌려주고 입력을 소비한다.</summary>
        public bool ConsumeInteract()
        {
            if (Time.unscaledTime - LastInteractPressedTime > interactBufferTime)
                return false;
            LastInteractPressedTime = NotPressed;
            return true;
        }
    }
}
