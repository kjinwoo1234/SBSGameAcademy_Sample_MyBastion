using Bastion.Enemy;
using UnityEngine;

namespace Bastion.Audio
{
    /// <summary>적이 공격 판정을 내는 순간 공격음을 낸다.</summary>
    [RequireComponent(typeof(EnemyController))]
    public sealed class EnemySounds : MonoBehaviour
    {
        [SerializeField] AudioClip attackSound;

        EnemyController enemy;

        void Awake() => enemy = GetComponent<EnemyController>();

        void OnEnable() => enemy.AttackReleased += OnAttackReleased;

        void OnDisable() => enemy.AttackReleased -= OnAttackReleased;

        void OnAttackReleased() => SoundManager.PlaySfx(attackSound);
    }
}
