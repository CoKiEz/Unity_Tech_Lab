using UnityEngine;

namespace TechLab.EventBus
{
    /// <summary>演示一次伤害事件如何驱动血量显示、提示音、成就计数和战斗记录。</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class EventBusDemo : MonoBehaviour
    {
        private const int MaxHealth = 100;
        private static EventBus bus = new EventBus();
        private static EventHandler<PlayerDamaged> retainedLog;
        private static int staleCalls;
        private bool attached;
        private bool demonstrateLeak;
        private int health = MaxHealth;
        private int displayedHealth = MaxHealth;
        private int hits;
        private int sounds;
        private string lastHit = "等待读取第一条受伤记录";
        private AudioSource speaker;
        private AudioClip tone;

        /// <summary>血量订阅者最近一次收到的剩余生命值。</summary>
        public int DisplayedHealth => displayedHealth;

        /// <summary>音效订阅者累计触发次数。</summary>
        public int CueCount => sounds;

        /// <summary>成就订阅者累计收到的命中次数。</summary>
        public int HitCount => hits;

        /// <summary>当前场景日志订阅者最近一次记录的内容。</summary>
        public string LastHit => lastHit;

        /// <summary>本次 Play 中离开场景后仍然执行的旧日志回调次数。</summary>
        public int StaleCalls => staleCalls;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            // 兼容禁用域重载的编辑器设置，每次进入 Play 都开启独立实验。
            bus = new EventBus();
            retainedLog = null;
            staleCalls = 0;
        }

        private void Awake()
        {
            speaker = GetComponent<AudioSource>();
            const int rate = 22050;
            var samples = new float[rate / 9];
            for (int i = 0; i < samples.Length; i++)
            {
                float envelope = 1f - (float)i / samples.Length;
                samples[i] = 0.18f * envelope * Mathf.Sin(2f * Mathf.PI * 330f * i / rate);
            }
            tone = AudioClip.Create("受伤提示", samples.Length, 1, rate, false);
            tone.SetData(samples, 0);
        }

        private void OnEnable()
        {
            // 同一个组件禁用后再次启用时先移除自己的旧登记，跨场景的旧实例仍留作对照。
            if (retainedLog == (EventHandler<PlayerDamaged>)RecordHit) RepairSubscription();
            attached = true;
            bus.Subscribe<PlayerDamaged>(UpdateHealth);
            bus.Subscribe<PlayerDamaged>(PlayCue);
            bus.Subscribe<PlayerDamaged>(CountHit);
            bus.Subscribe<PlayerDamaged>(RecordHit);
        }

        private void OnDisable()
        {
            attached = false;
            bus.Unsubscribe<PlayerDamaged>(UpdateHealth);
            bus.Unsubscribe<PlayerDamaged>(PlayCue);
            bus.Unsubscribe<PlayerDamaged>(CountHit);
            RepairSubscription();
            if (demonstrateLeak) retainedLog = RecordHit;
            else bus.Unsubscribe<PlayerDamaged>(RecordHit);
        }

        private void OnDestroy() => Destroy(tone);

        /// <summary>结算一次伤害并同步发布，生命耗尽后从满血开始新一轮。</summary>
        public void Hit()
        {
            if (health == 0) health = MaxHealth;
            int damage = Mathf.Min(15, health);
            health -= damage;
            bus.Publish(new PlayerDamaged(damage, health));
        }

        /// <summary>在离开场景时保留日志回调，以便观察旧订阅者接收下一场景的事件。</summary>
        public void ArmLeak() => demonstrateLeak = true;

        /// <summary>取消当前漏退订实验，并移除上一场景保留的日志委托。</summary>
        public void FixLeak()
        {
            demonstrateLeak = false;
            RepairSubscription();
        }

        private static void RepairSubscription()
        {
            // 最多保留一个旧回调供观察。正常离开或手动修复都会释放该引用。
            if (retainedLog == null) return;
            bus.Unsubscribe(retainedLog);
            retainedLog = null;
        }

        private void UpdateHealth(in PlayerDamaged message) => displayedHealth = message.RemainingHealth;
        private void CountHit(in PlayerDamaged message) => hits++;

        private void PlayCue(in PlayerDamaged message)
        {
            sounds++;
            speaker.PlayOneShot(tone);
        }

        private void RecordHit(in PlayerDamaged message)
        {
            // 旧对象的托管委托仍可执行。仅访问托管字段，避免触碰已经销毁的 Unity 对象。
            if (!attached) staleCalls++;
            else lastHit = $"受到 {message.Damage} 点伤害，剩余 {message.RemainingHealth} 点生命";
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space)) Hit();
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, Mathf.Min(Screen.width - 32, 510), Screen.height - 80), GUI.skin.box);
            GUILayout.Label("02  事件中心");
            GUILayout.Label($"生命   {displayedHealth} / {MaxHealth}");
            GUILayout.Label($"提示音触发   {sounds} 次");
            GUILayout.Label($"成就「承受三次伤害」   {Mathf.Min(3, hits)} / 3");
            GUILayout.Label("战斗记录   " + lastHit);
            if (GUILayout.Button("受伤（空格）")) Hit();
            GUILayout.Space(10);
            GUILayout.Label($"旧场景回调累计   {staleCalls} 次");
            GUILayout.Label(demonstrateLeak ? "离开时将保留日志回调。重新进入后触发受伤。" :
                retainedLog != null ? "旧日志仍在监听。触发受伤观察计数，再修复退订。" : "离开场景时自动退订");
            if (GUILayout.Button("演示漏退订")) ArmLeak();
            if (GUILayout.Button("修复退订")) FixLeak();
            GUILayout.EndArea();
        }
    }
}
