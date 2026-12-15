namespace TechLab.EventBus
{
    /// <summary>记录一次已经结算的受伤结果，让各监听者读取同一份快照。</summary>
    public readonly struct PlayerDamaged
    {
        /// <summary>本次实际扣除的生命值。</summary>
        public int Damage { get; }

        /// <summary>结算后的生命值。</summary>
        public int RemainingHealth { get; }

        /// <summary>保存发布方计算的伤害与剩余生命值。</summary>
        /// <param name="damage">实际扣血量。</param>
        /// <param name="remainingHealth">结算后的生命值。</param>
        public PlayerDamaged(int damage, int remainingHealth)
        {
            Damage = damage;
            RemainingHealth = remainingHealth;
        }
    }
}
