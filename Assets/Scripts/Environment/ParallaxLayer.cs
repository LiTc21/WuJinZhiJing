using System.Collections.Generic;
using UnityEngine;

namespace PixelDemo
{
    /// <summary>
    /// 横向无限循环滚动背景（视差 + 可选自动滚动）。
    /// 用法：挂到带 SpriteRenderer 的背景物体（sky / background）上。
    /// 进入 Play 后脚本会在子物体里铺出足够的拼块，按周期公式每帧重排它们的位置，
    /// 所以不管相机走多远都会一直循环，不需要手动复制图片。
    /// 自带的 SpriteRenderer 只当模板，运行时会被禁用。
    /// </summary>
    [DefaultExecutionOrder(100)] // 排在 CameraFollow（默认顺序 0）之后，拿到本帧最新的相机位置
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxLayer : MonoBehaviour
    {
        [Header("视差")]
        [Tooltip("0 = 完全钉在镜头上（无限远）；1 = 固定在世界里（像地形）；背景常用 0.05 ~ 0.4")]
        [Range(0f, 1f)]
        public float parallax = 0.2f;

        [Tooltip("自动滚动速度（世界单位/秒）：正数向左滚，0 = 不自动滚")]
        public float autoScrollSpeed = 0f;

        [Header("跟随目标")]
        [Tooltip("留空就用 Camera.main；相机 Tag 必须是 MainCamera")]
        public Transform followTarget;

        [Header("循环")]
        [Tooltip("比刚好填满一屏再多铺几块，防止快速移动或窗口变宽时露缝")]
        public int extraTiles = 2;

        const float EdgeMargin = 0.5f;

        SpriteRenderer template;
        Camera cam;
        readonly List<SpriteRenderer> tiles = new List<SpriteRenderer>();

        float tileWidth;      // 一块拼块的世界宽度（已含父物体缩放）
        float centerOffsetX;  // 图片包围盒中心相对 transform.position 的偏移（pivot 不在中心时用）
        float startCenterX;   // 图片包围盒中心在 Start 时的世界 X（循环图案的原点）
        float startY;
        float startZ;
        Vector3 camStart;
        float scrolled;

        void Start()
        {
            template = GetComponent<SpriteRenderer>();
            if (template == null || template.sprite == null)
            {
                Debug.LogError("[ParallaxLayer] " + name + " 缺少 SpriteRenderer 或 Sprite，脚本已禁用。", this);
                enabled = false;
                return;
            }

            cam = followTarget != null ? followTarget.GetComponent<Camera>() : null;
            if (cam == null) cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[ParallaxLayer] " + name + " 找不到相机：给相机设 Tag=MainCamera，或把相机拖到 followTarget。", this);
                enabled = false;
                return;
            }

            tileWidth = template.bounds.size.x;
            centerOffsetX = template.bounds.center.x - template.transform.position.x;
            startCenterX = template.bounds.center.x;
            startY = template.transform.position.y;
            startZ = template.transform.position.z;
            camStart = cam.transform.position;

            if (tileWidth <= 0.0001f)
            {
                Debug.LogError("[ParallaxLayer] " + name + " 的 Sprite 宽度为 0，脚本已禁用。", this);
                enabled = false;
                return;
            }

            // 自带的 SpriteRenderer 只当模板，禁用它避免和子拼块重复显示。
            // 子拼块是运行时生成的，不会被保存进场景。
            template.enabled = false;

            extraTiles = Mathf.Max(0, extraTiles);
            int want = RequiredTileCount();
            for (int i = 0; i < want; i++)
            {
                tiles.Add(CreateTile(i));
            }

            // 先摆一次，避免第一帧显示在原点
            LateUpdate();
        }

        void LateUpdate()
        {
            if (cam == null || tileWidth <= 0.0001f) return;

            // 窗口变宽/分辨率变化时自动补拼块
            int want = RequiredTileCount();
            while (tiles.Count < want)
            {
                tiles.Add(CreateTile(tiles.Count));
            }

            scrolled += autoScrollSpeed * Time.deltaTime;

            // 相机水平移动 deltaX 时，本层在世界里移动 (1 - parallax) * deltaX：
            //   parallax = 0 → 层跟着镜头走，屏幕上完全不动（无限远）
            //   parallax = 1 → 层在世界里不动（和地形一样）
            // autoScroll 额外让层自己向左移动（世界单位/秒）。
            float shiftX = (cam.transform.position.x - camStart.x) * (1f - parallax) - scrolled;
            // 纵向 1:1 跟镜头：背景在屏幕上的上下位置保持不变。
            float shiftY = cam.transform.position.y - camStart.y;

            float halfView = cam.orthographicSize * cam.aspect;
            float viewLeft = cam.transform.position.x - halfView - EdgeMargin;

            // 把整层看成一个周期为 tileWidth 的无限重复图案：
            // 图案原点 = startCenterX + shiftX，拼块中心依次为 originX + k * tileWidth。
            // k0 是第一个落在视野左边的拼块格号，之后连续取 tiles.Count 块即可盖满视野。
            float originX = startCenterX + shiftX;
            int k0 = Mathf.FloorToInt((viewLeft - originX) / tileWidth);

            for (int i = 0; i < tiles.Count; i++)
            {
                float centerX = originX + (k0 + i) * tileWidth;
                tiles[i].transform.position = new Vector3(centerX - centerOffsetX, startY + shiftY, startZ);
            }
        }

        int RequiredTileCount()
        {
            // 需要覆盖的宽度 = 一屏宽 + 左右各一条安全边；再多铺 extraTiles 块保险。
            float needWidth = cam.orthographicSize * 2f * cam.aspect + EdgeMargin * 2f;
            int count = Mathf.CeilToInt(needWidth / tileWidth) + 1;
            return count + Mathf.Max(0, extraTiles);
        }

        SpriteRenderer CreateTile(int index)
        {
            GameObject go = new GameObject(name + "_Tile" + index);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = template.sharedMaterial;
            sr.sprite = template.sprite;
            sr.color = template.color;
            sr.flipX = template.flipX;
            sr.flipY = template.flipY;
            sr.sortingLayerID = template.sortingLayerID;
            sr.sortingOrder = template.sortingOrder;
            sr.maskInteraction = template.maskInteraction;
            sr.spriteSortPoint = template.spriteSortPoint;
            sr.drawMode = SpriteDrawMode.Simple;
            // 子物体 localScale 保持 (1,1,1)，父物体的缩放会自然继承下来
            return sr;
        }
    }
}
