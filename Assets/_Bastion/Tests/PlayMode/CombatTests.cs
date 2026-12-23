using System.Collections;
using Bastion.Combat;
using Bastion.Enemy;
using Bastion.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bastion.Tests
{
    public sealed class CombatTests : BastionInputTestFixture
    {
        Keyboard keyboard;
        GameObject floor;
        PlayerController player;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            floor = MakeFloor();
            player = Object.Instantiate(LoadPrefab("Assets/_Bastion/Prefabs/Player.prefab"), Vector3.zero, Quaternion.identity).GetComponent<PlayerController>();
        }

        public override void TearDown()
        {
            foreach (var health in Object.FindObjectsByType<Health>(FindObjectsInactive.Include))
                Object.DestroyImmediate(health.gameObject);
            foreach (var projectile in Object.FindObjectsByType<Projectile>(FindObjectsInactive.Include))
                Object.DestroyImmediate(projectile.gameObject);
            Object.DestroyImmediate(floor);
            base.TearDown();
        }

        static Health MakeTarget(float x)
        {
            var go = new GameObject("Target") { layer = LayerMask.NameToLayer("Enemy") };
            go.transform.position = new Vector3(x, 1f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(1f, 2f);
            return go.AddComponent<Health>();
        }

        static EnemyController Spawn(string prefab, float x) =>
            Object.Instantiate(LoadPrefab($"Assets/_Bastion/Prefabs/{prefab}.prefab"), new Vector3(x, 0f, 0f), Quaternion.identity).GetComponent<EnemyController>();

        IEnumerator Attack()
        {
            yield return Until(() => player.IsGrounded, 2f, "착지");
            PressAndRelease(keyboard.zKey);
            yield return Until(() => player.StateMachine.CurrentState == player.AttackState, 0.5f, "공격 시작");
            yield return Until(() => player.StateMachine.CurrentState != player.AttackState, 1.5f, "공격 끝");
        }

        [UnityTest]
        public IEnumerator Attack_HitsOnlyEnemyInFront()
        {
            var front = MakeTarget(1.5f);
            var back = MakeTarget(-1.5f);
            yield return Attack();
            Assert.Less(front.Current, front.Max);
            Assert.AreEqual(back.Max, back.Current);
        }

        [UnityTest]
        public IEnumerator Attack_HitsTargetOncePerSwing()
        {
            var target = MakeTarget(1.5f);
            yield return Attack();
            Assert.AreEqual(player.CombatData.Combo[0].Damage, target.Max - target.Current);
        }

        [UnityTest]
        public IEnumerator Combo_ReachesThirdAttack()
        {
            var steps = new System.Collections.Generic.List<int>();
            player.AttackStarted += steps.Add;
            yield return Until(() => player.IsGrounded, 2f, "착지");
            for (float t = 0f; t < 1.6f && steps.Count < 3; t += 0.1f)
            {
                PressAndRelease(keyboard.zKey);
                yield return new WaitForSeconds(0.1f);
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, steps);
        }

        [UnityTest]
        public IEnumerator HitStop_RestoresTimeScale()
        {
            HitStop.Request(0.08f);
            yield return null;
            Assert.IsTrue(HitStop.IsStopped);
            Assert.AreEqual(0f, Time.timeScale);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.IsFalse(HitStop.IsStopped);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Hurt_GivesShortInvincibility()
        {
            yield return Until(() => player.IsGrounded, 2f, "착지");
            Assert.IsTrue(player.Health.TakeDamage(Damage(10)));
            yield return null;
            Assert.IsFalse(player.Health.TakeDamage(Damage(10)), "맞은 직후에는 다시 맞지 않는다");
            yield return new WaitForSeconds(player.CombatData.HurtInvincibleTime + 0.1f);
            Assert.IsTrue(player.Health.TakeDamage(Damage(10)));
        }

        // 방패는 확률로 막으므로 여러 번 물어본다.
        static int CountBlocks(EnemyController enemy, float direction)
        {
            int blocked = 0;
            for (int i = 0; i < 200; i++)
                if (enemy.Health.BlockFilter(Damage(10, direction)))
                    blocked++;
            return blocked;
        }

        [UnityTest]
        public IEnumerator Shield_BlocksSomeFrontAttacks()
        {
            var skeleton = Spawn("Skeleton", 12f);
            yield return new WaitForSeconds(0.2f);
            skeleton.Face(-1f);
            Assert.That(CountBlocks(skeleton, 1f), Is.InRange(1, 199));
        }

        [UnityTest]
        public IEnumerator Shield_DoesNotBlockFromBehind()
        {
            var skeleton = Spawn("Skeleton", 12f);
            yield return new WaitForSeconds(0.2f);
            skeleton.Face(-1f);
            Assert.AreEqual(0, CountBlocks(skeleton, -1f));
        }

        [UnityTest]
        public IEnumerator Skeleton_ChasesPlayerInSight()
        {
            var skeleton = Spawn("Skeleton", 5f);
            yield return null;
            float start = skeleton.DistanceToTarget;
            yield return new WaitForSeconds(0.7f);
            Assert.Less(skeleton.DistanceToTarget, start - 0.7f);
        }

        [UnityTest]
        public IEnumerator Skeleton_AttackDamagesPlayer()
        {
            var skeleton = Spawn("Skeleton", 1.6f);
            yield return Until(() => player.Health.Current < player.Health.Max, 4f, "해골의 공격");
            Assert.AreEqual(skeleton.Data.Attack.Damage, player.Health.Max - player.Health.Current);
        }

        [UnityTest]
        public IEnumerator Skeleton_DisappearsAfterDeath()
        {
            var skeleton = Spawn("Skeleton", 8f);
            yield return null;
            skeleton.Health.Kill();
            yield return Until(() => skeleton == null, 5f, "시체가 사라짐");
        }

        [UnityTest]
        public IEnumerator Wizard_FireballDamagesPlayer()
        {
            Spawn("Wizard", 6f);
            yield return Until(() => Object.FindAnyObjectByType<Projectile>() != null, 5f, "화염구 발사");
            yield return Until(() => player.Health.Current < player.Health.Max, 3f, "화염구에 맞음");
        }

        [UnityTest]
        public IEnumerator Player_DiesAndIgnoresInput()
        {
            yield return Until(() => player.IsGrounded, 2f, "착지");
            player.Health.TakeDamage(Damage(player.Health.Max));
            yield return new WaitForSeconds(0.2f);
            Assert.AreSame(player.DeadState, player.StateMachine.CurrentState);
            float x = player.transform.position.x;
            Press(keyboard.rightArrowKey);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(x, player.transform.position.x, 0.3f);
        }
    }
}
