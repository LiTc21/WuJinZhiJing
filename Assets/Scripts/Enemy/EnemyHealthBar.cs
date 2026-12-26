using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 敌人头顶血条：运行时在敌人下方生成两个 SpriteRenderer（边框 HealthyBar_01 + 填充 RedHP_07）。
    /// 挂在 Enemy.prefab 上；血条会抵消敌人朝向的 localScale.x 翻转，并按 当前血量/最大血量 缩放填充条。
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyHealthBar : MonoBehaviour
    {
        [Header("Sprites (HealthyBar 图集切片)")]
        public Sprite frameSprite;  // HealthyBar_01（16x5）
        public Sprite fillSprite;   // RedHP_07（12x1 满条）

        [Header("Layout")]
        public Vector3 offset = new Vector3(0f, 0.8f, 0f);
        public string sortingLayerName = "World";
        public int sortingOrder = 25;
        public bool hideWhenFull = false;

        EnemyController enemy;
        Transform barRoot;
        SpriteRenderer fillRenderer;
        float fullWidth;

        void Awake()
        {
            enemy = GetComponent<EnemyController>();
            Build();
        }

        void Build()
        {
            if (frameSprite == null || fillSprite == null)
            {
                Debug.LogWarning("[Enemy] EnemyHealthBar 没有设置 frameSprite / fillSprite，已跳过创建。", this);
                return;
            }

            barRoot = new GameObject("HealthBar").transform;
            barRoot.SetParent(transform, false);

            CreateRenderer("Frame", frameSprite, sortingOrder);
            fillRenderer = CreateRenderer("Fill", fillSprite, sortingOrder + 1);
            fullWidth = fillSprite.bounds.size.x;
        }

        SpriteRenderer CreateRenderer(string name, Sprite sprite, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(barRoot, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = order;
            return sr;
        }

        void LateUpdate()
        {
            if (enemy == null || barRoot == null || fillRenderer == null) return;

            float ratio = enemy.MaxHealth > 0 ? Mathf.Clamp01((float)enemy.Health / enemy.MaxHealth) : 0f;
            bool visible = enemy.IsAlive && (!hideWhenFull || ratio < 1f);
            if (barRoot.gameObject.activeSelf != visible) barRoot.gameObject.SetActive(visible);
            if (!visible) return;

            // 敌人用 localScale.x = ±1 实现左右翻转；血条子物体反着缩放，世界空间保持不镜像。
            float parentSign = transform.lossyScale.x < 0f ? -1f : 1f;
            barRoot.localScale = new Vector3(parentSign, 1f, 1f);
            barRoot.localPosition = new Vector3(offset.x * parentSign, offset.y, offset.z);

            fillRenderer.transform.localScale = new Vector3(ratio, 1f, 1f);
            fillRenderer.transform.localPosition = new Vector3(-fullWidth * (1f - ratio) * 0.5f, 0f, 0f);
        }
    }
}
