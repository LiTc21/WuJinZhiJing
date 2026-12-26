using UnityEngine;

namespace PixelDemo
{
    /// <summary>游戏内 HUD：只显示底部按键指引和交互提示（血条由 PlayerHealthHud 负责）。</summary>
    public class DemoHUD : MonoBehaviour
    {
        GUIStyle hint;
        GUIStyle prompt;

        void OnGUI()
        {
            // 黑幕转场期间什么都不画，免得 HUD 浮在黑幕上
            if (LevelManager.Instance != null && LevelManager.Instance.IsTransitioning) return;

            if (hint == null)
            {
                hint = new GUIStyle(GUI.skin.label);
                hint.fontSize = 13;
                hint.normal.textColor = new Color(0.75f, 0.78f, 0.85f, 1f);

                prompt = new GUIStyle(GUI.skin.label);
                prompt.fontSize = 16;
                prompt.alignment = TextAnchor.MiddleCenter;
                prompt.normal.textColor = Color.white;
            }

            GUI.Label(new Rect(16f, Screen.height - 30f, 1100f, 22f),
                "A / D = move      SPACE / W = jump      J / LMB = attack      K / RMB = remote attack      F = interact", hint);

            // 站在拉杆 / 大门旁边时，屏幕下方中间弹出提示（门优先）
            string interactPrompt = LevelDoor.ActivePrompt;
            if (string.IsNullOrEmpty(interactPrompt)) interactPrompt = LeverInteractable.ActivePrompt;
            if (!string.IsNullOrEmpty(interactPrompt))
            {
                Rect box = new Rect(Screen.width * 0.5f - 110f, Screen.height - 104f, 220f, 34f);

                GUI.color = new Color(0f, 0f, 0f, 0.65f);
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.31f, 0.47f, 0.9f);
                GUI.DrawTexture(new Rect(box.x, box.y, box.width, 2f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                GUI.Label(box, interactPrompt, prompt);
            }
        }
    }
}
