using UnityEngine;
using UnityEngine.UI;

namespace PixelDemo
{
    /// <summary>
    /// 玩家血条：运行时创建一个 Screen Space Overlay 的 Canvas（左上角），
    /// 用 HealthyBar_01 做边框、GreenHP_07 做满条，按 当前血量/最大血量 设置 fillAmount。
    /// 挂在 Player.prefab 上即可跨所有关卡自动生效。
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealthHud : MonoBehaviour
    {
        [Header("Sprites (HealthyBar 图集切片)")]
        public Sprite frameSprite;   // HealthyBar_01（16x5）
        public Sprite fillSprite;    // GreenHP_07（12x1 满条）

        [Header("Layout")]
        public Vector2 margin = new Vector2(8f, 8f);
        public Vector2 referenceResolution = new Vector2(320f, 180f);
        public int sortingOrder = 100;
        [Min(0.01f)] public float barScale = 1f;
        public bool hideWhenFull = false;

        PlayerController player;
        GameObject hudRoot;
        Image fillImage;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            BuildHud();
        }

        void OnDestroy()
        {
            if (hudRoot != null) Destroy(hudRoot);
        }

        void BuildHud()
        {
            if (frameSprite == null || fillSprite == null)
            {
                Debug.LogWarning("[HUD] PlayerHealthHud 没有设置 frameSprite / fillSprite，已跳过创建。", this);
                return;
            }

            hudRoot = new GameObject("PlayerHealthHUD");
            Canvas canvas = hudRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = hudRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform bar = NewRect("Bar", hudRoot.transform);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 1f);
            bar.anchoredPosition = new Vector2(margin.x, -margin.y);
            bar.sizeDelta = new Vector2(frameSprite.rect.width, frameSprite.rect.height);
            bar.localScale = new Vector3(barScale, barScale, 1f);

            RectTransform frameRt = NewRect("Frame", bar);
            frameRt.anchorMin = Vector2.zero;
            frameRt.anchorMax = Vector2.one;
            frameRt.offsetMin = Vector2.zero;
            frameRt.offsetMax = Vector2.zero;
            Image frameImage = frameRt.gameObject.AddComponent<Image>();
            frameImage.sprite = frameSprite;
            frameImage.raycastTarget = false;
            frameImage.type = Image.Type.Simple;

            RectTransform fillRt = NewRect("Fill", bar);
            fillRt.anchorMin = new Vector2(0.5f, 0.5f);
            fillRt.anchorMax = new Vector2(0.5f, 0.5f);
            fillRt.pivot = new Vector2(0.5f, 0.5f);
            fillRt.anchoredPosition = Vector2.zero;
            fillRt.sizeDelta = new Vector2(fillSprite.rect.width, fillSprite.rect.height);
            fillImage = fillRt.gameObject.AddComponent<Image>();
            fillImage.sprite = fillSprite;
            fillImage.raycastTarget = false;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        void LateUpdate()
        {
            if (hudRoot == null || fillImage == null || player == null) return;

            float ratio = player.MaxHealth > 0 ? Mathf.Clamp01((float)player.Health / player.MaxHealth) : 0f;
            fillImage.fillAmount = ratio;

            if (hideWhenFull)
            {
                bool show = ratio < 1f;
                if (hudRoot.activeSelf != show) hudRoot.SetActive(show);
            }
        }
    }
}
