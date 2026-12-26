using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 挂在每根锁链的独立节点上（方案 B，不用攀爬动画）。
    /// 本物体需要两个 Collider2D：
    ///   - platformCollider：非 Trigger，只包住 chain_01 顶部那 4 像素的横梁；
    ///   - climbTrigger：Is Trigger，覆盖链身并向上盖过平台一点（用来检测站在顶部平台的玩家）。
    /// 操作：靠近锁链按空格吸附；W/S 或上下方向键攀爬；
    ///       爬到顶部自动站上平台；站在顶部按 S + 空格掉下去并自动吸附；
    ///       吸附中按空格取消吸附。
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)] // 在 PlayerController.Update 之后运行，避免脱离那一帧被跳跃输入重新灌入缓冲
    public class ChainClimbZone : MonoBehaviour
    {
        [Header("碰撞体（留空会自动在本物体上找）")]
        public Collider2D platformCollider;   // 非 Trigger：顶部平台碰撞
        public Collider2D climbTrigger;       // Is Trigger：攀爬触发区

        [Header("攀爬")]
        public float climbSpeed = 3f;
        public KeyCode attachKey = KeyCode.Space;
        public float topSnapOffset = 0.05f;

        PlayerController playerInRange;
        PlayerController climbingPlayer;
        Rigidbody2D climbBody;
        Collider2D playerCollider;

        bool attached;
        float savedGravityScale = 1f;
        float chainX;
        float topY;
        float bottomY;
        bool geometryValid;

        void Awake()
        {
            AutoFindColliders();
            MeasureChain();
        }

        void Reset()
        {
            AutoFindColliders();
        }

        void AutoFindColliders()
        {
            if (platformCollider != null && climbTrigger != null) return;

            Collider2D[] cols = GetComponents<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i].isTrigger)
                {
                    if (climbTrigger == null) climbTrigger = cols[i];
                }
                else
                {
                    if (platformCollider == null) platformCollider = cols[i];
                }
            }
        }

        void MeasureChain()
        {
            geometryValid = platformCollider != null && climbTrigger != null;
            if (!geometryValid)
            {
                Debug.LogWarning("[Chain] " + name + " 缺少平台 Collider 或 Trigger Collider。", this);
                return;
            }

            chainX = platformCollider.bounds.center.x;
            topY = platformCollider.bounds.max.y;
            bottomY = climbTrigger.bounds.min.y;
            if (bottomY > topY) bottomY = topY;
        }

        // ---------------- 玩家进入/离开触发区 ----------------

        void OnTriggerEnter2D(Collider2D other)
        {
            TryRememberPlayer(other);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (attached) return;
            TryRememberPlayer(other);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            PlayerController pc = FindPlayer(other);
            if (pc != null && pc == playerInRange) playerInRange = null;
        }

        void TryRememberPlayer(Collider2D other)
        {
            if (attached) return;
            PlayerController pc = FindPlayer(other);
            if (pc != null && pc.enabled) playerInRange = pc;
        }

        static PlayerController FindPlayer(Collider2D other)
        {
            if (other == null) return null;
            PlayerController pc = other.GetComponent<PlayerController>();
            if (pc == null) pc = other.GetComponentInParent<PlayerController>();
            return pc;
        }

        // ---------------- 输入 ----------------

        void Update()
        {
            if (attached)
            {
                if (Input.GetKeyDown(attachKey)) Detach();
                return;
            }

            if (!geometryValid) return;

            PlayerController pc = playerInRange;
            if (pc == null || !pc.enabled) return;

            if (!Input.GetKeyDown(attachKey)) return;

            float playerY = pc.transform.position.y;
            bool standingOnTop = pc.Grounded
                              && playerY >= topY - 0.25f
                              && playerY <= topY + 0.25f;

            if (standingOnTop)
            {
                // 只有 S/下 + Space 才从顶部下去；单独按 Space 交给 PlayerController 正常起跳
                bool downHeld = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
                if (!downHeld) return;
                Attach(pc, topY - topSnapOffset);
                return;
            }

            // 人在平台上方（空中越过）时不吸附，避免从上面被拉下来；平台下方/旁边按空格才吸附
            if (playerY > topY + 0.05f) return;

            Attach(pc, playerY);
        }

        void Attach(PlayerController pc, float snapY)
        {
            Rigidbody2D body = pc.GetComponent<Rigidbody2D>();
            Collider2D col = pc.GetComponent<Collider2D>();
            if (body == null)
            {
                Debug.LogWarning("[Chain] " + pc.name + " 没有 Rigidbody2D，无法吸附锁链。", this);
                return;
            }

            attached = true;
            climbingPlayer = pc;
            playerInRange = null;
            climbBody = body;
            playerCollider = col;
            savedGravityScale = body.gravityScale;

            // 吸附/攀爬期间关重力、清速度
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;

            // 只忽略这一根锁链自己的平台 Collider，不碰整张 Tilemap 的 Composite
            if (playerCollider != null && platformCollider != null)
                Physics2D.IgnoreCollision(playerCollider, platformCollider, true);

            // 清输入缓冲，防止脱离时自动弹跳
            pc.ClearMotionState();
            pc.enabled = false; // 由本脚本接管移动

            float y = Mathf.Clamp(snapY, bottomY, topY);
            Vector3 pos = new Vector3(chainX, y, pc.transform.position.z);
            body.position = pos;
            body.transform.position = pos;
        }

        // ---------------- 攀爬移动 ----------------

        void FixedUpdate()
        {
            if (!attached || climbBody == null || climbingPlayer == null) return;

            float dir = 0f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dir += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dir -= 1f;

            climbBody.velocity = Vector2.zero;

            float y = climbBody.position.y;
            if (dir != 0f)
            {
                y += dir * climbSpeed * Time.fixedDeltaTime;

                // 爬到顶部平台：自动站上去
                if (dir > 0f && y >= topY)
                {
                    DismountOnTop();
                    return;
                }

                // 最低只能到触发区底边，挂在最下面
                y = Mathf.Max(y, bottomY);
            }
            else
            {
                y = Mathf.Clamp(y, bottomY, topY);
            }

            Vector3 pos = new Vector3(chainX, y, climbingPlayer.transform.position.z);
            climbBody.position = pos;
            climbBody.transform.position = pos;
        }

        // ---------------- 脱离 ----------------

        /// <summary>链上按 Space：取消吸附，恢复重力和玩家控制，人会自然下落。</summary>
        void Detach()
        {
            if (!attached) return;

            PlayerController pc = climbingPlayer;
            float y = climbBody != null ? climbBody.position.y : transform.position.y;
            float z = pc != null ? pc.transform.position.z : transform.position.z;
            Vector3 pos = new Vector3(chainX, y, z);

            attached = false;
            ReleaseCommon();
            climbingPlayer = null;

            if (pc != null)
            {
                pc.ClearMotionState();
                pc.Respawn(pos);
                pc.enabled = true;
            }
        }

        /// <summary>爬到顶部：把角色放到平台上，不再吸附。</summary>
        void DismountOnTop()
        {
            PlayerController pc = climbingPlayer;
            float z = pc != null ? pc.transform.position.z : transform.position.z;
            Vector3 pos = new Vector3(chainX, topY + 0.01f, z);

            attached = false;
            ReleaseCommon();
            climbingPlayer = null;

            if (pc != null)
            {
                pc.ClearMotionState();
                pc.Respawn(pos);
                pc.enabled = true;
            }
        }

        void ReleaseCommon()
        {
            if (climbBody != null)
            {
                climbBody.velocity = Vector2.zero;
                climbBody.gravityScale = savedGravityScale;
            }

            if (playerCollider != null && platformCollider != null)
                Physics2D.IgnoreCollision(playerCollider, platformCollider, false);

            climbBody = null;
            playerCollider = null;
        }

        void OnDisable()
        {
            if (attached) Detach();
        }

        void OnDrawGizmosSelected()
        {
            Collider2D[] cols = GetComponents<Collider2D>();
            Gizmos.matrix = transform.localToWorldMatrix;
            for (int i = 0; i < cols.Length; i++)
            {
                BoxCollider2D box = cols[i] as BoxCollider2D;
                if (box == null) continue;
                Gizmos.color = box.isTrigger
                    ? new Color(1f, 0.85f, 0.2f, 0.7f)
                    : new Color(0.2f, 1f, 0.4f, 0.9f);
                Gizmos.DrawWireCube(box.offset, box.size);
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
