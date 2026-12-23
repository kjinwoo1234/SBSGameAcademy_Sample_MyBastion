using System.Collections;
using Bastion.Combat;
using Bastion.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Bastion.Tests
{
    /// <summary>
    /// 플레이 모드 테스트의 공통 준비. 에디터 창이 포커스를 잃어도 가짜 입력이 사라지지 않게 하고,
    /// 테스트가 불러온 씬을 다음 테스트 전에 내린다.
    /// </summary>
    public abstract class BastionInputTestFixture : InputTestFixture
    {
        protected const string StagePath = "Assets/_Bastion/Scenes/Stage1.unity";

        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            Application.runInBackground = true;
            Time.timeScale = 1f;
            CheckpointSystem.Clear();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            CheckpointSystem.Clear();
            // 터치 버튼처럼 입력 장치를 쥔 오브젝트가 있으므로, 입력을 되돌리기 전에 씬의 오브젝트부터 지운다.
            var scene = SceneManager.GetActiveScene();
            if (scene.path == StagePath)
                foreach (var root in scene.GetRootGameObjects())
                    Object.DestroyImmediate(root);
            base.TearDown();
        }

        [UnityTearDown]
        public IEnumerator UnloadStage()
        {
            if (SceneManager.GetActiveScene().path != StagePath)
                yield break;
            var stage = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(stage);
        }

        protected static T LoadAsset<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
#else
            return null;
#endif
        }

        protected static GameObject LoadPrefab(string path) => LoadAsset<GameObject>(path);

        /// <summary>Stage1을 불러와 다 열릴 때까지 기다린다.</summary>
        protected static IEnumerator LoadStage()
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(StagePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            // 이 테스트들은 가짜 키보드로 조작한다. 화면 버튼은 가짜 입력과 함께 쓰면 씬이 내려갈 때 오류를 내므로 지운다.
            foreach (var control in Object.FindObjectsByType<OnScreenControl>(FindObjectsInactive.Include))
                Object.DestroyImmediate(control.gameObject);
        }

        protected static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
                yield return null;
        }

        /// <summary>조건이 맞을 때까지 기다린다. 시간 안에 맞지 않으면 테스트가 실패한다.</summary>
        protected static IEnumerator Until(System.Func<bool> condition, float timeout, string what)
        {
            for (float t = 0f; t < timeout; t += Time.unscaledDeltaTime)
            {
                if (condition())
                    yield break;
                yield return null;
            }
            Assert.Fail($"{timeout}초 안에 일어나지 않음: {what}");
        }

        protected static GameObject MakeFloor(float centerX = 0f, float width = 40f, float top = 0f)
        {
            var floor = new GameObject("TestFloor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector3(centerX, top - 0.5f, 0f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(width, 1f);
            return floor;
        }

        protected static void MoveTo(Component target, float x, float y)
        {
            var body = target.GetComponent<Rigidbody2D>();
            target.transform.position = new Vector3(x, y, 0f);
            body.position = new Vector2(x, y);
            body.linearVelocity = Vector2.zero;
        }

        protected static DamageInfo Damage(int amount, float direction = 1f) => new DamageInfo(amount, new Vector2(direction, 0f), 0f, null);
    }
}
