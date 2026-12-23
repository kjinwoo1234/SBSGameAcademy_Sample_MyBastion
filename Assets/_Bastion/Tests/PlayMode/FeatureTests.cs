using System.Collections;
using Bastion.Combat;
using Bastion.Core;
using Bastion.Dialogue;
using Bastion.Items;
using Bastion.Player;
using Bastion.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bastion.Tests
{
    public sealed class FeatureTests : BastionInputTestFixture
    {
        Keyboard keyboard;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [Test]
        public void Health_HealIsCappedAtMax()
        {
            var go = new GameObject("HealTarget");
            var health = go.AddComponent<Health>();
            health.TakeDamage(new DamageInfo(30, Vector2.right, 0f, null));
            Assert.IsTrue(health.Heal(100));
            Assert.AreEqual(health.Max, health.Current);
            Assert.IsFalse(health.Heal(10), "가득 찬 상태에서는 회복하지 않는다");
            Object.DestroyImmediate(go);
        }

        [UnityTest]
        public IEnumerator KillZone_KillsFallingTargetEvenIfInvincible()
        {
            var zone = new GameObject("KillZone");
            zone.transform.position = new Vector3(0f, -50f, 0f);
            zone.AddComponent<BoxCollider2D>().size = new Vector2(20f, 2f);
            zone.AddComponent<Bastion.Hazards.KillZone>();

            var faller = new GameObject("Faller");
            faller.transform.position = new Vector3(0f, -46f, 0f);
            faller.AddComponent<Rigidbody2D>();
            faller.AddComponent<BoxCollider2D>();
            var health = faller.AddComponent<Health>();
            health.InvincibleUntil = float.PositiveInfinity;
            bool died = false;
            health.Died += () => died = true;

            for (float t = 0f; t < 2f && !health.IsDead; t += Time.deltaTime)
                yield return null;

            Assert.IsTrue(health.IsDead, "떨어지면 무적이어도 사망한다");
            Assert.IsTrue(died);
            Object.Destroy(zone);
            Object.Destroy(faller);
        }

        [UnityTest]
        public IEnumerator Potion_HealsAndDisappears()
        {
            yield return LoadStage();
            var player = Object.FindAnyObjectByType<PlayerController>();
            player.Health.TakeDamage(Damage(50));
            int before = player.Health.Current;
            var potion = Object.Instantiate(LoadPrefab("Assets/_Bastion/Prefabs/Items/HealthPotion.prefab"), player.transform.position, Quaternion.identity);
            yield return Until(() => potion == null, 1f, "물약이 사라짐");
            Assert.Greater(player.Health.Current, before);
        }

        [UnityTest]
        public IEnumerator Potion_StaysAtFullHealth()
        {
            yield return LoadStage();
            var player = Object.FindAnyObjectByType<PlayerController>();
            var potion = Object.Instantiate(LoadPrefab("Assets/_Bastion/Prefabs/Items/HealthPotion.prefab"), player.transform.position, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(potion != null, "체력이 가득 차 있으면 남겨 둔다");
        }

        [UnityTest]
        public IEnumerator Dialogue_StopsTimeUntilLastLine()
        {
            yield return LoadStage();
            var player = Object.FindAnyObjectByType<PlayerController>();
            var npc = Object.FindAnyObjectByType<DialogueNpc>();
            Vector2 talk = npc.GetComponent<Collider2D>().bounds.center;
            MoveTo(player, talk.x, npc.transform.position.y + 0.05f);
            yield return new WaitForSeconds(0.3f);

            PressAndRelease(keyboard.downArrowKey);
            yield return Frames(3);
            Assert.IsTrue(DialogueBox.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);

            for (int i = 0; i < 20 && DialogueBox.IsOpen; i++)
            {
                PressAndRelease(keyboard.zKey);
                yield return Frames(3);
            }
            Assert.IsFalse(DialogueBox.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void Settings_AreSavedAndCanBeReset()
        {
            float music = GameSettings.MusicVolume, sfx = GameSettings.SfxVolume;
            try
            {
                GameSettings.MusicVolume = 0.25f;
                Assert.AreEqual(0.25f, PlayerPrefs.GetFloat("Bastion.MusicVolume"), 0.001f);
                GameSettings.SfxVolume = 5f;
                Assert.AreEqual(1f, GameSettings.SfxVolume, 0.001f, "0~1 밖의 값은 잘라서 저장한다");
                GameSettings.ResetToDefaults();
                Assert.Greater(GameSettings.MusicVolume, 0.25f);
            }
            finally
            {
                GameSettings.MusicVolume = music;
                GameSettings.SfxVolume = sfx;
            }
        }

        [UnityTest]
        public IEnumerator Pause_EscapeTogglesTimeScale()
        {
            yield return LoadStage();
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            yield return Frames(2);

            PressAndRelease(keyboard.escapeKey);
            yield return Frames(2);
            Assert.IsTrue(pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);

            PressAndRelease(keyboard.escapeKey);
            yield return Frames(2);
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
