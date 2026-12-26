using UnityEngine;
using UnityEngine.SceneManagement;

namespace PixelDemo
{
    /// <summary>
    /// 主菜单：主面板与关卡选择面板互相切换；点击关卡按钮直接加载对应关卡场景。
    /// 挂在 MainMenu 场景的 Canvas（或任意管理器物体）上。
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject mainMenuPanel;
        public GameObject levelSelectPanel;

        void Start()
        {
            ShowMainMenu();
        }

        /// <summary>显示主菜单、隐藏关卡选择。</summary>
        public void ShowMainMenu()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        }

        /// <summary>隐藏主菜单、显示关卡选择。</summary>
        public void ShowLevelSelect()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
        }

        // ---- 关卡按钮：在 Inspector 的 Button → On Click () 里绑定 ----
        public void OnLevel1() { LoadLevel("Level01"); }
        public void OnLevel2() { LoadLevel("Level02"); }
        public void OnLevel3() { LoadLevel("Level03"); }
        public void OnLevel4() { LoadLevel("Level04"); }

        void LoadLevel(string sceneName)
        {
            // 优先使用现有 LevelManager，这样保留黑幕转场和出生点定位。
            if (LevelManager.Instance != null)
                LevelManager.Instance.LoadLevel(sceneName);
            else
                SceneManager.LoadScene(sceneName);
        }

        /// <summary>退出游戏：编辑器里停止 Play，打包后真正退出程序。</summary>
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
