using UnityEngine;

namespace PixelDemo
{
    /// <summary>横版跟随相机：X 跟得紧，Y 跟得慢，并吸附到像素网格防抖。</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.6f);
        public float smoothTimeX = 0.10f;
        public float smoothTimeY = 0.25f;
        public float pixelsPerUnit = 16f;

        public bool useBounds;
        public Vector2 minBounds = new Vector2(-100f, -100f);
        public Vector2 maxBounds = new Vector2(100f, 100f);

        float velX;
        float velY;

        void Awake()
        {
            // 做成 Prefab 以后 target 可能没连上，这里兜底自动找场景里的玩家
            if (target == null)
            {
                PlayerController player = FindObjectOfType<PlayerController>();
                if (player != null) target = player.transform;
            }
        }

        void LateUpdate()
        {
            if (target == null) return;

            float x = Mathf.SmoothDamp(transform.position.x, target.position.x + offset.x, ref velX, smoothTimeX);
            float y = Mathf.SmoothDamp(transform.position.y, target.position.y + offset.y, ref velY, smoothTimeY);

            transform.position = ClampAndSnap(x, y);
        }

        /// <summary>切关后立刻贴到目标身上，不要从上一关的位置慢慢飘过来。</summary>
        public void SnapToTarget()
        {
            if (target == null) return;

            velX = 0f;
            velY = 0f;
            transform.position = ClampAndSnap(target.position.x + offset.x, target.position.y + offset.y);
        }

        Vector3 ClampAndSnap(float x, float y)
        {
            if (useBounds)
            {
                x = Mathf.Clamp(x, minBounds.x, maxBounds.x);
                y = Mathf.Clamp(y, minBounds.y, maxBounds.y);
            }

            float ppu = Mathf.Max(1f, pixelsPerUnit);
            return new Vector3(
                Mathf.Round(x * ppu) / ppu,
                Mathf.Round(y * ppu) / ppu,
                transform.position.z);
        }
    }
}
