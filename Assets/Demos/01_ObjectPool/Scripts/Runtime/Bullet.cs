using UnityEngine;

namespace TechLab.ObjectPool
{
    /// <summary>约定实例在借出和归还时执行的状态切换。</summary>
    public interface IPoolable
    {
        /// <summary>恢复本轮展示所需的初始状态。</summary>
        void OnGet();
        /// <summary>清除本轮展示状态，将实例转为空闲。</summary>
        void OnRelease();
    }

    /// <summary>在 XY 平面沿半径移动的演示小球。寿命由调用方使用帧时间推进。</summary>
    public sealed class Bullet : MonoBehaviour, IPoolable
    {
        private float remaining;
        private Vector3 velocity;

        /// <inheritdoc/>
        public void OnGet()
        {
            remaining = 1.2f;
            transform.localPosition = Vector3.zero;
            gameObject.SetActive(true);
        }

        /// <summary>设置本次移动方向。</summary>
        /// <param name="angle">平面方向角，单位为弧度。</param>
        public void Aim(float angle)
        {
            velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 4f;
        }

        /// <summary>更新坐标并扣减剩余寿命。</summary>
        /// <param name="delta">本帧经历的秒数。</param>
        /// <returns>寿命耗尽时返回 true。</returns>
        public bool Advance(float delta)
        {
            transform.localPosition += velocity * delta;
            remaining -= delta;
            return remaining <= 0f;
        }

        /// <inheritdoc/>
        public void OnRelease()
        {
            velocity = Vector3.zero;
            gameObject.SetActive(false);
        }
    }
}
