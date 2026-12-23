using UnityEngine;

namespace Bastion.Combat
{
    /// <summary>공격 판정을 시험하는 허수아비. 맞으면 Console에 피해를 찍는다.</summary>
    public sealed class TrainingDummy : MonoBehaviour, IDamageable
    {
        public bool IsDead => false;

        public bool TakeDamage(in DamageInfo info)
        {
            Debug.Log($"{name}: {info.Amount} 피해, 넉백 {info.Knockback}");
            return true;
        }
    }
}
