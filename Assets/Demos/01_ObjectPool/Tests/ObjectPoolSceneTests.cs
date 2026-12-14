#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TechLab.ObjectPool.Tests
{
    /// <summary>通过已保存的场景检验借还、模式切换与返回目录的完整 Play 流程。</summary>
    public sealed class ObjectPoolSceneTests
    {
        /// <summary>验证暂停发射后池化实例全部返库，直接模式全部销毁，且能返回目录。</summary>
        /// <returns>由 PlayMode 测试运行器逐帧执行的协程。</returns>
        [UnityTest]
        public IEnumerator LauncherRoundTripRecyclesAndDestroys()
        {
            const string launcher = "Assets/Scenes/Launcher.unity";
            const string demo = "Assets/Demos/01_ObjectPool/01_ObjectPool.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(launcher, new LoadSceneParameters(LoadSceneMode.Single));
            GameObject.Find("实验目录").SendMessage("Open", demo);
            yield return WaitForScene(demo);
            GameObject root = GameObject.Find("对象池实验");
            Assert.IsNotNull(root);
            yield return new WaitForSeconds(0.25f);
            Assert.Greater(ActiveChildren(root), 0);
            root.SendMessage("ToggleEmission");
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(0, ActiveChildren(root));
            Assert.AreEqual(257, root.transform.childCount, "模板与 256 个库存应保留");

            // 第二轮发射超过单颗子弹的寿命；既检查活跃小球，也检查对象身份保持不变。
            var originals = new HashSet<int>();
            foreach (Transform child in root.transform) originals.Add(child.GetInstanceID());
            root.SendMessage("ToggleEmission");
            yield return new WaitForSeconds(2f);
            Assert.Greater(ActiveChildren(root), 0);
            foreach (Transform child in root.transform)
                Assert.IsTrue(originals.Contains(child.GetInstanceID()), "预热库存足够时应复用原有实例");
            // 批处理没有可依赖的 Game 窗口，直接采集场景相机，核对小球材质与画面。
            if (Application.isBatchMode && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                SaveCameraFrame();
            yield return null;
            root.SendMessage("ToggleEmission");
            root.SendMessage("SwitchMode");
            root.SendMessage("ToggleEmission");
            yield return new WaitForSeconds(0.25f);
            Assert.Greater(ActiveChildren(root), 0);
            root.SendMessage("ToggleEmission");
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(1, root.transform.childCount, "直接模式只保留隐藏模板");
            root.SendMessage("Open", launcher);
            yield return WaitForScene(launcher);
            Assert.IsNotNull(GameObject.Find("实验目录"));
        }

        private static IEnumerator WaitForScene(string path)
        {
            // 使用真实时间限制等待，切场失败能给出断言位置。
            float deadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().path != path && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(path, SceneManager.GetActiveScene().path);
        }

        private static int ActiveChildren(GameObject root)
        {
            int count = 0;
            foreach (Transform child in root.transform)
                if (child.gameObject.activeSelf) count++;
            return count;
        }

        private static void SaveCameraFrame()
        {
            Camera camera = Camera.main;
            Assert.IsNotNull(camera);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(800, 450, 24);
            var frame = new Texture2D(800, 450, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                frame.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,
                    "../Logs/01_pooled.png"), frame.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(frame);
            }
        }
    }
}
#endif
