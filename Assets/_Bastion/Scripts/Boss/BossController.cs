using System;
using System.Collections.Generic;
using Bastion.Combat;
using Bastion.Core;
using UnityEngine;

namespace Bastion.Boss
{
    /// <summary>
    /// 보스 "타락한 수호자". 바닥 위에 떠서 움직이며 낫 2연타, 가시 폭발, 소환을 골라 쓴다.
    /// 체력이 절반 이하가 되면 2페이즈로 넘어가 빨라지고 소환을 시작한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public sealed class BossController : MonoBehaviour
    {
        [SerializeField] BossData data;
        [SerializeField] Animator animator;
        [SerializeField] Collider2D bodyCollider;
        [SerializeField] AttackTelegraph telegraph;

        [Header("Arena")]
        [SerializeField] float arenaFloorY;
        [Tooltip("보스가 움직일 수 있는 x 범위 (왼쪽, 오른쪽)")]
        [SerializeField] Vector2 arenaRangeX = new Vector2(-10f, 10f);

        readonly List<SummonMinion> minions = new List<SummonMinion>();
        Rigidbody2D body;
        Transform target;
        Health targetHealth;

        DormantState dormant;
        IdleState idle;
        ChaseState chase;
        SlashState slash;
        SpikeState spike;
        SummonState summon;
        PhaseChangeState phaseChange;
        DeadState dead;

        public BossData Data => data;
        public Health Health { get; private set; }
        public StateMachine StateMachine { get; } = new StateMachine();
        public int Phase { get; private set; } = 1;
        public int FacingDirection { get; private set; } = 1;
        public bool IsActive => StateMachine.CurrentState != null && StateMachine.CurrentState != dormant;
        public float SpeedMultiplier => Phase >= 2 ? data.Phase2SpeedMultiplier : 1f;

        /// <summary>행동을 시작할 때 그 행동의 애니메이션 이름을 알린다 (Attack, Skill, Summon, Phase). 효과음 등 연출용.</summary>
        public event Action<string> ActionStarted;

        bool TargetAlive => target != null && (targetHealth == null || !targetHealth.IsDead);
        float DistanceX => target == null ? float.PositiveInfinity : Mathf.Abs(target.position.x - body.position.x);

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            Health = GetComponent<Health>();
            dormant = new DormantState(this);
            idle = new IdleState(this);
            chase = new ChaseState(this);
            slash = new SlashState(this);
            spike = new SpikeState(this);
            summon = new SummonState(this);
            phaseChange = new PhaseChangeState(this);
            dead = new DeadState(this);
        }

        void OnEnable()
        {
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
        }

        void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        void Start()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
                targetHealth = player.GetComponent<Health>();
            }
            StateMachine.Initialize(dormant);
        }

        void Update() => StateMachine.Tick();

        void FixedUpdate() => StateMachine.FixedTick();

        /// <summary>휴면 중인 보스를 깨운다. BossArena가 부른다.</summary>
        public void Activate()
        {
            if (StateMachine.CurrentState == dormant)
                StateMachine.ChangeState(idle);
        }

        void OnDamaged(DamageInfo info)
        {
            if (Phase == 1 && Health.Current <= Health.Max * data.Phase2HealthRatio && !Health.IsDead)
                StateMachine.ChangeState(phaseChange);
        }

        void OnDied() => StateMachine.ChangeState(dead);

        void Hover(float horizontalSpeed)
        {
            float x = Mathf.Clamp(body.position.x + horizontalSpeed * Time.fixedDeltaTime, arenaRangeX.x, arenaRangeX.y);
            float y = arenaFloorY + data.HoverHeight + Mathf.Sin(Time.time * data.BobFrequency * Mathf.PI * 2f) * data.BobAmplitude;
            body.MovePosition(new Vector2(x, y));
        }

        void FaceTarget()
        {
            if (target == null)
                return;
            float dx = target.position.x - body.position.x;
            if (Mathf.Abs(dx) < 0.1f)
                return;
            FacingDirection = dx > 0f ? 1 : -1;
            transform.rotation = Quaternion.Euler(0f, FacingDirection > 0 ? 0f : 180f, 0f);
        }

        void Play(string stateName) => animator.Play(stateName, 0, 0f);

        int AliveMinions()
        {
            // 사라졌거나 쓰러진 정령은 목록에서 지운다.
            minions.RemoveAll(m => m == null || !m.IsAlive);
            return minions.Count;
        }

        void SpawnMinions()
        {
            if (data.MinionPrefab == null)
                return;
            for (int i = 0; i < data.MinionCount && AliveMinions() < data.MaxMinionsAlive; i++)
            {
                // 보스의 왼쪽과 오른쪽에 번갈아 만든다.
                float side = i % 2 == 0 ? 1f : -1f;
                Vector2 position = body.position + new Vector2(side * (1.8f + i / 2), 2.4f);
                position.x = Mathf.Clamp(position.x, arenaRangeX.x, arenaRangeX.y);
                var minion = Instantiate(data.MinionPrefab, position, Quaternion.identity);
                minion.Launch(target);
                minions.Add(minion);
            }
        }

        void OnDrawGizmosSelected()
        {
            if (data == null)
                return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(new Vector3(arenaRangeX.x, arenaFloorY), new Vector3(arenaRangeX.y, arenaFloorY));
            int facing = Application.isPlaying ? FacingDirection : 1;
            Gizmos.color = Color.red;
            foreach (var step in data.SlashHits)
                HitboxQuery.DrawGizmo(transform, facing, step);
            Gizmos.color = Color.magenta;
            HitboxQuery.DrawGizmo(transform, facing, data.Spike);
        }

        // ---- 상태 ----

        abstract class BossState : IState
        {
            protected readonly BossController Boss;
            protected float StartTime;
            protected float Elapsed => Time.time - StartTime;
            protected BossState(BossController boss) => Boss = boss;
            public virtual void Enter() => StartTime = Time.time;
            public virtual void Exit() { }
            public virtual void Tick() { }
            public virtual void FixedTick() => Boss.Hover(0f);
        }

        /// <summary>보스방에 들어오기 전. 무적이라 밖에서 미리 때려 둘 수 없다.</summary>
        sealed class DormantState : BossState
        {
            public DormantState(BossController boss) : base(boss) { }

            public override void Enter()
            {
                base.Enter();
                Boss.Health.InvincibleUntil = float.PositiveInfinity;
                Boss.FaceTarget();
                Boss.Play("Idle");
            }

            public override void Exit() => Boss.Health.InvincibleUntil = float.NegativeInfinity;
        }

        sealed class IdleState : BossState
        {
            public IdleState(BossController boss) : base(boss) { }

            public override void Enter()
            {
                base.Enter();
                Boss.Play("Idle");
            }

            public override void Tick()
            {
                Boss.FaceTarget();
                float wait = Boss.data.IdleTime * (Boss.Phase >= 2 ? Boss.data.Phase2IdleMultiplier : 1f);
                if (Elapsed < wait || !Boss.TargetAlive)
                    return;

                // 2페이즈: 소환수가 적으면 일정 확률로 소환
                if (Boss.Phase >= 2 && Boss.AliveMinions() < Boss.data.MaxMinionsAlive && UnityEngine.Random.value < 0.3f)
                {
                    Boss.StateMachine.ChangeState(Boss.summon);
                    return;
                }

                if (Boss.DistanceX <= Boss.data.SpikeRange && UnityEngine.Random.value < 0.45f)
                    Boss.StateMachine.ChangeState(Boss.spike);
                else
                    Boss.StateMachine.ChangeState(Boss.chase);
            }
        }

        sealed class ChaseState : BossState
        {
            public ChaseState(BossController boss) : base(boss) { }

            public override void Enter()
            {
                base.Enter();
                Boss.Play("Idle");
            }

            public override void FixedTick()
            {
                if (!Boss.TargetAlive)
                {
                    Boss.StateMachine.ChangeState(Boss.idle);
                    return;
                }

                Boss.FaceTarget();
                if (Boss.DistanceX <= Boss.data.SlashRange || Elapsed >= Boss.data.MaxChaseTime)
                {
                    Boss.StateMachine.ChangeState(Boss.slash);
                    return;
                }

                float speed = Boss.data.MoveSpeed * Boss.SpeedMultiplier;
                if (Boss.DistanceX > Boss.data.FarDistance)
                    speed *= Boss.data.FarSpeedMultiplier;
                Boss.Hover(Boss.FacingDirection * speed);
            }
        }

        /// <summary>예비 동작 뒤에 판정 시간표를 따라가는 공격의 공통 부분.</summary>
        abstract class AttackState : BossState
        {
            readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();
            int currentStep;
            bool released;

            protected AttackState(BossController boss) : base(boss) { }

            protected abstract string Animation { get; }
            protected abstract float Duration { get; }
            protected abstract int StepCount { get; }
            protected abstract AttackStep Step(int index);
            float FirstActiveStart => Step(0).ActiveStart;

            public override void Enter()
            {
                base.Enter();
                released = false;
                currentStep = -1;
                Boss.FaceTarget();
                Boss.Play(Animation);

                // 예비 동작: 첫 프레임에서 멈춘 채 입자가 모이고, 그 뒤에 공격 시간표가 시작된다.
                float windup = Boss.data.TelegraphTime * (Boss.Phase >= 2 ? Boss.data.Phase2TelegraphMultiplier : 1f);
                StartTime = Time.time + windup;
                Boss.animator.speed = 0f;
                if (Boss.telegraph != null)
                    Boss.telegraph.Play(windup + FirstActiveStart / Boss.SpeedMultiplier);
            }

            public override void Exit()
            {
                Boss.animator.speed = 1f;
                if (Boss.telegraph != null)
                    Boss.telegraph.Stop();
            }

            public override void FixedTick()
            {
                Boss.Hover(0f);
                if (Elapsed < 0f)
                    return;

                if (!released)
                {
                    released = true;
                    Boss.animator.speed = Boss.SpeedMultiplier;
                    Boss.ActionStarted?.Invoke(Animation);
                }

                // 애니메이션이 빨라진 만큼 판정 시간표도 빨리 흐른다.
                float time = Elapsed * Boss.SpeedMultiplier;
                for (int i = 0; i < StepCount; i++)
                {
                    if (!Step(i).IsActive(time))
                        continue;
                    // 다음 타로 넘어가면 이미 맞은 대상도 다시 맞을 수 있다.
                    if (currentStep != i)
                    {
                        currentStep = i;
                        hit.Clear();
                    }
                    HitboxQuery.Apply(Boss.transform, Boss.FacingDirection, Step(i), Boss.data.TargetLayer, hit);
                }

                if (time >= Duration)
                    Boss.StateMachine.ChangeState(Boss.idle);
            }
        }

        sealed class SlashState : AttackState
        {
            public SlashState(BossController boss) : base(boss) { }
            protected override string Animation => Boss.data.SlashAnimation;
            protected override float Duration => Boss.data.SlashDuration;
            protected override int StepCount => Boss.data.SlashHits.Length;
            protected override AttackStep Step(int index) => Boss.data.SlashHits[index];
        }

        sealed class SpikeState : AttackState
        {
            public SpikeState(BossController boss) : base(boss) { }
            protected override string Animation => Boss.data.SpikeAnimation;
            protected override float Duration => Boss.data.Spike.Duration;
            protected override int StepCount => 1;
            protected override AttackStep Step(int index) => Boss.data.Spike;
        }

        sealed class SummonState : BossState
        {
            bool spawned;
            public SummonState(BossController boss) : base(boss) { }

            public override void Enter()
            {
                base.Enter();
                spawned = false;
                Boss.FaceTarget();
                Boss.Play(Boss.data.SummonAnimation);
                Boss.animator.speed = Boss.SpeedMultiplier;
                Boss.ActionStarted?.Invoke(Boss.data.SummonAnimation);
            }

            public override void Exit() => Boss.animator.speed = 1f;

            public override void Tick()
            {
                float time = Elapsed * Boss.SpeedMultiplier;
                if (!spawned && time >= Boss.data.SummonSpawnTime)
                {
                    spawned = true;
                    Boss.SpawnMinions();
                }
                if (time >= Boss.data.SummonDuration)
                    Boss.StateMachine.ChangeState(Boss.idle);
            }
        }

        sealed class PhaseChangeState : BossState
        {
            public PhaseChangeState(BossController boss) : base(boss) { }

            public override void Enter()
            {
                base.Enter();
                Boss.Phase = 2;
                Boss.Health.InvincibleUntil = Time.time + Boss.data.PhaseDuration;
                Boss.Play(Boss.data.PhaseAnimation);
                Boss.ActionStarted?.Invoke(Boss.data.PhaseAnimation);
            }

            public override void Tick()
            {
                if (Elapsed >= Boss.data.PhaseDuration)
                    Boss.StateMachine.ChangeState(Boss.summon);
            }
        }

        sealed class DeadState : BossState
        {
            public DeadState(BossController boss) : base(boss) { }

            public override void Enter()
            {
                base.Enter();
                Boss.bodyCollider.enabled = false;
                Boss.Play("Death");
                foreach (var minion in Boss.minions)
                {
                    if (minion != null)
                        minion.Vanish();
                }
                Boss.minions.Clear();
                Destroy(Boss.gameObject, Boss.data.CorpseLifetime);
            }

            public override void FixedTick() { }
        }
    }
}
