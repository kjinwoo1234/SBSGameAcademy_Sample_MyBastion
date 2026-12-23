using Bastion.Combat;
using Bastion.Core;
using UnityEngine;

namespace Bastion.Enemy
{
    /// <summary>
    /// 적 공통 기반: 물리 이동, 감지, 피격/사망 처리. 행동 상태 구성은 파생 클래스가 정한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public abstract class EnemyController : MonoBehaviour
    {
        [SerializeField] protected EnemyData data;
        [SerializeField] Animator animator;
        [SerializeField] Collider2D bodyCollider;

        Rigidbody2D body;

        public EnemyData Data => data;
        public Health Health { get; private set; }
        public StateMachine StateMachine { get; } = new StateMachine();
        public Transform Target { get; private set; }
        public int FacingDirection { get; private set; } = 1;
        public Vector2 HomePosition { get; private set; }
        public float LastAttackTime { get; set; } = float.NegativeInfinity;
        public Vector2 Velocity => body.linearVelocity;

        public EnemyHurtState HurtState { get; private set; }
        public EnemyDeadState DeadState { get; private set; }

        /// <summary>피격/방어가 끝난 뒤 돌아갈 기본 전투 상태.</summary>
        public abstract IState CombatState { get; }
        protected abstract IState InitialState { get; }

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            Health = GetComponent<Health>();
            HomePosition = transform.position;
            HurtState = new EnemyHurtState(this);
            DeadState = new EnemyDeadState(this);
        }

        protected virtual void OnEnable()
        {
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
        }

        protected virtual void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        protected virtual void Start()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            Target = player != null ? player.transform : null;
            StateMachine.Initialize(InitialState);
        }

        protected virtual void Update() => StateMachine.Tick();

        protected virtual void FixedUpdate() => StateMachine.FixedTick();

        /// <summary>앞에 벽이 있거나 발밑 앞쪽이 낭떠러지면 true.</summary>
        public bool IsBlockedAhead()
        {
            Bounds b = bodyCollider.bounds;
            Vector2 front = new Vector2(FacingDirection > 0 ? b.max.x : b.min.x, b.min.y);
            bool wall = Physics2D.Raycast(front + Vector2.up * 0.5f, Vector2.right * FacingDirection, 0.2f, data.GroundLayer);
            bool ground = Physics2D.Raycast(front + Vector2.right * FacingDirection * 0.2f + Vector2.up * 0.1f, Vector2.down, 0.6f, data.GroundLayer);
            return wall || !ground;
        }

        public void Face(float direction)
        {
            if (Mathf.Abs(direction) < 0.01f)
                return;
            int d = direction > 0f ? 1 : -1;
            if (d == FacingDirection)
                return;
            FacingDirection = d;
            transform.rotation = Quaternion.Euler(0f, d > 0 ? 0f : 180f, 0f);
        }

        public void MoveHorizontal(float speed) => body.linearVelocity = new Vector2(speed, body.linearVelocity.y);

        public void Stop() => MoveHorizontal(0f);

        public void SetVelocity(Vector2 velocity) => body.linearVelocity = velocity;

        public void PlayAnimation(string stateName)
        {
            if (animator != null)
                animator.Play(stateName, 0, 0f);
        }

        void OnDamaged(DamageInfo info)
        {
            if (!Health.IsDead)
                HurtState.Begin(info);
        }

        void OnDied()
        {
            StateMachine.ChangeState(DeadState);
            bodyCollider.enabled = false;
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero;
            Destroy(gameObject, data.CorpseLifetime);
        }
    }
}
