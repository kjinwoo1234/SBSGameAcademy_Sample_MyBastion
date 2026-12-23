using System.Collections;
using Bastion.Combat;
using Bastion.Core;
using Bastion.Hazards;
using Bastion.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bastion.Tests
{
    public sealed class TrapTests : BastionInputTestFixture
    {
        GameObject floor;
        GameObject placed;
        PlayerController player;
        Trap trap;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            floor = new GameObject("TestFloor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(40f, 1f);
            player = Object.Instantiate(LoadPrefab("Assets/_Bastion/Prefabs/Player.prefab"), Vector3.zero, Quaternion.identity)
                .GetComponent<PlayerController>();
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(player.gameObject);
            Object.DestroyImmediate(placed);
            Object.DestroyImmediate(floor);
            base.TearDown();
        }

        void SpawnTrap(string prefab, Vector3 position)
        {
            placed = Object.Instantiate(LoadPrefab($"Assets/_Bastion/Prefabs/Traps/{prefab}.prefab"), position, Quaternion.identity);
            trap = placed.GetComponent<Trap>();
        }

        IEnumerator WaitForPhase(Trap.Phase phase) => Until(() => trap.CurrentPhase == phase, 6f, "함정 단계 " + phase);

        [UnityTest]
        public IEnumerator FireTrap_NoDamageWhileIdleOrWarning()
        {
            SpawnTrap("FireTrap", Vector3.zero);
            yield return WaitForPhase(Trap.Phase.Warning);

            Assert.AreEqual(player.Health.Max, player.Health.Current);
        }

        [UnityTest]
        public IEnumerator FireTrap_WarningShowsSparks()
        {
            SpawnTrap("FireTrap", new Vector3(5f, 0f, 0f));
            yield return WaitForPhase(Trap.Phase.Warning);
            Assert.IsTrue(placed.GetComponentInChildren<AttackTelegraph>().IsPlaying);
        }

        [UnityTest]
        public IEnumerator FireTrap_DamagesOncePerCycle()
        {
            SpawnTrap("FireTrap", Vector3.zero);
            // 넉백과 피격 무적이 없는 표적으로 바꿔 함정 쪽 규칙만 본다.
            MoveTo(player, 15f, 0f);
            var go = new GameObject("Target") { layer = LayerMask.NameToLayer("Player") };
            go.transform.position = new Vector3(0f, 1f, 0f);
            go.AddComponent<BoxCollider2D>();
            var target = go.AddComponent<Health>();
            int hits = 0;
            target.Damaged += _ => hits++;
            yield return WaitForPhase(Trap.Phase.Active);
            yield return Until(() => trap.CurrentPhase != Trap.Phase.Active, 3f, "불기둥이 꺼짐");
            Object.Destroy(go);
            Assert.AreEqual(1, hits);
        }

        [UnityTest]
        public IEnumerator PushTrap_PushesAwayFromWall()
        {
            SpawnTrap("PushTrap", new Vector3(-0.6f, 0f, 0f));
            yield return Until(() => player.Health.Current < player.Health.Max, 5f, "기둥에 맞음");
            yield return new WaitForFixedUpdate();
            Assert.Greater(player.Velocity.x, 1f, "기둥이 나오는 쪽으로 밀린다");
        }

        [UnityTest]
        public IEnumerator Checkpoint_HealsAndRemembers()
        {
            yield return Until(() => player.IsGrounded, 2f, "착지");
            player.Health.TakeDamage(Damage(40));
            placed = Object.Instantiate(LoadPrefab("Assets/_Bastion/Prefabs/Checkpoint.prefab"), player.transform.position, Quaternion.identity);
            var checkpoint = placed.GetComponent<Checkpoint>();
            yield return Until(() => checkpoint.IsActive, 1f, "체크포인트 켜짐");
            Assert.AreEqual(player.Health.Max, player.Health.Current);
            Assert.IsTrue(CheckpointSystem.HasCheckpoint);
            Assert.AreEqual(checkpoint.SpawnPosition, CheckpointSystem.Position);
        }
    }
}
