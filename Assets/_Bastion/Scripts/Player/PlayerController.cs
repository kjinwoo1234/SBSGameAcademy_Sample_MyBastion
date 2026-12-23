using UnityEngine;

namespace Bastion.Player
{
    /// <summary>
    /// 플레이어 이동과 점프. 중력을 직접 계산해 점프 높이와 체공 시간을 원하는 대로 맞춘다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(PlayerInputReader))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] PlayerMovementData data;

        Rigidbody2D body;
        Collider2D bodyCollider;
        PlayerInputReader input;
        readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];

        public PlayerMovementData Data => data;
        public int FacingDirection { get; private set; } = 1;
        public bool IsGrounded { get; private set; }
        public Vector2 Velocity => body.linearVelocity;
        public float LastGroundedTime { get; private set; } = float.NegativeInfinity;
        public int AirJumpsRemaining { get; private set; }

        bool HasBufferedJump => Time.time - input.LastJumpPressedTime <= data.JumpBufferTime;
        bool IsInCoyoteTime => Time.time - LastGroundedTime <= data.CoyoteTime;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            input = GetComponent<PlayerInputReader>();
            // 중력은 Rigidbody 대신 직접 적용한다.
            body.gravityScale = 0f;
        }

        void Update()
        {
            UpdateFacing(input.MoveX);
            TryJump();
        }

        void FixedUpdate()
        {
            UpdateGrounded();

            if (IsGrounded)
            {
                ApplyHorizontalMovement(data.GroundAcceleration, data.GroundDeceleration);
                StickToGround();
            }
            else
            {
                ApplyHorizontalMovement(data.AirAcceleration, data.AirDeceleration);
                ApplyGravity();
            }
        }

        void TryJump()
        {
            if (!HasBufferedJump)
                return;

            // 바닥에 있거나 막 떨어졌으면 지상 점프, 아니면 남은 공중 점프를 쓴다.
            if (IsGrounded || IsInCoyoteTime)
                Jump();
            else if (AirJumpsRemaining > 0)
                AirJump();
        }

        void Jump()
        {
            input.ConsumeJump();
            LastGroundedTime = float.NegativeInfinity; // 코요테 시간 안에 두 번 뛰지 않게 한다
            body.linearVelocity = new Vector2(body.linearVelocity.x, data.JumpVelocity);
        }

        void AirJump()
        {
            input.ConsumeJump();
            AirJumpsRemaining--;
            body.linearVelocity = new Vector2(body.linearVelocity.x, data.AirJumpVelocity);
        }

        void ApplyHorizontalMovement(float acceleration, float deceleration)
        {
            float target = input.MoveX * data.MaxRunSpeed;
            float rate = Mathf.Abs(target) > 0.01f ? acceleration : deceleration;
            float x = Mathf.MoveTowards(body.linearVelocity.x, target, rate * Time.fixedDeltaTime);
            body.linearVelocity = new Vector2(x, body.linearVelocity.y);
        }

        /// <summary>
        /// 지상에서는 중력을 누적하지 않는다. 가만히 있으면 세로 속도 0 (경사에서 미끄러지지 않음),
        /// 움직이는 중에는 약하게 눌러 내리막에서도 바닥에서 떨어지지 않게 한다.
        /// </summary>
        void StickToGround()
        {
            float vy = Mathf.Abs(body.linearVelocity.x) > 0.01f ? -data.GroundStickSpeed : 0f;
            body.linearVelocity = new Vector2(body.linearVelocity.x, vy);
        }

        void ApplyGravity()
        {
            float multiplier = 1f;
            if (body.linearVelocity.y < 0f)
                multiplier = data.FallGravityMultiplier;
            else if (body.linearVelocity.y > 0f && !input.JumpHeld)
                multiplier = data.JumpCutGravityMultiplier;

            float y = body.linearVelocity.y - data.Gravity * multiplier * Time.fixedDeltaTime;
            body.linearVelocity = new Vector2(body.linearVelocity.x, Mathf.Max(y, -data.MaxFallSpeed));
        }

        void UpdateGrounded()
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = data.GroundLayer, useTriggers = false };
            int count = bodyCollider.Cast(Vector2.down, filter, groundHits, data.GroundCheckDistance);

            IsGrounded = false;
            for (int i = 0; i < count; i++)
            {
                if (groundHits[i].normal.y > 0.7f)
                {
                    IsGrounded = true;
                    break;
                }
            }

            if (IsGrounded && body.linearVelocity.y > 0.01f)
                IsGrounded = false;

            if (IsGrounded)
            {
                LastGroundedTime = Time.time;
                AirJumpsRemaining = data.MaxAirJumps;
            }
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
