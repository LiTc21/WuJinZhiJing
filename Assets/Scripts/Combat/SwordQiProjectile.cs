using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 剑气弹体：由 PlayerController 在 RemoteAttack 起手时生成，朝角色朝向直线飞出。
    /// 贴图按飞行距离切换（越远越"散"），到 maxDistance 自动销毁。
    /// 生成方式：SwordQiProjectile.Spawn(origin, direction)，不需要预制体、不污染场景。
    /// </summary>
    public class SwordQiProjectile : MonoBehaviour
    {
        /// <summary>Resources 下剑气贴图所在目录（按文件名排序：swordQi_01 → 04）。</summary>
        public const string ResourceFolder = "Projectiles/SwordQi";

        [Header("贴图（留空自动从 Resources/" + ResourceFolder + " 加载）")]
        public Sprite[] frames;

        [Header("距离分段")]
        [Tooltip("每一段贴图持续飞行的距离（世界单位）。4 段 × 1.6 = 默认 6.4 单位后消失。")]
        public float stageDistance = 1.6f;

        [Header("飞行")]
        public float speed = 15f;
        public float maxDistance = 6.4f;
        [Tooltip("1 = 向右，-1 = 向左")]
        public int direction = 1;

        [Header("伤害")]
        public int damage = 1;
        [Tooltip("命中敌人的检测半径（世界单位）")]
        public float hitRadius = 0.3f;
        public float knockback = 3f;
        [Tooltip("发射者：命中检测时会跳过它的碰撞体和子物体")]
        public GameObject owner;

        [Header("表现")]
        public float startScale = 1f;
        public float endScale = 1.8f;
        [Range(0f, 1f)] public float fadeStart = 0.85f;
        public int sortingOrder = 30;

        SpriteRenderer sr;
        float travelled;
        bool ready;

        static Sprite[] cachedFrames;

        /// <summary>从 Resources 读出并按名字排序的剑气帧，全局只读一次。</summary>
        public static Sprite[] LoadFrames()
        {
            if (cachedFrames != null && cachedFrames.Length > 0) return cachedFrames;

            Sprite[] all = Resources.LoadAll<Sprite>(ResourceFolder);
            if (all == null || all.Length == 0)
            {
                Debug.LogWarning("[SwordQi] 没读到 Resources/" + ResourceFolder + " 下的贴图。");
                return null;
            }
            System.Array.Sort(all, delegate (Sprite a, Sprite b) { return string.CompareOrdinal(a.name, b.name); });
            cachedFrames = all;
            return cachedFrames;
        }

        /// <summary>在场景里生成一发剑气。origin 用角色的手部位置，direction 用朝向（±1）。</summary>
        public static SwordQiProjectile Spawn(Vector3 origin, int direction)
        {
            return Spawn(origin, direction, null, 1);
        }

        public static SwordQiProjectile Spawn(Vector3 origin, int direction, GameObject source, int damage)
        {
            Sprite[] sprites = LoadFrames();
            if (sprites == null || sprites.Length == 0) return null;

            GameObject go = new GameObject("SwordQi");
            go.transform.position = origin;

            SwordQiProjectile p = go.AddComponent<SwordQiProjectile>();
            p.direction = direction >= 0 ? 1 : -1;
            p.frames = sprites;
            p.owner = source;
            p.damage = Mathf.Max(1, damage);
            p.Setup();
            return p;
        }

        void Setup()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

            if (frames == null || frames.Length == 0) frames = LoadFrames();
            if (frames == null || frames.Length == 0) { Destroy(gameObject); return; }

            sr.sprite = frames[0];
            sr.sortingOrder = sortingOrder;
            sr.flipX = direction < 0;
            transform.localScale = Vector3.one * startScale;
            travelled = 0f;
            ready = true;
        }

        void Update()
        {
            // 手动把组件拖进场景时也能自己初始化
            if (!ready) { Setup(); if (!ready) return; }

            float step = speed * Time.deltaTime;
            travelled += step;

            // 直线飞行
            Vector3 pos = transform.position;
            pos.x += step * direction;
            transform.position = pos;

            // 命中敌人：造成伤害并消失
            if (TryHitTarget())
            {
                Destroy(gameObject);
                return;
            }

            // 按飞行距离切帧：近处 01，越远越散
            int index = frames.Length > 1
                ? Mathf.Clamp(Mathf.FloorToInt(travelled / Mathf.Max(0.01f, stageDistance)), 0, frames.Length - 1)
                : 0;
            if (sr.sprite != frames[index]) sr.sprite = frames[index];

            // 越远越大、越淡
            float t = Mathf.Clamp01(travelled / Mathf.Max(0.01f, maxDistance));
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);

            Color color = sr.color;
            float fade = fadeStart < 1f ? Mathf.Clamp01((t - fadeStart) / (1f - fadeStart)) : 0f;
            color.a = 1f - fade;
            sr.color = color;

            if (travelled >= maxDistance) Destroy(gameObject);
        }

        bool TryHitTarget()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, hitRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.isTrigger) continue;
                if (owner != null && (col.gameObject == owner || col.transform.IsChildOf(owner.transform))) continue;

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                if (owner != null)
                {
                    IDamageable ownerDamageable = owner.GetComponent<IDamageable>();
                    if (ownerDamageable != null && ReferenceEquals(target, ownerDamageable)) continue;
                }

                target.TakeDamage(damage, transform.position, knockback);
                return true;
            }
            return false;
        }
    }
}
