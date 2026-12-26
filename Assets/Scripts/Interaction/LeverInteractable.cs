using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PixelDemo
{
    /// <summary>
    /// 拉杆：玩家进入 trigger 范围后按 F —— 角色播一次近战攻击，
    /// 拉杆在"拉下 / 推回"之间切换（动画交给 Lever.controller）。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public class LeverInteractable : MonoBehaviour
    {
        [Header("Interaction")]
        public KeyCode interactKey = KeyCode.F;

        [Tooltip("HUD 上显示的提示文字")]
        public string prompt = "F   拉下拉杆";

        [Tooltip("两次触发之间的最小间隔，防止连点把动画打断")]
        public float cooldown = 0.4f;

        [Header("Animation")]
        public string pullTrigger = "Pull";
        public string returnTrigger = "Return";

        [Tooltip("true：再按一次推回原位；false：只能拉一次")]
        public bool toggle = true;

        [Header("Events")]
        [Tooltip("每次拉杆状态变化后调用（拉下、推回都会调用）。在 Inspector 里绑定 ConveyorBelt.ToggleRunning 即可一开一关。")]
        public UnityEvent onToggled = new UnityEvent();

        static readonly List<LeverInteractable> registry = new List<LeverInteractable>();

        Animator animator;
        PlayerController player;
        bool playerInRange;
        bool isPulled;
        float readyAt = -1f;

        public bool PlayerInRange { get { return playerInRange && player != null; } }
        public bool IsPulled { get { return isPulled; } }

        /// <summary>HUD 用：有玩家在范围内的拉杆提示；没有就返回空串。</summary>
        public static string ActivePrompt
        {
            get
            {
                for (int i = 0; i < registry.Count; i++)
                {
                    LeverInteractable lever = registry[i];
                    if (lever != null && lever.PlayerInRange) return lever.prompt;
                }
                return string.Empty;
            }
        }

        void Awake()
        {
            animator = GetComponent<Animator>();
            if (!registry.Contains(this)) registry.Add(this);
        }

        void OnDestroy()
        {
            registry.Remove(this);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController found = FindPlayer(other);
            if (found == null) return;

            player = found;
            playerInRange = true;
        }

        void OnTriggerExit2D(Collider2D other)
        {
            PlayerController found = FindPlayer(other);
            if (found == null || found != player) return;

            playerInRange = false;
        }

        void Update()
        {
            if (!PlayerInRange) return;
            if (!Input.GetKeyDown(interactKey)) return;
            if (Time.time < readyAt) return;

            Interact();
        }

        /// <summary>外部也能调（比如换成 UI 按钮触发）。</summary>
        public void Interact()
        {
            if (player == null) return;
            if (isPulled && !toggle) return;

            readyAt = Time.time + cooldown;

            // 角色转身朝着拉杆，并播一次近战攻击
            player.FaceTowards(transform.position);
            player.PlayAttack();

            if (animator != null)
            {
                animator.SetTrigger(isPulled ? returnTrigger : pullTrigger);
            }

            isPulled = !isPulled;
            if (onToggled != null) onToggled.Invoke();
        }

        static PlayerController FindPlayer(Collider2D other)
        {
            if (other == null) return null;

            PlayerController found = other.GetComponent<PlayerController>();
            if (found == null) found = other.GetComponentInParent<PlayerController>();
            return found;
        }
    }
}
