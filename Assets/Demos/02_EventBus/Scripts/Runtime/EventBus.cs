using System;
using System.Collections.Generic;

namespace TechLab.EventBus
{
    /// <summary>接收一种结构体事件的只读引用。</summary>
    /// <typeparam name="T">事件的数据类型。</typeparam>
    /// <param name="message">发布方提供的事件数据。</param>
    public delegate void EventHandler<T>(in T message) where T : struct;

    /// <summary>在主线程按事件类型同步分发消息，同一实例的订阅按登记顺序执行。</summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, Delegate> listeners = new Dictionary<Type, Delegate>();

        /// <summary>登记一个回调；同一回调多次登记会收到多次通知。</summary>
        /// <typeparam name="T">要监听的结构体事件。</typeparam>
        /// <param name="handler">接收该事件的回调。</param>
        /// <exception cref="ArgumentNullException">回调为空。</exception>
        public void Subscribe<T>(EventHandler<T> handler) where T : struct
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            listeners.TryGetValue(typeof(T), out Delegate current);
            listeners[typeof(T)] = Delegate.Combine(current, handler);
        }

        /// <summary>取消最近一次匹配的登记；尚未登记时可安全调用。</summary>
        /// <typeparam name="T">要取消监听的事件类型。</typeparam>
        /// <param name="handler">订阅时使用的回调。</param>
        /// <exception cref="ArgumentNullException">回调为空。</exception>
        public void Unsubscribe<T>(EventHandler<T> handler) where T : struct
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!listeners.TryGetValue(typeof(T), out Delegate current)) return;
            Delegate remaining = Delegate.Remove(current, handler);
            if (remaining == null) listeners.Remove(typeof(T));
            else listeners[typeof(T)] = remaining;
        }

        /// <summary>同步通知发布开始时已登记的监听者。监听者抛出的异常原样传给发布方。</summary>
        /// <typeparam name="T">决定接收者集合的事件类型。</typeparam>
        /// <param name="message">本次分发共享的只读事件数据。</param>
        public void Publish<T>(in T message) where T : struct
        {
            // 委托不可变，分发中增删订阅仅影响后续发布；泛型委托避免把事件装箱成 object。
            if (listeners.TryGetValue(typeof(T), out Delegate current))
                ((EventHandler<T>)current)(in message);
        }
    }
}
