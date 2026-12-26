using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 敌人 AI：巡逻 → 索敌 → 追击 → 远程攻击 → 受击 → 放弃追击回出生点。
    /// 全部状态写在一个类里，Inspector 可调参数，Scene 视图选中可看范围 Gizmos。
    /// 敌人默认面朝右；只需要 Rigidbody2D + Collider2D + 本脚本，
    /// bulletSprite 指向图集里的 bullet 切片即可发射子弹（也可以改用 bulletPrefab）。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class EnemyController : MonoBehaviour, IDamageable
    {
        public enum State
        {
            Patrol,   // 巡逻
            Chase,    // 追击
            Attack,   // 攻击（蓄力 → 发射子弹 → 收招）
            Hurt,     // 受击（短暂硬直 + 击退）
            Return,   // 放弃追击，走回出生点
            Dead      // 死亡
        }

        [Header("Patrol (巡逻)")]
        public float patrolSpeed = 1.5f;
        [Tooltip("以出生点为中心，左右各巡逻多远（世界单位）。遇到墙或悬崖会提前掉头。")]
        public float patrolRadius = 4f;
        [Tooltip("在巡逻边界/墙边掉头时停多久（秒）。")]
        public float patrolPauseTime = 0.6f;

        [Header("Detect (索敌)")]
        public float detectRange = 7f;
        public float detectVerticalRange = 2.5f;
        [Tooltip("丢失目标视线 / 被挡住追不到目标多久后放弃追击（秒）。")]
        public float loseSightTime = 1.2f;
        [Tooltip("离出生点的最大追击距离，超过就放弃追击。")]
        public float maxLeashDistance = 12f;

        [Header("Chase (追击)")]
        public float chaseSpeed = 3f;
        public float returnSpeed = 2f;

        [Header("Attack (远程攻击)")]
        public float attackRange = 5f;
        public float attackVerticalTolerance = 1.5f;
        [Tooltip("进入攻击状态到开火前的蓄力时间（秒）。")]
        public float attackWindup = 0.25f;
        [Tooltip("攻击动作总时长（秒），期间停止移动。")]
        public float attackDuration = 0.45f;
        [Tooltip("两次开火之间的间隔（秒，从上一次开火算起）。")]
        public float fireInterval = 1.5f;
        [Tooltip("可选：带 EnemyBullet 脚本的子弹预制体。留空则用 bulletSprite 运行时临时创建子弹。")]
        public EnemyBullet bulletPrefab;
        [Tooltip("子弹贴图：把图集里的 bullet 切片拖进来即可。")]
        public Sprite bulletSprite;
        [Tooltip("可选：发射点子物体。留空则用 transform + fireOffset 计算。")]
        public Transform firePoint;
        public Vector2 fireOffset = new Vector2(0.45f, 0.1f);
        public float bulletSpeed = 8f;
        public int bulletDamage = 1;
        [Tooltip("临时生成的子弹比敌人 SpriteRenderer 的 Order in Layer 高多少。")]
        public int bulletSortingOrderOffset = 1;

        [Header("Health & Hurt (受击)")]
        public int maxHealth = 3;
        [Tooltip("受击硬直时间（秒），期间不能移动/攻击。")]
        public float hurtDuration = 0.25f;
        [Tooltip("被近战命中时的水平击退速度；远程剑气命中时可在命中处传入自己的击退值。")]
        public float hurtKnockback = 4f;
        public float hurtFlashTime = 0.12f;
        public Color hurtFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        public bool destroyOnDeath = true;
        public float deathDelay = 0.15f;

        [Header("Physics")]
        public float moveAcceleration = 30f;
        public float gravityScale = 4.5f;

        Rigidbody2D body;
        Collider2D bodyCollider;
        SpriteRenderer spriteRenderer;
        Color baseColor = Color.white;
        Vector3 homePosition;
        int currentHealth;
        float stateTimer;
        float attackCooldown;
        float lostTimer;
        float stuckTimer;
        float flashTimer;
        float pauseTimer;
        bool facingRight = true;
        bool attackFired;
        bool missingBulletWarned;
        float desiredSpeed;
        State state = State.Patrol;
        PlayerController targetPlayer;

        public State CurrentState { get { return state; } }
        public int Health { get { return currentHealth; } }
        public int MaxHealth { get { return maxHealth; } }
        public bool IsAlive { get { return state != State.Dead && currentHealth > 0; } }
        public bool FacingRight { get { return facingRight; } }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;

            body.gravityScale = gravityScale;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        void Start()
        {
            homePosition = transform.position;
            currentHealth = maxHealth;
            state = State.Patrol;
            desiredSpeed = 0f;
            pauseTimer = 0f;

            // 默认朝右：把可能被手动翻成负数的 scale.x 也纠正回来
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x);
            transform.localScale = s;
            facingRight = true;
        }

        void Update()
        {
            // 受击闪色（以图集原始颜色为基准）
            if (spriteRenderer != null)
            {
                if (flashTimer > 0f) flashTimer -= Time.deltaTime;
                float t = hurtFlashTime > 0f ? Mathf.Clamp01(flashTimer / hurtFlashTime) : 0f;
                spriteRenderer.color = t > 0f ? Color.Lerp(baseColor, hurtFlashColor, t) : baseColor;
            }

            if (state == State.Dead) return;

            attackCooldown = Mathf.Max(0f, attackCooldown - Time.deltaTime);

            switch (state)
            {
                case State.Patrol: TickPatrol(Time.deltaTime); break;
                case State.Chase: TickChase(Time.deltaTime); break;
                case State.Attack: TickAttack(Time.deltaTime); break;
                case State.Hurt: TickHurt(Time.deltaTime); break;
                case State.Return: TickReturn(Time.deltaTime); break;
            }
        }

        void FixedUpdate()
        {
            if (body == null) return;
            if (state == State.Dead)
            {
                body.velocity = new Vector2(0f, body.velocity.y);
                return;
            }

            float dir = facingRight ? 1f : -1f;
            // 受击时不再主动移动，让物理把击退速度慢慢减到 0
            float targetVx = state == State.Hurt ? 0f : dir * desiredSpeed;
            float vx = Mathf.MoveTowards(body.velocity.x, targetVx, moveAcceleration * Time.fixedDeltaTime);
            body.velocity = new Vector2(vx, body.velocity.y);
        }

        // ===================== 状态逻辑 =====================

        void TickPatrol(float dt)
        {
            if (CanSeeTarget()) { EnterChase(); return; }

            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                desiredSpeed = 0f;
                return;
            }

            bool atPatrolLimit = facingRight
                ? transform.position.x >= homePosition.x + patrolRadius
                : transform.position.x <= homePosition.x - patrolRadius;

            if (atPatrolLimit || IsWallAhead() || !HasGroundAhead())
            {
                SetFacing(!facingRight);
                pauseTimer = patrolPauseTime;
                desiredSpeed = 0f;
                return;
            }

            desiredSpeed = patrolSpeed;
        }

        void TickChase(float dt)
        {
            PlayerController player = GetTarget();
            if (player == null || !player.IsAlive)
            {
                EnterReturn();
                return;
            }

            Vector3 playerPos = player.transform.position;
            float dx = playerPos.x - transform.position.x;
            float dy = playerPos.y - transform.position.y;
            float distance = Mathf.Abs(dx);

            // 追得太远离家 → 放弃追击
            if (Mathf.Abs(transform.position.x - homePosition.x) > maxLeashDistance)
            {
                EnterReturn();
                return;
            }

            bool visible = CanSeeTarget();
            if (visible)
            {
                lostTimer = 0f;
            }
            else
            {
                lostTimer += dt;
                if (lostTimer >= loseSightTime)
                {
                    EnterReturn();
                    return;
                }
            }

            SetFacing(dx >= 0f);

            bool canAttack = distance <= attackRange
                && Mathf.Abs(dy) <= attackVerticalTolerance
                && visible;
            if (canAttack)
            {
                desiredSpeed = 0f;
                if (attackCooldown <= 0f) EnterAttack();
                return;
            }

            // 前面是墙或悬崖：不过去，持续被挡住也算追不到
            if (IsWallAhead() || !HasGroundAhead())
            {
                desiredSpeed = 0f;
                stuckTimer += dt;
                if (stuckTimer >= loseSightTime) EnterReturn();
                return;
            }

            stuckTimer = 0f;
            desiredSpeed = chaseSpeed;
        }

        void EnterChase()
        {
            state = State.Chase;
            lostTimer = 0f;
            stuckTimer = 0f;
            pauseTimer = 0f;
            desiredSpeed = 0f;
        }

        void EnterAttack()
        {
            state = State.Attack;
            stateTimer = 0f;
            attackFired = false;
            desiredSpeed = 0f;
            PlayerController player = GetTarget();
            if (player != null) SetFacing(player.transform.position.x >= transform.position.x);
        }

        void TickAttack(float dt)
        {
            stateTimer += dt;
            desiredSpeed = 0f;

            PlayerController player = GetTarget();
            if (player != null) SetFacing(player.transform.position.x >= transform.position.x);

            if (!attackFired && stateTimer >= attackWindup)
            {
                attackFired = true;
                FireBullet();
                attackCooldown = fireInterval;
            }

            if (stateTimer >= attackDuration)
            {
                if (player != null && player.IsAlive && CanSeeTarget()) EnterChase();
                else EnterReturn();
            }
        }

        void TickHurt(float dt)
        {
            stateTimer += dt;
            desiredSpeed = 0f;
            if (stateTimer >= hurtDuration)
            {
                PlayerController player = GetTarget();
                if (player != null && player.IsAlive
                    && Mathf.Abs(player.transform.position.x - transform.position.x) <= detectRange * 1.5f)
                    EnterChase();
                else
                    EnterReturn();
            }
        }

        void EnterReturn()
        {
            state = State.Return;
            stateTimer = 0f;
            lostTimer = 0f;
            stuckTimer = 0f;
            pauseTimer = 0f;
            desiredSpeed = 0f;
        }

        void TickReturn(float dt)
        {
            float dx = homePosition.x - transform.position.x;
            if (Mathf.Abs(dx) <= 0.1f)
            {
                desiredSpeed = 0f;
                state = State.Patrol;
                pauseTimer = patrolPauseTime;
                SetFacing(true); // 回到巡逻后重新面朝右
                return;
            }

            stateTimer += dt;
            SetFacing(dx >= 0f);
            if (IsWallAhead() || !HasGroundAhead())
            {
                desiredSpeed = 0f;
                // 极端情况（被击退到隔离平台）走不回去：2 秒后就在原地重新巡逻
                if (stateTimer >= 2f)
                {
                    homePosition = transform.position;
                    state = State.Patrol;
                    pauseTimer = patrolPauseTime;
                }
                return;
            }

            desiredSpeed = returnSpeed;
        }

        // ===================== 索敌 / 视线 =====================

        PlayerController GetTarget()
        {
            if (targetPlayer == null) targetPlayer = FindObjectOfType<PlayerController>();
            return targetPlayer;
        }

        bool CanSeeTarget()
        {
            PlayerController player = GetTarget();
            if (player == null || !player.IsAlive) return false;

            Vector3 origin = transform.position;
            Vector3 targetPos = player.transform.position;
            if (Mathf.Abs(targetPos.x - origin.x) > detectRange) return false;
            if (Mathf.Abs(targetPos.y - origin.y) > detectVerticalRange) return false;

            return HasLineOfSight(origin, targetPos, player.transform);
        }

        bool HasLineOfSight(Vector3 from, Vector3 to, Transform ignoreRoot)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(from, to);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (IsUnderOrSelf(c.transform, transform)) continue;
                if (ignoreRoot != null && IsUnderOrSelf(c.transform, ignoreRoot)) continue;
                return false;
            }
            return true;
        }

        // ===================== 地面/墙检测 =====================

        bool HasGroundAhead()
        {
            if (bodyCollider == null) return true;
            Bounds b = bodyCollider.bounds;
            float dir = facingRight ? 1f : -1f;
            Vector2 origin = new Vector2(b.center.x + dir * (b.extents.x + 0.08f), b.min.y + 0.05f);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 0.5f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (IsUnderOrSelf(c.transform, transform)) continue;
                if (c.GetComponentInParent<PlayerController>() != null) continue;
                if (c.GetComponentInParent<EnemyController>() != null) continue;
                return true;
            }
            return false;
        }

        bool IsWallAhead()
        {
            if (bodyCollider == null) return false;
            Bounds b = bodyCollider.bounds;
            float dir = facingRight ? 1f : -1f;
            Vector2 origin = new Vector2(b.center.x, b.center.y);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, new Vector2(dir, 0f), b.extents.x + 0.12f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (IsUnderOrSelf(c.transform, transform)) continue;
                if (c.GetComponentInParent<PlayerController>() != null) continue;
                if (c.GetComponentInParent<EnemyController>() != null) continue;
                return true;
            }
            return false;
        }

        // ===================== 攻击 =====================

        void FireBullet()
        {
            int dir = facingRight ? 1 : -1;
            Vector3 spawnPos = firePoint != null
                ? firePoint.position
                : transform.position + new Vector3(dir * fireOffset.x, fireOffset.y, 0f);

            EnemyBullet bullet = null;

            if (bulletPrefab != null)
            {
                bullet = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
            }
            else if (bulletSprite != null)
            {
                GameObject go = new GameObject("EnemyBullet");
                // bullet 切片的 Pivot 在底边中点：把 Sprite 的视觉中心对齐到子弹原点
                Vector3 visualOffset = bulletSprite.bounds.center;
                go.transform.position = spawnPos - new Vector3(visualOffset.x, visualOffset.y, 0f);

                SpriteRenderer bsr = go.AddComponent<SpriteRenderer>();
                bsr.sprite = bulletSprite;
                if (spriteRenderer != null)
                {
                    bsr.sortingLayerID = spriteRenderer.sortingLayerID;
                    bsr.sortingOrder = spriteRenderer.sortingOrder + bulletSortingOrderOffset;
                }

                bullet = go.AddComponent<EnemyBullet>();
            }

            if (bullet == null)
            {
                if (!missingBulletWarned)
                {
                    missingBulletWarned = true;
                    Debug.LogWarning("[Enemy] 没有子弹可用：请在 Inspector 里设置 Bullet Sprite 或 Bullet Prefab。", this);
                }
                return;
            }

            bullet.Initialize(dir, bulletDamage, bulletSpeed, transform);
        }

        // ===================== 受击 / 死亡 =====================

        public void TakeDamage(int amount, Vector2 sourcePosition, float knockback = 0f)
        {
            if (state == State.Dead || amount <= 0) return;

            currentHealth = Mathf.Max(0, currentHealth - amount);
            flashTimer = hurtFlashTime;

            if (currentHealth <= 0)
            {
                Die();
                return;
            }

            // 受击打断当前动作，进入 Hurt 硬直
            state = State.Hurt;
            stateTimer = 0f;
            desiredSpeed = 0f;
            attackFired = false;
            lostTimer = 0f;
            stuckTimer = 0f;
            pauseTimer = 0f;

            float dir = transform.position.x >= sourcePosition.x ? 1f : -1f;
            float force = knockback > 0f ? knockback : hurtKnockback;
            body.velocity = new Vector2(dir * force, body.velocity.y);
            SetFacing(sourcePosition.x >= transform.position.x);
        }

        void Die()
        {
            state = State.Dead;
            desiredSpeed = 0f;
            if (body != null)
            {
                body.velocity = Vector2.zero;
                body.simulated = false;
            }
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (spriteRenderer != null) spriteRenderer.color = baseColor;

            if (destroyOnDeath) Destroy(gameObject, Mathf.Max(0f, deathDelay));
            else enabled = false;
        }

        // ===================== 工具 =====================

        void SetFacing(bool right)
        {
            if (facingRight == right) return;
            facingRight = right;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (right ? 1f : -1f);
            transform.localScale = scale;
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

        void OnDrawGizmosSelected()
        {
            Vector3 home = Application.isPlaying ? homePosition : transform.position;

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, detectRange);

            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, attackRange);

            Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.9f);
            Gizmos.DrawLine(home + Vector3.left * patrolRadius, home + Vector3.right * patrolRadius);
            Gizmos.DrawWireSphere(home + Vector3.right * patrolRadius, 0.12f);
            Gizmos.DrawWireSphere(home + Vector3.left * patrolRadius, 0.12f);
            Gizmos.DrawWireSphere(home, 0.1f);
        }
    }
}
