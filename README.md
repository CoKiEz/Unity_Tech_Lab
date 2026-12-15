# Unity_Tech_Lab
A repository of experimental demos using the Unity technology stack

用 Unity 2022.3.62f2 打开本仓库根目录，双击 `Assets/Scenes/Launcher.unity` 后按 Play。点击 `01_ObjectPool` 进入实验，在运行中点击「返回实验目录」即可切换。

| 模块 | 内容 | 状态 |
| --- | --- | --- |
| M0 | 工程基线与验证环境 | 入口与验证流水线已跑通，基线清理进行中 |
| 01 | [对象池](Assets/Demos/01_ObjectPool/README.md) | L2，PlayMode 已通过，待用户验收 |
| 02 | 事件中心 | 待 M0 和 Demo 01 验收通过 |

要复验对象池，在 Unity 的 **Window → General → Test Runner** 打开 **PlayMode**，运行 `LauncherRoundTripRecyclesAndDestroys`。它会从目录进入实验，验证两种模式的回收行为，然后返回目录。
