using System.Collections;
using Bastion.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bastion.Tests
{
    public sealed class PlayerMovementTests : BastionInputTestFixture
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
            Object.DestroyImmediate(player.gameObject);
            Object.DestroyImmediate(floor);
            base.TearDown();
        }

        IEnumerator Landed() => Until(() => player.IsGrounded, 2f, "착지");

        /// <summary>바닥에서 뛰어 가장 높이 올라간 높이를 잰다.</summary>
        IEnumerator MeasureJump(float holdTime, System.Action<float> result)
        {
            yield return Landed();
            float startY = player.transform.position.y, top = startY;
            Press(keyboard.upArrowKey);
            bool released = false;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                if (!released && t >= holdTime) { Release(keyboard.upArrowKey); released = true; }
                top = Mathf.Max(top, player.transform.position.y);
                if (t > 0.2f && player.IsGrounded) break;
                yield return null;
            }
            if (!released) Release(keyboard.upArrowKey);
            result(top - startY);
        }

        [UnityTest]
        public IEnumerator Run_ReachesMaxSpeed()
        {
            yield return Landed();
            Press(keyboard.rightArrowKey);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(player.Data.MaxRunSpeed, player.Velocity.x, 0.1f);
        }

        [UnityTest]
        public IEnumerator Run_StopsAfterRelease()
        {
            yield return Landed();
            Press(keyboard.leftArrowKey);
            yield return new WaitForSeconds(0.3f);
            Assert.Less(player.Velocity.x, -1f);
            Assert.AreEqual(-1, player.FacingDirection);
            Release(keyboard.leftArrowKey);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, player.Velocity.x, 0.05f);
        }

        [UnityTest]
        public IEnumerator Jump_HeldReachesConfiguredHeight()
        {
            float height = 0f;
            yield return MeasureJump(10f, h => height = h);
            Assert.AreEqual(player.Data.JumpHeight, height, 0.35f);
        }

        [UnityTest]
        public IEnumerator Jump_ReleasedEarlyIsLower()
        {
            float height = 0f;
            yield return MeasureJump(0.05f, h => height = h);
            Assert.Greater(height, 0.3f);
            Assert.Less(height, player.Data.JumpHeight * 0.75f);
        }

        [UnityTest]
        public IEnumerator CoyoteTime_JumpsJustAfterLeavingEdge()
        {
            yield return Landed();
            bool jumped = false;
            player.Jumped += () => jumped = true;
            floor.SetActive(false);
            yield return Until(() => !player.IsGrounded, 1f, "발밑이 사라짐");
            PressAndRelease(keyboard.upArrowKey);
            yield return new WaitForSeconds(0.08f);
            Assert.IsTrue(jumped, "발판을 벗어난 직후에는 땅에서 뛴 것으로 친다");
        }

        [UnityTest]
        public IEnumerator CoyoteTime_ExpiredUsesAirJump()
        {
            yield return Landed();
            bool jumped = false, airJumped = false;
            player.Jumped += () => jumped = true;
            player.AirJumped += () => airJumped = true;
            floor.SetActive(false);
            yield return Until(() => !player.IsGrounded, 1f, "발밑이 사라짐");
            yield return new WaitForSeconds(player.Data.CoyoteTime + 0.08f);
            PressAndRelease(keyboard.upArrowKey);
            yield return new WaitForSeconds(0.08f);
            Assert.IsFalse(jumped);
            Assert.IsTrue(airJumped);
        }

        [UnityTest]
        public IEnumerator JumpBuffer_JumpsOnLanding()
        {
            yield return Landed();
            // 공중 점프를 다 쓴 채로 떨어지게 한다.
            PressAndRelease(keyboard.upArrowKey);
            yield return new WaitForSeconds(0.15f);
            PressAndRelease(keyboard.upArrowKey);
            yield return Until(() => player.AirJumpsRemaining == 0, 1f, "공중 점프");
            int jumps = 0;
            player.Jumped += () => jumps++;
            yield return Until(() => player.Velocity.y < 0f && player.transform.position.y < 0.6f, 3f, "땅에 닿기 직전");
            PressAndRelease(keyboard.upArrowKey);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1, jumps, "닿기 직전에 누른 점프가 착지하면서 나간다");
        }

        [UnityTest]
        public IEnumerator AirJump_OnlyConfiguredTimes()
        {
            yield return Landed();
            int airJumps = 0;
            player.AirJumped += () => airJumps++;
            for (int i = 0; i < 4; i++)
            {
                PressAndRelease(keyboard.upArrowKey);
                yield return new WaitForSeconds(0.15f);
            }
            Assert.AreEqual(player.Data.MaxAirJumps, airJumps);
        }

        [UnityTest]
        public IEnumerator Dash_MovesForwardAndIsInvincible()
        {
            yield return Landed();
            float startX = player.transform.position.x;
            PressAndRelease(keyboard.xKey);
            yield return Until(() => player.StateMachine.CurrentState == player.DashState, 0.5f, "구르기 시작");
            yield return new WaitForSeconds(0.08f);
            Assert.IsTrue(player.IsInvincible);
            Assert.IsFalse(player.Health.TakeDamage(Damage(10)));
            yield return Until(() => player.StateMachine.CurrentState != player.DashState, 1f, "구르기 끝");
            Assert.Greater(player.transform.position.x - startX, 2f);
        }

        [UnityTest]
        public IEnumerator Dash_WaitsForCooldown()
        {
            yield return Landed();
            PressAndRelease(keyboard.xKey);
            yield return Until(() => player.StateMachine.CurrentState == player.DashState, 0.5f, "구르기 시작");
            yield return Until(() => player.StateMachine.CurrentState != player.DashState, 1f, "구르기 끝");
            Assert.IsFalse(player.IsDashReady);
            yield return new WaitForSeconds(player.Data.DashCooldown + 0.05f);
            Assert.IsTrue(player.IsDashReady);
        }
    }
}
