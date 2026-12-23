using Bastion.Combat;
using UnityEngine;

namespace Bastion.Boss
{
    [CreateAssetMenu(fileName = "BossData", menuName = "Bastion/Boss Data")]
    public sealed class BossData : ScriptableObject
    {
        public LayerMask TargetLayer;

        [Header("Movement")]
        [Tooltip("바닥에서 떠 있는 높이")]
        [Min(0f)] public float HoverHeight = 0.6f;
        [Min(0f)] public float MoveSpeed = 3f;
        [Tooltip("이 거리보다 멀면 빠르게 활공한다")]
        [Min(0f)] public float FarDistance = 6f;
        [Min(1f)] public float FarSpeedMultiplier = 2f;
        [Min(0f)] public float BobAmplitude = 0.15f;
        [Tooltip("1초에 위아래로 흔들리는 횟수")]
        [Min(0f)] public float BobFrequency = 1.5f;

        [Header("Decision")]
        [Min(0f)] public float IdleTime = 0.9f;
        [Min(0f)] public float SlashRange = 3.2f;
        [Min(0f)] public float SpikeRange = 2.8f;
        [Tooltip("이 시간 안에 따라잡지 못하면 그 자리에서 공격한다")]
        [Min(0f)] public float MaxChaseTime = 2.5f;

        [Header("Telegraph")]
        [Tooltip("공격 전에 첫 프레임에서 멈춰 있는 시간")]
        [Min(0f)] public float TelegraphTime = 0.5f;
        [Range(0.1f, 1f)] public float Phase2TelegraphMultiplier = 0.7f;

        [Header("Pattern 1: Scythe Slash (2 hits)")]
        public string SlashAnimation = "Attack";
        [Min(0.01f)] public float SlashDuration = 1.1f;
        public AttackStep[] SlashHits =
        {
            new AttackStep { AnimationState = "Attack", Duration = 1.1f, ActiveStart = 0.22f, ActiveEnd = 0.38f, Damage = 18, Knockback = 6f, HitboxOffset = new Vector2(2.3f, 1.2f), HitboxSize = new Vector2(4.2f, 3.6f) },
            new AttackStep { AnimationState = "Attack", Duration = 1.1f, ActiveStart = 0.66f, ActiveEnd = 0.82f, Damage = 18, Knockback = 8f, HitboxOffset = new Vector2(2.3f, 1.2f), HitboxSize = new Vector2(4.2f, 3.6f) },
        };

        [Header("Pattern 2: Spike Burst")]
        public string SpikeAnimation = "Skill";
        public AttackStep Spike = new AttackStep { AnimationState = "Skill", Duration = 1f, ActiveStart = 0.4f, ActiveEnd = 0.6f, Damage = 25, Knockback = 10f, HitboxOffset = new Vector2(0f, 1.2f), HitboxSize = new Vector2(6.4f, 3.6f) };

        [Header("Pattern 3: Summon (phase 2)")]
        public string SummonAnimation = "Summon";
        [Min(0.01f)] public float SummonDuration = 0.9f;
        [Min(0f)] public float SummonSpawnTime = 0.55f;
        public SummonMinion MinionPrefab;
        [Min(1)] public int MinionCount = 2;
        [Min(1)] public int MaxMinionsAlive = 4;

        [Header("Phase 2")]
        [Range(0f, 1f)] public float Phase2HealthRatio = 0.5f;
        [Min(1f)] public float Phase2SpeedMultiplier = 1.35f;
        [Range(0.1f, 1f)] public float Phase2IdleMultiplier = 0.6f;
        public string PhaseAnimation = "Phase";
        [Min(0f)] public float PhaseDuration = 1.4f;

        [Header("Death")]
        [Min(0f)] public float CorpseLifetime = 3f;
    }
}
