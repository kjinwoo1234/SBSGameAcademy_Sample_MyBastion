using UnityEngine;

namespace Bastion.Player
{
    /// <summary>
    /// 플레이어 이동. Rigidbody 2D의 속도를 바꿔 물리 계산(중력, 충돌)과 함께 움직인다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 7f;

        Rigidbody2D body;
        PlayerInputReader input;

        public int FacingDirection { get; private set; } = 1;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            input = GetComponent<PlayerInputReader>();
        }

        void Update()
        {
            UpdateFacing(input.MoveX);
        }

        void FixedUpdate()
        {
            // 가로 속도만 입력으로 정하고, 세로 속도(중력으로 떨어지는 속도)는 그대로 둔다.
            body.linearVelocity = new Vector2(input.MoveX * moveSpeed, body.linearVelocity.y);
        }

        void UpdateFacing(float moveX)
        {
            if (Mathf.Abs(moveX) < 0.01f)
                return;

            int direction = moveX > 0f ? 1 : -1;
            if (direction == FacingDirection)
                return;

            FacingDirection = direction;
            transform.rotation = Quaternion.Euler(0f, direction > 0 ? 0f : 180f, 0f);
        }
    }
}
