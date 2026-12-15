using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TechLab.ObjectPool.EditorTools
{
    /// <summary>生成对象池实验与入口场景，保留构建列表中的其他场景。</summary>
    public static class DemoBuilder
    {
        private const string DemoPath = "Assets/Demos/01_ObjectPool/01_ObjectPool.unity";

        /// <summary>在实验室内重建两个场景并登记到构建列表。</summary>
        /// <exception cref="InvalidOperationException">目标场景正在编辑或场景无法保存。</exception>
        [MenuItem("TechLab/Rebuild/01_ObjectPool")]
        public static void Build()
        {
            foreach (string path in new[] { LabLauncher.ScenePath, DemoPath })
                if (!Application.isBatchMode && SceneManager.GetSceneByPath(path).isLoaded)
                    throw new InvalidOperationException("请先保存并关闭目标场景：" + path);
            CreateScene(LabLauncher.ScenePath, false);
            CreateScene(DemoPath, true);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != LabLauncher.ScenePath && s.path != DemoPath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(LabLauncher.ScenePath, true));
            scenes.Add(new EditorBuildSettingsScene(DemoPath, false));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void CreateScene(string path, bool includeDemo)
        {
            Scene previous = SceneManager.GetActiveScene();
            // 批处理从未命名场景启动，使用独占场景；交互式重建保留用户当前打开的场景。
            bool batch = Application.isBatchMode;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,
                batch ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var roots = scene.GetRootGameObjects();
                Camera camera = roots.Select(o => o.GetComponent<Camera>()).First(c => c != null);
                // 批处理没有 Inspector 为默认相机和灯光补齐 URP 组件，需在保存前创建。
                camera.GetUniversalAdditionalCameraData();
                foreach (Light light in roots.SelectMany(root => root.GetComponentsInChildren<Light>()))
                    light.GetUniversalAdditionalLightData();
                camera.transform.SetPositionAndRotation(new Vector3(0, 0, -10), Quaternion.identity);
                camera.orthographic = true;
                camera.orthographicSize = 5.8f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.04f, 0.06f, 0.10f);
                GameObject root = new GameObject(includeDemo ? "对象池实验" : "实验目录");
                root.AddComponent<LabLauncher>();
                if (includeDemo) root.AddComponent<ObjectPoolDemo>();
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new InvalidOperationException("保存场景失败：" + path);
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
