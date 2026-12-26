using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 开发工具：把 trigger 的判定范围画成 4 条细边，跟着物体一起移动 / 旋转。
    /// 默认【正常游玩不显示】——只有打开开发模式（菜单，或 Play 中按 F1）或勾了 Show In Play Mode 才画。
    /// 只支持 BoxCollider2D（这个 demo 里的触发区都是矩形）；尺寸在 Inspector 里改（见自定义 Inspector）。
    /// </summary>
    [DisallowMultipleComponent]
    public class InteractionZoneVisual : MonoBehaviour
    {
        [Tooltip("要显示的碰撞体。留空则自动找本物体上的第一个 trigger")]
        public Collider2D zone;

        [Tooltip("边框颜色，默认和剑气的粉红一致")]
        public Color color = new Color(1f, 0.31f, 0.47f, 0.85f);

        [Tooltip("边框粗细（像素）。PPU=16 时 1 = 1/16 个世界单位")]
        public int thicknessPixels = 1;

        [Tooltip("比角色(20)高，保证画在最上面")]
        public int sortingOrder = 45;

        [Tooltip("这个物体的边框总开关")]
        public bool visible = true;

        [Tooltip("勾上后正常 Play 也会显示。默认关闭：只在开发模式下（或 Play 中按 F1）显示")]
        public bool showInPlayMode = false;

        /// <summary>
        /// 开发模式开关：菜单 Tools/Pixel Demo/开发工具/显示交互范围，或进 Play 后按 F1。
        /// 默认 false，所以正常游玩时看不到粉色框。
        /// </summary>
        public static bool devMode;

        /// <summary>当前是否真的在画（供 HUD / 自定义 Inspector 显示）。</summary>
        public bool IsShowing
        {
            get { return visible && (showInPlayMode || devMode) && box != null && box.enabled; }
        }

        const float PixelsPerUnit = 16f;

        static Sprite pixelSprite;

        SpriteRenderer[] edges;
        BoxCollider2D box;
        bool ready;

        void Awake()
        {
            Build();
        }

        void LateUpdate()
        {
            Refresh();
        }

        void OnDisable()
        {
            Show(false);
        }

        void Build()
        {
            if (ready) return;

            if (zone == null)
            {
                Collider2D[] all = GetComponents<Collider2D>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].isTrigger)
                    {
                        zone = all[i];
                        break;
                    }
                }
            }

            box = zone as BoxCollider2D;
            if (box == null)
            {
                Debug.LogWarning("[PixelDemo] InteractionZoneVisual 需要一个 BoxCollider2D：" + name);
                enabled = false;
                return;
            }

            Sprite sprite = GetPixelSprite();
            edges = new SpriteRenderer[4];
            string[] edgeNames = { "ZoneTop", "ZoneBottom", "ZoneLeft", "ZoneRight" };

            for (int i = 0; i < edges.Length; i++)
            {
                GameObject go = new GameObject(edgeNames[i]);
                go.transform.SetParent(box.transform, false);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = color;
                sr.sortingOrder = sortingOrder;
                edges[i] = sr;
            }

            ready = true;
            Refresh();
        }

        void Refresh()
        {
            if (!ready)
            {
                Build();
                if (!ready) return;
            }

            bool on = visible && (showInPlayMode || devMode) && box != null && box.enabled && box.gameObject.activeInHierarchy;
            Show(on);
            if (!on) return;

            for (int i = 0; i < edges.Length; i++)
            {
                if (edges[i].color != color) edges[i].color = color;
                if (edges[i].sortingOrder != sortingOrder) edges[i].sortingOrder = sortingOrder;
            }

            Vector2 o = box.offset;
            Vector2 s = box.size;
            float t = Mathf.Max(1, thicknessPixels);
            float w = s.x * PixelsPerUnit;
            float h = s.y * PixelsPerUnit;

            // localScale 的单位是"像素"（1 = 1/16 世界单位，因为 Sprite 是 1x1 像素、PPU=16）
            Place(0, new Vector3(o.x, o.y + s.y * 0.5f, 0f), new Vector3(w + t, t, 1f));
            Place(1, new Vector3(o.x, o.y - s.y * 0.5f, 0f), new Vector3(w + t, t, 1f));
            Place(2, new Vector3(o.x - s.x * 0.5f, o.y, 0f), new Vector3(t, h + t, 1f));
            Place(3, new Vector3(o.x + s.x * 0.5f, o.y, 0f), new Vector3(t, h + t, 1f));
        }

        void Place(int index, Vector3 localPosition, Vector3 localScale)
        {
            Transform tr = edges[index].transform;
            tr.localPosition = localPosition;
            tr.localScale = localScale;
        }

        void Show(bool on)
        {
            if (edges == null) return;
            for (int i = 0; i < edges.Length; i++)
            {
                if (edges[i] != null && edges[i].enabled != on) edges[i].enabled = on;
            }
        }

        static Sprite GetPixelSprite()
        {
            if (pixelSprite != null) return pixelSprite;

            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.name = "ZonePixel";
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();

            pixelSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            pixelSprite.name = "ZonePixel";
            return pixelSprite;
        }

        // Scene 视图里选中就能看到范围（Play 之前在编辑器里也能对齐）
        void OnDrawGizmosSelected()
        {
            BoxCollider2D b = box;
            if (b == null) b = zone as BoxCollider2D;
            if (b == null) b = GetComponent<BoxCollider2D>();
            if (b == null) return;

            Gizmos.color = color;
            Gizmos.matrix = b.transform.localToWorldMatrix;
            Gizmos.DrawWireCube(b.offset, b.size);
        }
    }
}
