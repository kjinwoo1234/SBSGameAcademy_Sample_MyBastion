using System.Collections;
using System.Linq;
using Bastion.Boss;
using Bastion.Combat;
using Bastion.Core;
using Bastion.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bastion.Tests
{
    public sealed class BossAndFlowTests : BastionInputTestFixture
    {
        PlayerController player;
        BossController boss;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
        }

        IEnumerator OpenStage()
        {
            yield return LoadStage();
            player = Object.FindAnyObjectByType<PlayerController>();
            boss = Object.FindAnyObjectByType<BossController>();
        }

        IEnumerator EnterArena()
        {
            yield return OpenStage();
            MoveTo(player, 64f, 2.05f);
            yield return Until(() => boss.IsActive, 2f, "보스가 깨어남");
        }

        static GameObject Child(string parent, string child) => GameObject.Find(parent).transform.Find(child).gameObject;

        [UnityTest]
        public IEnumerator Boss_IsInvincibleBeforeArena()
        {
            yield return OpenStage();
            Assert.IsFalse(boss.IsActive);
            Assert.IsFalse(boss.Health.TakeDamage(Damage(50)));
            Assert.AreEqual(boss.Health.Max, boss.Health.Current);
        }

        [UnityTest]
        public IEnumerator Arena_ClosesGateAndShowsBossHealth()
        {
            yield return OpenStage();
            var gate = Child("BossArena", "Gate");
            Assert.IsFalse(gate.activeSelf);
            Assert.IsNull(GameObject.Find("BossHUD"));
            MoveTo(player, 64f, 2.05f);
            yield return Until(() => boss.IsActive, 2f, "보스가 깨어남");
            Assert.IsTrue(gate.activeSelf);
            Assert.IsNotNull(GameObject.Find("BossHUD"));
        }

        [UnityTest]
        public IEnumerator Boss_TelegraphsBeforeDamage()
        {
            yield return EnterArena();
            var telegraph = boss.GetComponentInChildren<AttackTelegraph>();
            float warnedAt = -1f;
            for (float t = 0f; t < 15f && player.Health.Current == player.Health.Max; t += Time.deltaTime)
            {
                if (warnedAt < 0f && telegraph.IsPlaying)
                    warnedAt = Time.time;
                yield return null;
            }
            Assert.Less(player.Health.Current, player.Health.Max, "가만히 있으면 맞는다");
            Assert.Greater(warnedAt, 0f, "맞기 전에 예고가 나온다");
            Assert.Greater(Time.time - warnedAt, 0.3f, "예고를 보고 피할 시간이 있다");
        }

        [UnityTest]
        public IEnumerator Boss_EntersPhaseTwoAtHalfHealth()
        {
            yield return EnterArena();
            Assert.IsTrue(boss.Health.TakeDamage(Damage(boss.Health.Max / 2)));
            yield return null;
            Assert.AreEqual(2, boss.Phase);
            Assert.IsFalse(boss.Health.TakeDamage(Damage(10)), "포효하는 동안은 맞지 않는다");
        }

        [UnityTest]
        public IEnumerator Boss_SummonsMinionsThatVanishOnDeath()
        {
            yield return EnterArena();
            player.Health.InvincibleUntil = float.PositiveInfinity;
            boss.Health.TakeDamage(Damage(boss.Health.Max / 2));
            yield return Until(() => Object.FindObjectsByType<SummonMinion>(FindObjectsInactive.Exclude).Length >= 2, 6f, "소환");
            yield return Until(() => !boss.Health.IsInvincible, 3f, "포효 끝");
            boss.Health.Kill();
            yield return Until(() => Object.FindObjectsByType<SummonMinion>(FindObjectsInactive.Exclude).All(m => !m.IsAlive), 2f, "정령 소멸");
        }

        [UnityTest]
        public IEnumerator Clear_IsRaisedAfterBossDies()
        {
            yield return EnterArena();
            bool cleared = false;
            System.Action onCleared = () => cleared = true;
            GameFlow.StageCleared += onCleared;
            boss.Health.Kill();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(cleared, "바로 뜨지 않고 잠시 기다린다");
            yield return Until(() => cleared, 4f, "클리어");
            GameFlow.StageCleared -= onCleared;
        }

        [UnityTest]
        public IEnumerator Respawn_ReloadsStageAfterDeath()
        {
            yield return OpenStage();
            Vector3 start = player.transform.position;
            player.Health.Kill();
            yield return Until(() => player == null, 5f, "씬 다시 불러오기");
            yield return null;
            var again = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsFalse(again.Health.IsDead);
            Assert.AreEqual(start.x, again.transform.position.x, 0.5f);
        }

        [UnityTest]
        public IEnumerator Respawn_StartsAtCheckpoint()
        {
            yield return OpenStage();
            var checkpoint = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude).OrderBy(c => c.transform.position.x).First();
            Vector3 spawn = checkpoint.SpawnPosition;
            MoveTo(player, spawn.x, spawn.y);
            yield return Until(() => checkpoint.IsActive, 2f, "체크포인트 켜짐");
            player.Health.Kill();
            yield return Until(() => player == null, 5f, "씬 다시 불러오기");
            yield return null;
            Assert.AreEqual(spawn.x, Object.FindAnyObjectByType<PlayerController>().transform.position.x, 0.5f);
        }
    }
}
