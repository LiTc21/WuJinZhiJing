using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 弹簧踏板：玩家踩到"顶部"时，沿弹簧自己的 transform.up 弹出去，并播放 Bounce 动画。
    /// 弹射方向不看世界坐标，只看这个物体的朝向 —— 所以把 Z 旋转改成任意角度，
    /// 弹簧就能横向、斜向、甚至倒挂在天花板上弹人。
    /// </summary>
    [DisallowMultipleComponent]
    public class SpringPad : MonoBehaviour
    {
        [Header("弹射")]
        [Tooltip("沿弹簧顶部（transform.up）弹出去的速度。15 大约能弹起 2.5 个身位")]
        public float launchSpeed = 15f;

        [Tooltip("两次弹射之间的最短间隔，防止一脚踩出好几次")]
        public float cooldown = 0.25f;

        [Header("动画")]
        [Tooltip("Animator 里的 Trigger 名字，要和 Spring.controller 里的参数一致")]
        public string bounceTrigger = "Bounce";

        Animator animator;
        float readyAt;

        /// <summary>最近一次是否已经弹过（给 HUD / 调试用）。</summary>
        public bool HasLaunched { get { return Time.time < readyAt; } }

        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            TryLaunch(other, true);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            // 站在弹簧上不动时不要每帧都弹：只有"正在往弹簧里掉"才重新触发
            TryLaunch(other, false);
        }

        void TryLaunch(Collider2D other, bool entering)
        {
            if (Time.time < readyAt) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            Vector2 up = transform.up;
            if (up.sqrMagnitude < 0.0001f) up = Vector2.up;
            up.Normalize();

            // 已经在往弹簧顶部的方向飞了，就别再补一脚
            if (!entering && Vector2.Dot(player.Velocity, up) > 0.01f) return;

            readyAt = Time.time + cooldown;
            player.Launch(up, launchSpeed);

            if (animator != null) animator.SetTrigger(bounceTrigger);
        }
    }
}
