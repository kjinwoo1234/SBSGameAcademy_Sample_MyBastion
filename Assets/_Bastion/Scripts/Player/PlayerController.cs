using UnityEngine;

namespace Bastion.Player
{
    /// <summary>
    /// 플레이어 이동과 점프. 중력을 직접 계산해 점프 높이와 체공 시간을 원하는 대로 맞춘다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(PlayerInputReader))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Run")]
        [SerializeField] float maxRunSpeed = 7f;
        [SerializeField] float groundAcceleration = 70f;
        [SerializeField] float groundDeceleration = 90f;
        [SerializeField] float airAcceleration = 45f;
        [SerializeField] float airDeceleration = 35f;

        [Header("Jump")]
        [SerializeField] float jumpHeight = 3.2f;
        [SerializeField] float timeToJumpApex = 0.38f;
        [SerializeField] float jumpCutGravityMultiplier = 2.5f;
        [SerializeField] float fallGravityMultiplier = 1.7f;
        [SerializeField] float maxFallSpeed = 20f;
        [SerializeField] float coyoteTime = 0.1f;
        [SerializeField] float jumpBufferTime = 0.12f;
        [SerializeField] int maxAirJumps = 1;
        [SerializeField] float airJumpHeight = 2.4f;

        [Header("Ground Check")]
        [SerializeField] LayerMask groundLayer;
        [SerializeField] float groundCheckDistance = 0.1f;

        Rigidbody2D body;
        Collider2D bodyCollider;
        PlayerInputReader input;
        readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];

        public int FacingDirection { get; private set; } = 1;
        public bool IsGrounded { get; private set; }
        public float LastGroundedTime { get; private set; } = float.NegativeInfinity;
        public int AirJumpsRemaining { get; private set; }

        // 점프 높이와 정점까지 걸리는 시간으로 중력과 점프 속도를 거꾸로 계산한다.
        float Gravity => 2f * jumpHeight / (timeToJumpApex * timeToJumpApex);
        float JumpVelocity => Gravity * timeToJumpApex;
        float AirJumpVelocity => Mathf.Sqrt(2f * Gravity * airJumpHeight);

        bool HasBufferedJump => Time.time - input.LastJumpPressedTime <= jumpBufferTime;
        bool IsInCoyoteTime => Time.time - LastGroundedTime <= coyoteTime;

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
                ApplyHorizontalMovement(groundAcceleration, groundDeceleration);
            }
            else
            {
                ApplyHorizontalMovement(airAcceleration, airDeceleration);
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
            body.linearVelocity = new Vector2(body.linearVelocity.x, JumpVelocity);
        }

        void AirJump()
        {
            input.ConsumeJump();
            AirJumpsRemaining--;
            body.linearVelocity = new Vector2(body.linearVelocity.x, AirJumpVelocity);
        }

        void ApplyHorizontalMovement(float acceleration, float deceleration)
        {
            float target = input.MoveX * maxRunSpeed;
            float rate = Mathf.Abs(target) > 0.01f ? acceleration : deceleration;
            float x = Mathf.MoveTowards(body.linearVelocity.x, target, rate * Time.fixedDeltaTime);
            body.linearVelocity = new Vector2(x, body.linearVelocity.y);
        }

        void ApplyGravity()
        {
            float multiplier = 1f;
            if (body.linearVelocity.y < 0f)
                multiplier = fallGravityMultiplier;
            else if (body.linearVelocity.y > 0f && !input.JumpHeld)
                multiplier = jumpCutGravityMultiplier;

            float y = body.linearVelocity.y - Gravity * multiplier * Time.fixedDeltaTime;
            body.linearVelocity = new Vector2(body.linearVelocity.x, Mathf.Max(y, -maxFallSpeed));
        }

        void UpdateGrounded()
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = groundLayer, useTriggers = false };
            int count = bodyCollider.Cast(Vector2.down, filter, groundHits, groundCheckDistance);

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
                AirJumpsRemaining = maxAirJumps;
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
