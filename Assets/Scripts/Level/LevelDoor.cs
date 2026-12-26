using System.Collections.Generic;
using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 关卡传送门：玩家进入触发区后按 F → 调 <see cref="LevelManager"/> 淡出并切到目标关卡，
    /// 进入下一关后由 LevelManager / LevelSpawn 把玩家放到该关的 SpawnPoint（LevelSpawn）上。
    ///
    /// 门的动画只有 Idle 循环，由 prefab 上的 Animator（portal_Controller）自己播放，
    /// 这个脚本不再控制任何动画状态。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public class LevelDoor : MonoBehaviour
    {
        [Header("目标关卡")]
        [Tooltip("-1 = 下一关；>= 0 = Build Settings 里的场景索引（从 0 开始）")]
        public int targetSceneIndex = -1;

        [Tooltip("targetSceneIndex < 0 且这里填了场景名时，优先按名字找；留空就按索引取下一关")]
        public string targetSceneName = string.Empty;

        [Header("交互")]
        public KeyCode interactKey = KeyCode.F;
        public string prompt = "F   进入下一关";
        [Min(0f)] public float cooldown = 0.5f;

        static readonly List<LevelDoor> registry = new List<LevelDoor>();

        bool playerInRange;
        float readyAt;

        public bool PlayerInRange { get { return playerInRange; } }

        /// <summary>HUD 用：附近有可以交互的门就返回提示，否则空串。</summary>
        public static string ActivePrompt
        {
            get
            {
                for (int i = 0; i < registry.Count; i++)
                {
                    LevelDoor d = registry[i];
                    if (d != null && d.playerInRange) return d.prompt;
                }
                return string.Empty;
            }
        }

        void OnEnable()
        {
            if (!registry.Contains(this)) registry.Add(this);
        }

        void OnDisable()
        {
            registry.Remove(this);
            playerInRange = false;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (FindPlayer(other) == null) return;
            playerInRange = true;
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (FindPlayer(other) == null) return;
            playerInRange = false;
        }

        void Update()
        {
            if (!playerInRange) return;
            if (Time.time < readyAt) return;

            LevelManager manager = LevelManager.Instance;
            if (manager == null || manager.IsTransitioning) return;
            if (!Input.GetKeyDown(interactKey)) return;

            readyAt = Time.time + cooldown;

            PlayerController player = FindPlayerInRange();
            if (player != null) player.FaceTowards(transform.position);

            Enter();
        }

        /// <summary>真正切关：支持索引 / 场景名 / 下一关。目标关的出生点由 LevelManager 负责。</summary>
        public void Enter()
        {
            LevelManager manager = LevelManager.Instance;
            if (manager == null)
            {
                Debug.LogWarning("[Door] 场景里没有 LevelManager，切关失败。");
                return;
            }

            if (targetSceneIndex >= 0)
            {
                manager.LoadLevel(targetSceneIndex);
                return;
            }

            if (!string.IsNullOrEmpty(targetSceneName))
            {
                manager.LoadLevel(targetSceneName);
                return;
            }

            manager.LoadNextLevel();
        }

        PlayerController FindPlayerInRange()
        {
            PlayerController[] players = Object.FindObjectsOfType<PlayerController>();
            if (players == null || players.Length == 0) return null;

            PlayerController best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] == null) continue;
                float d = Mathf.Abs(players[i].transform.position.x - transform.position.x);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = players[i];
                }
            }

            return best;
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
