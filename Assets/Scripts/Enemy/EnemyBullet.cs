using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 敌人发射的子弹：沿水平方向直线飞行，命中玩家扣血，撞墙/超时销毁。
    /// 不依赖 Layer 或 Collision Matrix：用 OverlapCircle 找 IDamageable，用 Linecast 找实体墙。
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyBullet : MonoBehaviour
    {
        [Header("Bullet")]
        public float speed = 8f;
        public int damage = 1;
        [Tooltip("最长存活时间（秒），到时间自动销毁。")]
        public float lifetime = 4f;
        [Tooltip("命中玩家/墙的检测半径（世界单位）。")]
        public float hitRadius = 0.18f;
        [Tooltip("1 = 向右飞，-1 = 向左飞")]
        public int direction = 1;

        Transform ownerRoot;
        float age;
        bool initialized;

        /// <summary>由 EnemyController 在生成时调用。</summary>
        public void Initialize(int dir, int dmg, float spd, Transform owner)
        {
            direction = dir >= 0 ? 1 : -1;
            damage = Mathf.Max(1, dmg);
            speed = spd;
            ownerRoot = owner;
            initialized = true;
        }

        void Update()
        {
            // 手动拖进场景的子弹也能自己飞
            initialized = true;

            float step = speed * Time.deltaTime;
            Vector3 oldPos = transform.position;
            Vector3 newPos = oldPos + Vector3.right * (direction * step);
            transform.position = newPos;
            age += Time.deltaTime;

            // 1) 命中可受伤目标
            Collider2D[] hits = Physics2D.OverlapCircleAll(newPos, hitRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.isTrigger) continue;
                if (IsUnderOrSelf(col.transform, transform)) continue;
                if (ownerRoot != null && IsUnderOrSelf(col.transform, ownerRoot)) continue;

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                if (target is EnemyController) continue; // 敌人子弹不误伤自己人

                target.TakeDamage(damage, oldPos, 0f);
                Destroy(gameObject);
                return;
            }

            // 2) 撞到实体墙/地面
            RaycastHit2D[] walls = Physics2D.LinecastAll(oldPos, newPos);
            for (int i = 0; i < walls.Length; i++)
            {
                Collider2D col = walls[i].collider;
                if (col == null || col.isTrigger) continue;
                if (IsUnderOrSelf(col.transform, transform)) continue;
                if (ownerRoot != null && IsUnderOrSelf(col.transform, ownerRoot)) continue;
                if (col.GetComponentInParent<IDamageable>() != null) continue; // 玩家/敌人交给上面的伤害判定
                Destroy(gameObject);
                return;
            }

            if (age >= lifetime) Destroy(gameObject);
        }

        static bool IsUnderOrSelf(Transform t, Transform root)
        {
            while (t != null)
            {
                if (t == root) return true;
                t = t.parent;
            }
            return false;
        }
    }
}
