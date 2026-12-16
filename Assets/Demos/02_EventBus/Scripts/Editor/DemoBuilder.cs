using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TechLab.EventBus.EditorTools
{
    /// <summary>生成事件中心实验场景，并将场景登记到实验室的构建列表。</summary>
    public static class DemoBuilder
    {
        private const string Path = "Assets/Demos/02_EventBus/02_EventBus.unity";

        /// <summary>从 TechLab 菜单或批处理重建 Demo 02。Launcher 在 Play 中按路径发现该场景。</summary>
        /// <exception cref="InvalidOperationException">目标场景正在编辑，或场景未能保存。</exception>
        [MenuItem("TechLab/Rebuild/02_EventBus")]
        public static void Build()
        {
            bool batch = Application.isBatchMode;
            if (!batch && SceneManager.GetSceneByPath(Path).isLoaded)
                throw new InvalidOperationException("请先保存并关闭事件中心场景。");
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                batch ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var eye = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                eye.tag = "MainCamera";
                Camera camera = eye.GetComponent<Camera>();
                camera.GetUniversalAdditionalCameraData();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.04f, 0.06f, 0.10f);
                new GameObject("事件中心实验", typeof(LabLauncher), typeof(EventBusDemo));
                if (!EditorSceneManager.SaveScene(scene, Path))
                    throw new InvalidOperationException("事件中心场景保存失败。");
                // 保留其他实验的构建配置，重复执行只登记一次。
                if (!EditorBuildSettings.scenes.Any(entry => entry.path == Path))
                    EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Path, false)).ToArray();
            }
            finally
            {
                if (!batch)
                {
                    SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
