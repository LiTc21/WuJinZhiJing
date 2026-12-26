using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 可受伤对象的统一接口：玩家、敌人、以后的箱子/Boss 都实现它。
    /// 子弹和近战攻击只认这个接口，不用关心打到的是谁。
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        /// <summary>扣血。sourcePosition 用来决定击退方向（远离伤害来源）。</summary>
        void TakeDamage(int amount, Vector2 sourcePosition, float knockback = 0f);
    }
}
