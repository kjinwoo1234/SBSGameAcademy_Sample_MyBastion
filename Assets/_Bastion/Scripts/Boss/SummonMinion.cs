using System.Collections.Generic;
using Bastion.Combat;
using UnityEngine;

namespace Bastion.Boss
{
    /// <summary>보스가 부르는 불꽃 정령. 천천히 대상을 쫓아가 닿으면 피해를 주고 사라진다. 베어서 없앨 수 있다.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public sealed class SummonMinion : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] Collider2D bodyCollider;
        [SerializeField] LayerMask targetLayer;
        [SerializeField, Min(0f)] float moveSpeed = 3f;
        [Tooltip("방향을 바꾸는 빠르기. 작을수록 크게 돌아 피하기 쉽다")]
        [SerializeField, Min(0f)] float acceleration = 7f;
        [Tooltip("나타난 뒤 움직이기 시작할 때까지의 시간")]
        [SerializeField, Min(0f)] float spawnDelay = 0.6f;
        [SerializeField, Min(0f)] float lifetime = 12f;
        [SerializeField] AttackStep contact = new AttackStep { Damage = 10, Knockback = 4f, HitboxOffset = Vector2.zero, HitboxSize = new Vector2(0.9f, 1.1f) };

        readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();
        Rigidbody2D body;
        Transform target;
        float spawnTime;

        public Health Health { get; private set; }
        public bool IsAlive => !Health.IsDead;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            Health = GetComponent<Health>();
            spawnTime = Time.time;
        }

        void OnEnable() => Health.Died += OnDied;

        void OnDisable() => Health.Died -= OnDied;

        public void Launch(Transform newTarget) => target = newTarget;

        void FixedUpdate()
        {
            if (Health.IsDead)
                return;

            float age = Time.time - spawnTime;
            if (age >= lifetime)
            {
                Vanish();
                return;
            }
            if (age < spawnDelay || target == null)
                return;

            // 기사의 몸 가운데로 속도를 조금씩 돌린다.
            Vector2 to = (Vector2)target.position + Vector2.up - body.position;
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, to.normalized * moveSpeed, acceleration * Time.fixedDeltaTime);
            int facing = to.x >= 0f ? 1 : -1;
            transform.rotation = Quaternion.Euler(0f, facing > 0 ? 0f : 180f, 0f);

            if (HitboxQuery.Apply(transform, facing, contact, targetLayer, hit) > 0)
                Vanish();
            hit.Clear();
        }

        /// <summary>체력을 모두 깎아 죽는 연출을 튼다. 보스가 쓰러질 때도 부른다.</summary>
        public void Vanish()
        {
            if (!Health.IsDead)
                Health.TakeDamage(new DamageInfo(Health.Max, Vector2.zero, 0f, gameObject));
        }

        void OnDied()
        {
            body.linearVelocity = Vector2.zero;
            bodyCollider.enabled = false;
            if (animator != null)
                animator.Play("Death", 0, 0f);
            Destroy(gameObject, 0.4f);
        }
    }
}
