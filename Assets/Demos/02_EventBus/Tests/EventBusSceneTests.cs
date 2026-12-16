#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TechLab.EventBus.Tests
{
    /// <summary>在同一次 Play 中验证目录往返、四路通知、漏退订复现及修复。</summary>
    public sealed class EventBusSceneTests
    {
        private const string Launcher = "Assets/Scenes/Launcher.unity";
        private const string Demo = "Assets/Demos/02_EventBus/02_EventBus.unity";

        /// <summary>通过运行时的场景切换入口触发实际的启用与禁用生命周期。</summary>
        /// <returns>由测试运行器逐帧推进的场景交互。</returns>
        [UnityTest]
        public IEnumerator DamageAndRepairAcrossScenes()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Launcher, new LoadSceneParameters(LoadSceneMode.Single));
            yield return Open("实验目录", Demo);
            var root = GameObject.Find("事件中心实验");
            root.SendMessage("Hit");
            // 测试程序集通过公开面板数据观察四个回调，与运行时代码保持程序集隔离。
            Component panel = root.GetComponent("EventBusDemo");
            Assert.AreEqual(85, Read(panel, "DisplayedHealth"));
            Assert.AreEqual(1, Read(panel, "CueCount"));
            Assert.AreEqual(1, Read(panel, "HitCount"));
            StringAssert.Contains("15", (string)Read(panel, "LastHit"));
            int baseline = (int)Read(panel, "StaleCalls");
            root.SendMessage("ArmLeak");
            yield return Open("事件中心实验", Launcher);
            yield return Open("实验目录", Demo);
            root = GameObject.Find("事件中心实验");
            panel = root.GetComponent("EventBusDemo");
            root.SendMessage("Hit");
            Assert.AreEqual(baseline + 1, Read(panel, "StaleCalls"));
            root.SendMessage("FixLeak");
            root.SendMessage("Hit");
            Assert.AreEqual(baseline + 1, Read(panel, "StaleCalls"));
            Assert.AreEqual(70, Read(panel, "DisplayedHealth"));
            yield return Open("事件中心实验", Launcher);
            yield return Open("实验目录", Demo);
            root = GameObject.Find("事件中心实验");
            root.SendMessage("Hit");
            Assert.AreEqual(baseline + 1, Read(root.GetComponent("EventBusDemo"), "StaleCalls"));
            yield return Open("事件中心实验", Launcher);
        }

        private static object Read(Component panel, string property)
        {
            return panel.GetType().GetProperty(property).GetValue(panel);
        }

        private static IEnumerator Open(string rootName, string path)
        {
            GameObject.Find(rootName).SendMessage("Open", path);
            float deadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().path != path && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(path, SceneManager.GetActiveScene().path);
        }
    }
}
#endif
