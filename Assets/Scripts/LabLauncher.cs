using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace TechLab
{
    /// <summary>提供运行中的实验目录与返回按钮。编辑器支持打开构建列表中未启用的实验。</summary>
    public sealed class LabLauncher : MonoBehaviour
    {
        /// <summary>实验目录场景在工程中的路径。</summary>
        public const string ScenePath = "Assets/Scenes/Launcher.unity";
        private readonly List<string> demos = new List<string>();
        private bool loading;
        private bool atLauncher;

        private void Awake()
        {
            atLauncher = gameObject.scene.path == ScenePath;
            if (!atLauncher) return;
#if UNITY_EDITOR
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Demos" }))
                demos.Add(AssetDatabase.GUIDToAssetPath(guid));
#else
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (path.StartsWith("Assets/Demos/", StringComparison.Ordinal)) demos.Add(path);
            }
#endif
            demos.Sort(StringComparer.Ordinal);
        }

        private void OnGUI()
        {
            if (loading) return;
            if (!atLauncher)
            {
                if (GUI.Button(new Rect(12, Screen.height - 48, 160, 36), "返回实验目录"))
                    Open(ScenePath);
                return;
            }
            GUILayout.BeginArea(new Rect(24, 24, 360, Screen.height - 48), GUI.skin.box);
            GUILayout.Label("Unity 技术实验室");
            foreach (string path in demos)
                if (GUILayout.Button(System.IO.Path.GetFileNameWithoutExtension(path))) Open(path);
            GUILayout.EndArea();
        }

        /// <summary>在当前 Play 会话中切换到指定实验或返回目录。</summary>
        /// <param name="path">已生成场景的工程相对路径。</param>
        /// <exception cref="ArgumentException">场景路径无效。</exception>
        public void Open(string path)
        {
            if (loading) return;
#if UNITY_EDITOR
            // Demo 默认不参与构建，此 API 允许在编辑器 Play 中按资源路径加载。
            EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
#endif
            loading = true;
        }
    }
}
