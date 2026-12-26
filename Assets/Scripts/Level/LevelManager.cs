using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PixelDemo
{
    /// <summary>
    /// 关卡管理器：第一次进 Play 时自动创建，并跨场景保留（DontDestroyOnLoad）。
    /// 负责三件事：黑幕淡入淡出、按 Build Settings 的场景索引切关、切关后把角色摆到新场景的 LevelSpawn 上。
    /// 黑幕直接用 OnGUI 铺满全屏，不依赖 Canvas / UGUI。
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("黑幕转场")]
        public Color fadeColor = Color.black;
        [Min(0f)] public float fadeOutDuration = 0.35f;
        [Min(0f)] public float fadeInDuration = 0.45f;

        [Header("调试")]
        public bool logTransitions = true;

        /// <summary>true = 正在黑幕/切场景，这期间应该忽略交互输入。</summary>
        public bool IsTransitioning { get; private set; }

        /// <summary>Build Settings 里一共放了多少个场景。</summary>
        public int LevelCount { get { return SceneManager.sceneCountInBuildSettings; } }

        /// <summary>当前关卡序号（从 1 开始，方便显示 "LEVEL 2 / 3"）。</summary>
        public int CurrentLevelNumber
        {
            get
            {
                int index = SceneManager.GetActiveScene().buildIndex;
                return index < 0 ? 0 : index + 1;
            }
        }

        public string CurrentLevelName { get { return SceneManager.GetActiveScene().name; } }

        float fadeAlpha;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AutoCreate()
        {
            if (Instance != null) return;

            GameObject go = new GameObject("LevelManager");
            go.AddComponent<LevelManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------------- 对外 API ----------------

        /// <summary>切到 Build Settings 里第 buildIndex 个场景（0 起）。</summary>
        public void LoadLevel(int buildIndex)
        {
            if (IsTransitioning) return;

            int count = SceneManager.sceneCountInBuildSettings;
            if (buildIndex < 0 || buildIndex >= count)
            {
                Debug.LogError("[Level] 场景索引越界：" + buildIndex + "（Build Settings 里只有 " + count + " 个场景）");
                return;
            }

            if (buildIndex == SceneManager.GetActiveScene().buildIndex)
            {
                if (logTransitions) Debug.Log("[Level] 已经在目标关卡里了：" + buildIndex);
                return;
            }

            StartCoroutine(LoadRoutine(buildIndex));
        }

        /// <summary>切到下一关；已经是最后一关就回到第一关。</summary>
        public void LoadNextLevel()
        {
            int count = Mathf.Max(1, SceneManager.sceneCountInBuildSettings);
            int current = Mathf.Max(0, SceneManager.GetActiveScene().buildIndex);
            LoadLevel((current + 1) % count);
        }

        /// <summary>按场景文件名切关（必须是 Build Settings 里的场景）。</summary>
        public void LoadLevel(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;

            string wanted = sceneName.Trim();
            int count = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < count; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (string.Equals(name, wanted, System.StringComparison.OrdinalIgnoreCase))
                {
                    LoadLevel(i);
                    return;
                }
            }

            Debug.LogError("[Level] Build Settings 里没有叫 " + wanted + " 的场景。");
        }

        // ---------------- 转场流程 ----------------

        IEnumerator LoadRoutine(int buildIndex)
        {
            IsTransitioning = true;

            // 1) 黑幕淡入（变黑）
            yield return FadeTo(1f, fadeOutDuration);

            // 2) 异步加载目标场景
            AsyncOperation op = SceneManager.LoadSceneAsync(buildIndex);
            if (op == null)
            {
                Debug.LogError("[Level] LoadSceneAsync 失败：" + buildIndex);
                yield return FadeTo(0f, fadeInDuration);
                IsTransitioning = false;
                yield break;
            }

            while (!op.isDone) yield return null;

            // 3) 让新场景的 Awake / Start 先跑完，再把角色搬到出生点
            yield return null;
            PlacePlayerAtSpawn();

            // 4) 黑幕淡出（露出新关卡）
            yield return FadeTo(0f, fadeInDuration);

            IsTransitioning = false;

            if (logTransitions)
            {
                Debug.Log("[Level] 已进入第 " + CurrentLevelNumber + " 关：" + CurrentLevelName);
            }
        }

        IEnumerator FadeTo(float target, float duration)
        {
            if (duration <= 0f || Mathf.Approximately(fadeAlpha, target))
            {
                fadeAlpha = target;
                yield break;
            }

            float start = fadeAlpha;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                fadeAlpha = Mathf.Lerp(start, target, Mathf.Clamp01(t / duration));
                yield return null;
            }

            fadeAlpha = target;
        }

        /// <summary>把玩家摆到新场景的 LevelSpawn 上，并把相机一下贴过去（不要从上一关的位置飘过来）。</summary>
        void PlacePlayerAtSpawn()
        {
            PlayerController player = FindObjectOfType<PlayerController>();
            if (player == null)
            {
                Debug.LogWarning("[Level] 新场景里没有 PlayerController，跳过出生点定位。");
                return;
            }

            LevelSpawn spawn = LevelSpawn.FindReal();
            if (spawn != null)
            {
                player.Respawn(spawn.transform.position);
                player.FaceTowards(spawn.transform.position + (spawn.faceRight ? Vector3.right : Vector3.left));
            }
            else
            {
                Debug.LogWarning("[Level] 这一关没有真正的出生点（LevelSpawn），角色保持场景里预置的位置。");
            }

            CameraFollow follow = FindObjectOfType<CameraFollow>();
            if (follow != null) follow.SnapToTarget();
        }

        void OnGUI()
        {
            if (fadeAlpha <= 0.001f) return;

            Color old = GUI.color;
            GUI.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, fadeAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
