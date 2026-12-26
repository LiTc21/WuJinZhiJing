using System.Collections.Generic;
using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 横版横滚动角色控制：只负责输入、重力、跳跃和给 Animator 传参数。
    /// 动画的播放、过渡、时机全部交给 Unity Animator Controller。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Animator))]
    public class PlayerController : MonoBehaviour, IDamageable
    {
        [Header("Move")]
        public float moveSpeed = 6f;
        public float acceleration = 80f;
        public float deceleration = 70f;

        [Header("Jump")]
        public float gravityScale = 4.5f;
        public float jumpVelocity = 13f;
        public float coyoteTime = 0.10f;
        public float jumpBufferTime = 0.12f;
        public float fallGravityMultiplier = 2.4f;
        public float lowJumpGravityMultiplier = 1.8f;
        public float maxFallSpeed = 22f;

        [Header("Attack")]
        public float attackLockTime = 0.28f;

        [Header("Health (生命值)")]
        public int maxHealth = 5;
        public float invincibleTime = 1.0f;
        public float hurtKnockback = 4f;

        [Header("Melee (近战伤害)")]
        public int meleeDamage = 1;
        public float meleeRange = 0.9f;
        public float meleeRadius = 0.65f;
        public float meleeOffsetY = 0.5f;

        [Header("Sword Qi (远程剑气)")]
        [Tooltip("开：RemoteAttack 播到最后一帧时自动射出剑气")]
        public bool spawnSwordQi = true;
        [Tooltip("从 RemoteAttack 的哪个时间点（0-1 归一化）放剑气。0.8 = 最后一帧；改成 0 就是起手帧")]
        [Range(0f, 1f)] public float swordQiFireNormalized = 0.8f;
        [Tooltip("相对于角色脚底的手部发射点偏移")]
        public float swordQiOffsetX = 0.5f;
        public float swordQiOffsetY = 0.55f;
        public int swordQiDamage = 1;

        [Header("Spring (弹簧)")]
        [Tooltip("被弹簧弹出去之后，多久之内不接管水平移动（不然横向弹射会被走路速度立刻盖掉）")]
        public float launchControlLock = 0.25f;

        Rigidbody2D body;
        Animator animator;

        readonly HashSet<Collider2D> groundColliders = new HashSet<Collider2D>();

        float inputX;
        float coyoteCounter;
        float bufferCounter;
        float attackLock;
        float launchLock;
        float swordQiTimer = -1f;
        bool swordQiSawRemote;
        bool jumpHeld;
        bool grounded;
        bool facingRight = true;
        int currentHealth;
        float invincibleTimer;
        Vector3 startPosition;
        SpriteRenderer[] spriteRenderers;
        Color[] spriteBaseColors;

        public bool Grounded { get { return grounded; } }
        public Vector2 Velocity { get { return body != null ? body.velocity : Vector2.zero; } }
        public bool IsAttacking { get { return attackLock > 0f; } }
        public bool FacingRight { get { return facingRight; } }
        public int Health { get { return currentHealth; } }
        public int MaxHealth { get { return maxHealth; } }
        public bool IsAlive { get { return currentHealth > 0; } }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();

            body.gravityScale = gravityScale;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        void Start()
        {
            currentHealth = maxHealth;
            startPosition = transform.position;
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
            spriteBaseColors = new Color[spriteRenderers.Length];
            for (int i = 0; i < spriteRenderers.Length; i++)
                spriteBaseColors[i] = spriteRenderers[i].color;
        }

        void Update()
        {
            TickInvincibility();

            inputX = Input.GetAxisRaw("Horizontal");

            bool jumpDown = Input.GetKeyDown(KeyCode.Space)
                         || Input.GetKeyDown(KeyCode.W)
                         || Input.GetKeyDown(KeyCode.UpArrow);
            jumpHeld = Input.GetKey(KeyCode.Space)
                    || Input.GetKey(KeyCode.W)
                    || Input.GetKey(KeyCode.UpArrow);

            if (jumpDown) bufferCounter = jumpBufferTime;

            if (attackLock <= 0f)
            {
                // 近战攻击：鼠标左键（或 J / Z）
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Z))
                {
                    attackLock = attackLockTime;
                    animator.SetTrigger("Attack");
                    MeleeStrike();
                }
                // 远程攻击：鼠标右键（或 K / X）
                else if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.X))
                {
                    attackLock = attackLockTime;
                    animator.SetTrigger("RemoteAttack");
                    swordQiTimer = 0f;      // 开始等 RemoteAttack 播到最后一帧
                    swordQiSawRemote = false;
                }
            }

            if (attackLock > 0f) attackLock -= Time.deltaTime;

            if (inputX > 0.01f) SetFacing(true);
            else if (inputX < -0.01f) SetFacing(false);

            // 交给 Animator Controller 的参数
            float surfaceVx = grounded ? GetGroundSurfaceVelocity().x : 0f;
            animator.SetFloat("Speed", Mathf.Abs(body.velocity.x - surfaceVx));
            animator.SetBool("Grounded", grounded);
            animator.SetFloat("VerticalSpeed", body.velocity.y);

            // 剑气在 RemoteAttack 的最后一帧才射出（normalizedTime 到 swordQiFireNormalized）
            if (swordQiTimer >= 0f)
            {
                swordQiTimer += Time.deltaTime;

                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                bool inRemoteAttack = state.IsName("RemoteAttack");

                if (inRemoteAttack)
                {
                    swordQiSawRemote = true;
                    if (state.normalizedTime >= swordQiFireNormalized)
                    {
                        FireSwordQi();
                        swordQiTimer = -1f;
                    }
                }
                else if (swordQiSawRemote)
                {
                    // 已经切出 RemoteAttack 却还没放（掉帧错过了窗口）：补放，保证一定射出
                    FireSwordQi();
                    swordQiTimer = -1f;
                }
                else if (swordQiTimer > 0.3f)
                {
                    // 状态压根没切进来（被别的 trigger 打断）：放弃这一发
                    swordQiTimer = -1f;
                }
            }
        }

        /// <summary>放一发剑气。也可以挂到 RemoteAttack 动画的 Animation Event 上手动调用。</summary>
        public void FireSwordQi()
        {
            if (!spawnSwordQi) return;

            int dir = facingRight ? 1 : -1;
            Vector3 origin = transform.position + new Vector3(dir * swordQiOffsetX, swordQiOffsetY, 0f);
            SwordQiProjectile.Spawn(origin, dir, gameObject, swordQiDamage);
        }

        /// <summary>让角色面朝某个世界坐标（拉杆在右边就朝右）。</summary>
        public void FaceTowards(Vector3 worldPosition)
        {
            SetFacing(worldPosition.x >= transform.position.x);
        }

        /// <summary>
        /// 让角色播一次近战攻击（拉杆之类的互动用）。
        /// 不扣血、不移动，只是把 Animator 的 Attack trigger 打出去。
        /// </summary>
        public void PlayAttack()
        {
            if (animator == null) return;

            attackLock = attackLockTime;
            animator.SetTrigger("Attack");
        }

        /// <summary>
        /// 被弹簧弹出去：速度直接设成 direction * speed，并短暂交出水平控制权，
        /// 否则横向弹射会在一两帧内被走路速度盖掉。
        /// </summary>
        public void Launch(Vector2 direction, float speed)
        {
            if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;
            direction = direction.normalized;

            body.velocity = direction * speed;
            bufferCounter = 0f;
            coyoteCounter = 0f;
            launchLock = launchControlLock;
            grounded = false;

            if (animator != null)
            {
                animator.SetBool("Grounded", false);
                animator.SetFloat("VerticalSpeed", body.velocity.y);
            }
        }

        void FixedUpdate()
        {
            grounded = groundColliders.Count > 0;

            // 脚下支撑面的水平速度：普通地面为 0，传送带为它的速度
            float groundVx = 0f;
            if (grounded && launchLock <= 0f)
                groundVx = GetGroundSurfaceVelocity().x;

            if (launchLock > 0f) launchLock -= Time.fixedDeltaTime;
            else if (grounded) coyoteCounter = coyoteTime;
            else coyoteCounter -= Time.fixedDeltaTime;

            bufferCounter -= Time.fixedDeltaTime;

            // 刚被弹簧弹出去的这段时间里不接管水平速度，让角色真的"飞"出去
            float vx = body.velocity.x;
            if (launchLock <= 0f)
            {
                // 输入按相对地面表面来算，这样传送带能自然带着角色走
                float targetRelative = inputX * moveSpeed;
                if (attackLock > 0f) targetRelative *= 0.2f;

                float relative = body.velocity.x - groundVx;
                float rate = Mathf.Abs(targetRelative) > 0.01f ? acceleration : deceleration;
                relative = Mathf.MoveTowards(relative, targetRelative, rate * Time.fixedDeltaTime);

                // 换回世界速度：传送带速度自然叠加
                vx = groundVx + relative;
            }

            // 起跳（带 coyote time + 输入缓冲）
            if (bufferCounter > 0f && coyoteCounter > 0f)
            {
                body.velocity = new Vector2(vx, jumpVelocity);
                bufferCounter = 0f;
                coyoteCounter = 0f;
                grounded = false;
                return;
            }

            // 下落更重、短按跳更矮，手感更"银河恶魔城"
            float gravity = Physics2D.gravity.y * body.gravityScale;
            float vy = body.velocity.y;

            if (vy < 0f) vy += gravity * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime;
            // 被弹簧弹出去的上升段不做"短按跳更矮"的处理，否则弹射高度会被吃掉一半
            else if (vy > 0f && !jumpHeld && launchLock <= 0f) vy += gravity * (lowJumpGravityMultiplier - 1f) * Time.fixedDeltaTime;

            vy = Mathf.Max(vy, -maxFallSpeed);
            body.velocity = new Vector2(vx, vy);
        }

        Vector2 GetGroundSurfaceVelocity()
        {
            foreach (Collider2D col in groundColliders)
            {
                if (col == null) continue;

                // 传送带：SurfaceEffector2D 的速度方向沿它自己的本地 X 轴
                SurfaceEffector2D effector = col.GetComponentInParent<SurfaceEffector2D>();
                if (effector != null)
                    return new Vector2(effector.transform.right.x, effector.transform.right.y) * effector.speed;

                // 为以后的移动平台预留（Kinematic 刚体的速度）
                Rigidbody2D platform = col.attachedRigidbody;
                if (platform != null && platform.bodyType == RigidbodyType2D.Kinematic)
                    return platform.velocity;
            }
            return Vector2.zero;
        }

        void OnCollisionEnter2D(Collision2D collision) { EvaluateGround(collision); }
        void OnCollisionStay2D(Collision2D collision) { EvaluateGround(collision); }
        void OnCollisionExit2D(Collision2D collision) { groundColliders.Remove(collision.collider); }

        void EvaluateGround(Collision2D collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.5f)
                {
                    groundColliders.Add(collision.collider);
                    return;
                }
            }
            groundColliders.Remove(collision.collider);
        }

        void SetFacing(bool right)
        {
            if (facingRight == right) return;
            facingRight = right;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (right ? 1f : -1f);
            transform.localScale = scale;
        }

        // ===================== 受伤 / 近战命中 =====================

        /// <summary>被敌人子弹或陷阱命中时调用（实现 IDamageable）。</summary>
        public void TakeDamage(int amount, Vector2 sourcePosition, float knockback = 0f)
        {
            if (amount <= 0 || !IsAlive || invincibleTimer > 0f) return;

            currentHealth = Mathf.Max(0, currentHealth - amount);
            invincibleTimer = invincibleTime;

            if (currentHealth > 0)
            {
                float dir = transform.position.x >= sourcePosition.x ? 1f : -1f;
                float force = knockback > 0f ? knockback : hurtKnockback;
                body.velocity = new Vector2(dir * force, body.velocity.y);
                return;
            }

            // 生命值归零：回到当前关卡的出生点（没有 SpawnPoint 就回初始位置）
            LevelSpawn spawn = LevelSpawn.FindReal();
            Vector3 respawnPos = spawn != null ? spawn.transform.position : startPosition;
            Respawn(respawnPos);
            ClearMotionState();
            currentHealth = maxHealth;
            invincibleTimer = invincibleTime;
            if (spawn != null) SetFacing(spawn.faceRight);
            Debug.Log("[Player] 生命值归零，已回到出生点复活。");
        }

        void TickInvincibility()
        {
            if (invincibleTimer <= 0f) return;

            invincibleTimer -= Time.deltaTime;
            float alpha = 1f;
            if (invincibleTimer > 0f)
                alpha = Mathf.PingPong(Time.time * 12f, 1f) > 0.5f ? 0.35f : 1f;

            if (spriteRenderers == null) return;
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] == null) continue;
                Color c = spriteBaseColors[i];
                c.a = alpha;
                spriteRenderers[i].color = c;
            }
        }

        /// <summary>近战挥砍时对前方圆形范围里的所有 IDamageable 造成一次伤害。</summary>
        void MeleeStrike()
        {
            int dir = facingRight ? 1 : -1;
            Vector2 center = (Vector2)transform.position + new Vector2(dir * meleeRange, meleeOffsetY);
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, meleeRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.isTrigger) continue;
                if (col.gameObject == gameObject || col.transform.IsChildOf(transform)) continue;

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, this) || !target.IsAlive) continue;
                target.TakeDamage(meleeDamage, transform.position, 4f);
            }
        }

        public void Respawn(Vector3 position)
        {
            body.velocity = Vector2.zero;
            groundColliders.Clear();
            body.position = position;      // 刚体位置也一起同步，避免插值把角色从远处拉过来
            transform.position = position;
        }

        /// <summary>
        /// 外部系统（锁链攀爬等）接管或归还控制权时调用：
        /// 清掉输入缓冲、土狼时间、攻击冷却和地面接触，避免松手后自动起跳。
        /// </summary>
        public void ClearMotionState()
        {
            bufferCounter = 0f;
            coyoteCounter = 0f;
            launchLock = 0f;
            attackLock = 0f;
            swordQiTimer = -1f;
            swordQiSawRemote = false;
            grounded = false;
            groundColliders.Clear();
            if (body != null) body.velocity = Vector2.zero;
        }
    }
}
