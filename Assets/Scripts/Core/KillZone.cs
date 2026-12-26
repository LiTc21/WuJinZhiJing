using UnityEngine;

namespace PixelDemo
{
    /// <summary>掉出关卡后把角色送回出生点。</summary>
    public class KillZone : MonoBehaviour
    {
        [Tooltip("留空 = 自动找场景里真正的 LevelSpawn（零件架上的不算）")]
        public Transform respawnPoint;

        void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            Transform target = respawnPoint;
            if (target == null)
            {
                LevelSpawn spawn = LevelSpawn.FindReal();
                if (spawn != null) target = spawn.transform;
            }

            if (target == null)
            {
                Debug.LogWarning("[KillZone] 场景里没有可用的出生点，角色留在原地。");
                return;
            }

            player.Respawn(target.position);
        }
    }
}
