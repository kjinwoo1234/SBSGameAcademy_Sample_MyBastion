using System.Collections;
using Bastion.Boss;
using Bastion.Enemy;
using Bastion.Hazards;
using Bastion.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bastion.Tests
{
    public sealed class Stage1TraversalTests : BastionInputTestFixture
    {
        Keyboard keyboard;
        PlayerController player;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        /// <summary>지형만 남기고 적과 함정, 보스방을 지운다.</summary>
        IEnumerator OpenEmptyStage()
        {
            yield return LoadStage();
            foreach (var enemy in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include)) Object.Destroy(enemy.gameObject);
            foreach (var trap in Object.FindObjectsByType<Trap>(FindObjectsInactive.Include)) Object.Destroy(trap.gameObject);
            Object.Destroy(Object.FindAnyObjectByType<BossArena>().gameObject);
            player = Object.FindAnyObjectByType<PlayerController>();
            yield return Until(() => player.IsGrounded, 2f, "착지");
        }

        [UnityTest]
        public IEnumerator RightAndJump_ReachesEndOfStage()
        {
            yield return OpenEmptyStage();
            int ground = LayerMask.GetMask("Ground");
            Press(keyboard.rightArrowKey);
            float blocked = 0f, heldUntil = -1f, best = player.transform.position.x, bestTime = Time.time;
            while (player.transform.position.x < 90f)
            {
                Assert.IsFalse(player.Health.IsDead, $"x={best:F1}에서 떨어짐");
                if (player.transform.position.x > best + 0.2f) { best = player.transform.position.x; bestTime = Time.time; }
                Assert.Less(Time.time - bestTime, 6f, $"x={best:F1}에서 막힘");

                Vector2 feet = player.transform.position;
                blocked = player.Velocity.x < 1f ? blocked + Time.deltaTime : 0f;
                bool gap = !Physics2D.Raycast(feet + new Vector2(0.9f, 0.5f), Vector2.down, 20f, ground);
                // 앞에 머리 높이 발판이 있으면 아래로 들어가지 않고 위로 올라간다.
                bool ledge = Physics2D.Raycast(feet + new Vector2(0f, 4f), Vector2.right, 1.5f, ground);
                bool wantsJump = player.IsGrounded ? blocked > 0.08f || gap || ledge : player.Velocity.y < 0f && player.CanAirJump && (blocked > 0.08f || gap || ledge);
                if (heldUntil > 0f && Time.time > heldUntil) { Release(keyboard.upArrowKey); heldUntil = -1f; }
                else if (heldUntil < 0f && wantsJump) { Press(keyboard.upArrowKey); heldUntil = Time.time + 0.35f; }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Slope_DoesNotSlide()
        {
            yield return OpenEmptyStage();
            MoveTo(player, 52f, 1.6f);
            yield return new WaitForSeconds(0.6f); // 착지하면서 밀린 속도까지 멎게 기다린다
            Assert.IsTrue(player.IsGrounded);
            Vector3 before = player.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(before.x, player.transform.position.x, 0.02f);
            Assert.AreEqual(before.y, player.transform.position.y, 0.02f);
        }
    }
}
