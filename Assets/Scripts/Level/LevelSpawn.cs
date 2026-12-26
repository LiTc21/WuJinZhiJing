using UnityEngine;

namespace PixelDemo
{
    /// <summary>关卡出生点（空标记组件）。LevelManager 切关后会把角色搬到这里。</summary>
    public class LevelSpawn : MonoBehaviour
    {
        [Tooltip("角色进关时是否面朝右")]
        public bool faceRight = true;

        /// <summary>Palette 零件架里的模板：名字 Kit_ 开头，或挂在 Palette 容器下面。这些不是真正的出生点。</summary>
        public static bool IsPalette(GameObject go)
        {
            if (go == null) return false;
            if (go.name.StartsWith("Kit_", System.StringComparison.Ordinal)) return true;

            for (Transform t = go.transform.parent; t != null; t = t.parent)
            {
                if (t.name == "Palette") return true;
            }
            return false;
        }

        /// <summary>
        /// 找出当前场景真正用来出生的 LevelSpawn。
        /// Palette 零件架里也躺着一个 Kit_SpawnPoint（y = 120），绝对不能拿它当出生点，
        /// 否则切关后角色会被扔到半空中 —— 看起来就是"人物消失了"。
        /// 一个真的都没有时返回 null，调用方应保持角色原位，而不是退而求其次。
        /// </summary>
        public static LevelSpawn FindReal()
        {
            LevelSpawn[] all = FindObjectsOfType<LevelSpawn>();
            for (int i = 0; i < all.Length; i++)
            {
                LevelSpawn spawn = all[i];
                if (spawn == null) continue;
                if (!spawn.gameObject.activeInHierarchy) continue;
                if (IsPalette(spawn.gameObject)) continue;
                return spawn;
            }
            return null;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 0.6f, 0.9f);
            Vector3 p = transform.position;
            Gizmos.DrawWireSphere(p + Vector3.up * 0.5f, 0.25f);
            Gizmos.DrawLine(p, p + Vector3.up);
        }
    }
}
