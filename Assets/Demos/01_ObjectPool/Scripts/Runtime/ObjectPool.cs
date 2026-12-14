using System;
using System.Collections.Generic;

namespace TechLab.ObjectPool
{
    /// <summary>在主线程复用引用类型实例。上限约束空闲库存，额外归还的实例交给清理回调。</summary>
    /// <typeparam name="T">由工厂创建并由调用方独占使用的实例类型。</typeparam>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> idle;
        private readonly HashSet<T> rented = new HashSet<T>();
        private readonly Func<T> create;
        private readonly Action<T> onGet;
        private readonly Action<T> onRelease;
        private readonly Action<T> discard;
        private readonly int capacity;

        /// <summary>获取可以立即借出的实例数。</summary>
        public int IdleCount => idle.Count;

        /// <summary>创建对象池，并提前建立指定数量的空闲实例。</summary>
        /// <param name="capacity">最多保留的空闲实例数。</param>
        /// <param name="prewarm">预先创建的实例数。</param>
        /// <param name="create">每次返回一个新的、已处于空闲状态的实例。</param>
        /// <param name="onGet">借出实例时调用。</param>
        /// <param name="onRelease">归还时重置实例状态。</param>
        /// <param name="discard">销毁超出库存上限的实例。</param>
        /// <exception cref="ArgumentOutOfRangeException">容量或预热数量越界。</exception>
        /// <exception cref="ArgumentNullException">未提供工厂或生命周期回调。</exception>
        public ObjectPool(int capacity, int prewarm, Func<T> create, Action<T> onGet,
            Action<T> onRelease, Action<T> discard)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (prewarm < 0 || prewarm > capacity) throw new ArgumentOutOfRangeException(nameof(prewarm));
            this.create = create ?? throw new ArgumentNullException(nameof(create));
            this.onGet = onGet ?? throw new ArgumentNullException(nameof(onGet));
            this.onRelease = onRelease ?? throw new ArgumentNullException(nameof(onRelease));
            this.discard = discard ?? throw new ArgumentNullException(nameof(discard));
            this.capacity = capacity;
            idle = new Stack<T>(capacity);
            for (int i = 0; i < prewarm; i++) idle.Push(create());
        }

        /// <summary>优先借出空闲实例，库存耗尽时创建实例。</summary>
        /// <returns>已执行借出回调的实例。</returns>
        public T Get()
        {
            T item = idle.Count > 0 ? idle.Pop() : create();
            rented.Add(item);
            onGet(item);
            return item;
        }

        /// <summary>归还实例。仅接受当前池尚未归还的借出对象。</summary>
        /// <param name="item">要归还的实例。</param>
        /// <exception cref="InvalidOperationException">实例来自其他池或已归还。</exception>
        public void Release(T item)
        {
            if (!rented.Remove(item)) throw new InvalidOperationException("只能归还本池已借出的实例。");
            onRelease(item);
            if (idle.Count < capacity) idle.Push(item);
            else discard(item);
        }
    }
}
