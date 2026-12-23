using System;
using Bastion.Boss;
using UnityEngine;

namespace Bastion.Audio
{
    /// <summary>보스가 시작한 행동의 이름에 맞는 효과음을 낸다. 짝은 Inspector에서 추가한다.</summary>
    [RequireComponent(typeof(BossController))]
    public sealed class BossSounds : MonoBehaviour
    {
        [Serializable]
        struct ActionSound
        {
            public string Action;
            public AudioClip Clip;
        }

        [SerializeField] ActionSound[] sounds;

        BossController boss;

        void Awake() => boss = GetComponent<BossController>();

        void OnEnable() => boss.ActionStarted += OnActionStarted;

        void OnDisable() => boss.ActionStarted -= OnActionStarted;

        void OnActionStarted(string action)
        {
            foreach (var sound in sounds)
            {
                if (sound.Action == action)
                {
                    SoundManager.PlaySfx(sound.Clip);
                    return;
                }
            }
        }
    }
}
