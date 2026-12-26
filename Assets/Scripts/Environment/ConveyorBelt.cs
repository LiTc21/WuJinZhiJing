using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 传送带：同一个 bool 同时驱动动画方向（Animator 参数 Clockwise）与物理推力方向（SurfaceEffector2D.speed）。
    /// 挂在本体已有 Animator 和 SurfaceEffector2D 的传送带物体上。
    /// </summary>
    [RequireComponent(typeof(Animator), typeof(SurfaceEffector2D))]
    public class ConveyorBelt : MonoBehaviour
    {
        [Tooltip("勾选 = Clockwise（动画向右、推力 +Speed）；不勾 = CounterClockwise（动画向左、推力 -Speed）")]
        public bool clockwise = true;

        [Tooltip("传送带速度的大小（世界单位/秒）。正负方向由 clockwise 决定。")]
        public float beltSpeed = 2f;

        [Tooltip("传送带是否正在运行。默认关闭；可由拉杆的 UnityEvent 调用 ToggleRunning / TurnOn / TurnOff 切换。")]
        public bool running = false;

        static readonly int ClockwiseId = Animator.StringToHash("Clockwise");

        Animator animator;
        SurfaceEffector2D effector;

        void Awake()
        {
            CacheComponents();
            ApplyState();
        }

        void OnValidate()
        {
            CacheComponents();
            ApplySpeed();
            if (Application.isPlaying && animator != null)
                ApplyAnimator();
        }

        /// <summary>当前是否在运行（只读，便于其他脚本判断）。</summary>
        public bool IsRunning { get { return running; } }

        /// <summary>切换开 / 关（无参，可直接绑定到 UnityEvent）。</summary>
        public void ToggleRunning() { SetRunning(!running); }

        /// <summary>打开传送带，按 clockwise 决定的方向运行。</summary>
        public void TurnOn() { SetRunning(true); }

        /// <summary>关闭传送带：推力归零并暂停动画。</summary>
        public void TurnOff() { SetRunning(false); }

        /// <summary>直接设置开 / 关（带一个 bool 参数，也可从 UnityEvent 的勾选框传入）。</summary>
        public void SetRunning(bool on)
        {
            running = on;
            CacheComponents();
            ApplyState();
        }

        void CacheComponents()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (effector == null) effector = GetComponent<SurfaceEffector2D>();
        }

        void ApplyState()
        {
            ApplySpeed();
            ApplyAnimator();
        }

        void ApplySpeed()
        {
            if (effector == null) return;
            float speed = Mathf.Abs(beltSpeed);
            effector.speed = running ? (clockwise ? speed : -speed) : 0f;
            // 关闭时彻底禁用 SurfaceEffector2D，避免 Speed=0 仍把接触物体往 0 速度拉（表现为很大阻力）。
            effector.enabled = running;
        }

        void ApplyAnimator()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            if (!HasParameter(animator, ClockwiseId)) return;
            animator.SetBool(ClockwiseId, clockwise);
            animator.speed = running ? 1f : 0f;
        }

        static bool HasParameter(Animator anim, int id)
        {
            AnimatorControllerParameter[] ps = anim.parameters;
            if (ps == null) return false;
            for (int i = 0; i < ps.Length; i++)
                if (ps[i].nameHash == id) return true;
            return false;
        }
    }
}
