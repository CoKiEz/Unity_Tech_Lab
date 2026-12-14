using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;

namespace TechLab.ObjectPool
{
    /// <summary>按相同轨迹和速率运行两组实验，用实例数与内存采样观察复用效果。</summary>
    public sealed class ObjectPoolDemo : MonoBehaviour
    {
        #region 常量与序列化字段
        private const int Rate = 200;
        private const int Capacity = 256;
        #endregion

        #region 运行时状态
        private readonly List<Bullet> active = new List<Bullet>(Capacity);
        private ObjectPool<Bullet> pool;
        private Bullet template;
        private bool pooled = true;
        private bool emitting = true;
        private float credit;
        private int emitted;
        private int created;
        private int gcStart;
        private ProfilerRecorder gcAlloc;
        private float nextSample;
        private string modeText;
        private string countText;
        private string memoryText;
        #endregion

        #region Unity 生命周期
        private void Awake()
        {
            // 两组共享同一个无碰撞球体模板，避免把物理开销算入池化差异。
            GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shape.SetActive(false);
            shape.transform.SetParent(transform, false);
            shape.transform.localScale = Vector3.one * 0.13f;
            Collider collider = shape.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            template = shape.AddComponent<Bullet>();
            ResetExperiment();
        }

        private void OnEnable()
        {
            gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        }

        private void OnDisable() => gcAlloc.Dispose();
        #endregion

        #region 公开 API
        /// <summary>切换实例复用方式，并从相同的起点重新计数。</summary>
        public void SwitchMode()
        {
            pooled = !pooled;
            ResetExperiment();
        }

        /// <summary>切换发射器，暂停期间已发射的小球继续运行到寿命结束。</summary>
        public void ToggleEmission() => emitting = !emitting;
        #endregion

        #region 内部实现
        private Bullet CreateBullet()
        {
            created++;
            return Instantiate(template, transform);
        }

        private void ResetExperiment()
        {
            // 切换前销毁上一组全部克隆，包括已停用的库存，避免相互借用或混算。
            foreach (Transform child in transform)
                if (child != template.transform) Destroy(child.gameObject);
            active.Clear();
            created = emitted = 0;
            credit = 0;
            gcStart = GC.CollectionCount(0);
            nextSample = 0f;
            pool = pooled ? new ObjectPool<Bullet>(Capacity, Capacity, CreateBullet,
                b => b.OnGet(), b => b.OnRelease(), b => Destroy(b.gameObject)) : null;
        }

        #endregion

        private void Update()
        {
            float delta = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Bullet bullet = active[i];
                if (!bullet.Advance(delta)) continue;
                if (pooled) pool.Release(bullet);
                else Destroy(bullet.gameObject);
                // 活跃列表不要求顺序，用末项填洞，避免成批到期时反复移动数组。
                int last = active.Count - 1;
                active[i] = active[last];
                active.RemoveAt(last);
            }
            if (emitting) credit += Rate * delta;
            while (credit >= 1f)
            {
                credit -= 1f;
                Bullet bullet = pooled ? pool.Get() : CreateBullet();
                if (!pooled) bullet.OnGet();
                bullet.Aim(++emitted * 0.14f);
                active.Add(bullet);
            }
            if (Time.unscaledTime >= nextSample) UpdatePanel();
        }

        #region 调试与自检
        private void UpdatePanel()
        {
            // 限制文本刷新频率，避免每次布局和重绘都分配字符串，干扰 GC 对照。
            nextSample = Time.unscaledTime + 0.25f;
            modeText = $"模式：{(pooled ? "池化" : "直接创建销毁")}    帧率：{1f / Mathf.Max(Time.smoothDeltaTime, 0.001f):F0}";
            countText = $"库存：{pool?.IdleCount ?? 0}    活跃：{active.Count}    实例化：{created}";
            string allocation = gcAlloc.Valid ? gcAlloc.LastValue.ToString() + " B" : "采样不可用";
            memoryText = $"GC 次数：{GC.CollectionCount(0) - gcStart}    上一帧分配：{allocation}";
        }

        private void OnGUI()
        {
            Event key = Event.current;
            if (key.type == EventType.KeyDown && key.keyCode == KeyCode.Alpha1)
            {
                ToggleEmission();
                key.Use();
            }
            else if (key.type == EventType.KeyDown && key.keyCode == KeyCode.Alpha2)
            {
                SwitchMode();
                key.Use();
            }
            GUILayout.BeginArea(new Rect(12, 12, 355, 220), GUI.skin.box);
            GUILayout.Label("01 对象池  |  每秒发射 200 个小球");
            GUILayout.Label(modeText ?? string.Empty);
            GUILayout.Label(countText ?? string.Empty);
            GUILayout.Label(memoryText ?? string.Empty);
            if (GUILayout.Button(emitting ? "1  暂停发射" : "1  恢复发射")) ToggleEmission();
            if (GUILayout.Button(pooled ? "2  切换到直接创建销毁" : "2  切换到池化")) SwitchMode();
            GUILayout.EndArea();
        }
        #endregion
    }
}
