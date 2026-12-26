using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace PixelDemo.EditorTools
{
    /// <summary>
    /// 把工程接到 Visual Studio 2026（改为手动菜单触发）：
    /// 1) 菜单「连接 Visual Studio 2026」找到 devenv.exe，设为 Unity 的 External Script Editor
    /// 2) 菜单「重新生成解决方案」重新生成 .sln / .csproj
    /// 3) 顺手管理"开发模式"开关（控制交互范围边框是否显示）
    /// 菜单：Tools / Pixel Demo / VS/... 与 Tools / Pixel Demo / 开发工具/...
    ///
    /// 注意：2026-12-15 起不再在每次加载脚本时自动把 External Script Editor
    /// 改回 VS 2026，因为用户改用 VS Code；需要 VS 2026 时请手动点菜单。
    /// </summary>
    public static class VisualStudioSetup
    {
        const string Tag = "[PixelDemo][VS] ";
        const string DevModeKey = "PixelDemo.DevMode";
        const string DevModeMenu = "Tools/Pixel Demo/开发工具/显示交互范围（开发模式）";

        static void TryAutoConnect()
        {
            string current = GetCurrentEditorPath();
            string devenv = FindDevenv();

            Log("Unity " + Application.unityVersion);
            Log("当前 External Script Editor：" + (string.IsNullOrEmpty(current) ? "<未设置>" : current));
            Log("找到 Visual Studio：" + (string.IsNullOrEmpty(devenv) ? "<没有找到 devenv.exe>" : devenv));

            if (string.IsNullOrEmpty(devenv))
            {
                Log("跳过自动连接。可在 Edit > Preferences > External Tools 手动选择 VS 2026");
                return;
            }

            if (SamePath(current, devenv))
            {
                Log("已经指向 VS 2026，不需要改");
            }
            else
            {
                bool ok = SetExternalEditor(devenv);
                Log(ok
                    ? "已把 External Script Editor 设为 VS 2026"
                    : "自动设置失败：请手动 Edit > Preferences > External Tools > 选 Microsoft Visual Studio Community 2026");
            }

            SyncSolution();
            Log("工程文件状态：" + DescribeProjectFiles());
        }

        // ---------------- 菜单 ----------------

        [MenuItem(DevModeMenu, false, 320)]
        static void ToggleDevMode()
        {
            bool value = !EditorPrefs.GetBool(DevModeKey, false);
            EditorPrefs.SetBool(DevModeKey, value);
            InteractionZoneVisual.devMode = value;
            SceneView.RepaintAll();
            Log("开发模式（交互范围边框）：" + (value ? "开" : "关") + "（Play 中也可以按 F1 切换）");
        }

        [MenuItem(DevModeMenu, true)]
        static bool ToggleDevModeValidate()
        {
            Menu.SetChecked(DevModeMenu, EditorPrefs.GetBool(DevModeKey, false));
            return true;
        }

        [MenuItem("Tools/Pixel Demo/VS/连接 Visual Studio 2026", false, 340)]
        static void ConnectMenu()
        {
            string devenv = FindDevenv();
            if (string.IsNullOrEmpty(devenv))
            {
                Log("没找到 VS 2026 的 devenv.exe。常见路径：C:\\Program Files\\Microsoft Visual Studio\\18\\Community\\Common7\\IDE\\devenv.exe");
                Log("也可以用 Edit > Preferences > External Tools > Browse 手动指定。");
                return;
            }

            bool ok = SetExternalEditor(devenv);
            Log((ok ? "已连接：" : "连接失败，请手动指定：") + devenv);
            SyncSolution();
            Log("工程文件状态：" + DescribeProjectFiles());
        }

        [MenuItem("Tools/Pixel Demo/VS/重新生成解决方案", false, 341)]
        static void SyncMenu()
        {
            SyncSolution();
            Log("工程文件状态：" + DescribeProjectFiles());
        }

        [MenuItem("Tools/Pixel Demo/VS/打开解决方案（用 VS 2026）", false, 342)]
        static void OpenMenu()
        {
            EditorApplication.ExecuteMenuItem("Assets/Open C# Project");
            Log("请求 Unity 打开 C# 工程（会先重新生成 .sln/.csproj）");
        }

        [MenuItem("Tools/Pixel Demo/VS/打印当前设置", false, 343)]
        static void DumpMenu()
        {
            Log("Unity " + Application.unityVersion);
            Log("当前 External Script Editor：" + GetCurrentEditorPath());
            Log("找到 Visual Studio：" + FindDevenv());
            Log("工程文件状态：" + DescribeProjectFiles());
        }

        // ---------------- 兜底：绕开 Unity 的 COMIntegration 桥 ----------------
        // 2.0.22 的 VS 集成是用 Editor/COMIntegration/Release/COMIntegration.exe 这个 COM 桥
        // 去驱动 VS 的；在 VS 2026（18.x）上这一步很可能失败，Unity 就只弹一句
        // "Opening file failed / Unknown error"。下面几个菜单不经过那个桥，直接起进程。

        [MenuItem("Tools/Pixel Demo/VS/直接启动 VS 并打开解决方案（绕开 Unity 的桥）", false, 344)]
        static void OpenSolutionDirect()
        {
            string root = ProjectRoot();
            string sln = SolutionPath(root);
            string devenv = FindDevenv();

            if (string.IsNullOrEmpty(devenv))
            {
                Log("没找到 devenv.exe。请在 Edit > Preferences > External Tools 里指到 VS 2026 的 devenv.exe。");
                return;
            }

            if (!File.Exists(sln))
            {
                Log("找不到解决方案：" + sln + "；先点 Tools / Pixel Demo / VS / 重新生成解决方案。");
                return;
            }

            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = devenv;
                info.Arguments = "\"" + sln + "\"";
                info.WorkingDirectory = root;
                info.UseShellExecute = true;

                Process p = Process.Start(info);
                Log("已直接启动 VS：" + devenv + " " + sln + "（pid " + (p != null ? p.Id.ToString() : "?") + "）");
                Log("如果 VS 里仍然没打开、而是弹了它自己的错误框，把框里的文字发给我。");
            }
            catch (Exception e)
            {
                Log("直接启动失败：" + e.GetType().Name + "：" + e.Message);
                Log("退路：用下面的「在资源管理器里打开工程根目录」，双击 My project.sln。");
            }
        }

        [MenuItem("Tools/Pixel Demo/VS/在资源管理器里打开工程根目录", false, 345)]
        static void RevealProjectRoot()
        {
            string root = ProjectRoot();
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = root;
                info.UseShellExecute = true;
                Process.Start(info);
                Log("已在资源管理器打开：" + root + "（里面双击 My project.sln 就能开）");
            }
            catch (Exception e)
            {
                Log("打开资源管理器失败：" + e.Message);
            }
        }

        [MenuItem("Tools/Pixel Demo/VS/检查 VS 与工程文件（诊断）", false, 346)]
        static void Diagnose()
        {
            string root = ProjectRoot();
            string sln = SolutionPath(root);
            string devenv = FindDevenv();

            Log("工程根目录：" + root);
            Log("解决方案：" + sln + (File.Exists(sln) ? "（存在，" + new FileInfo(sln).Length + " 字节）" : "（不存在！）"));
            Log("当前 External Script Editor：" + GetCurrentEditorPath());
            Log("找到的 devenv：" + (string.IsNullOrEmpty(devenv) ? "<没有>" : devenv));

            if (!string.IsNullOrEmpty(devenv) && File.Exists(devenv))
            {
                System.Diagnostics.FileVersionInfo vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(devenv);
                Log("devenv 版本：ProductVersion=" + vi.ProductVersion + " / FileVersion=" + vi.FileVersion);
            }

            string[] projects = Directory.GetFiles(root, "*.csproj");
            for (int i = 0; i < projects.Length; i++)
            {
                string text = File.ReadAllText(projects[i]);
                Match guid = Regex.Match(text, "<ProjectGuid>([^<]*)</ProjectGuid>");
                Match target = Regex.Match(text, "<TargetFrameworkVersion>([^<]*)</TargetFrameworkVersion>");
                Match lang = Regex.Match(text, "<LangVersion>([^<]*)</LangVersion>");
                Log("csproj：" + Path.GetFileName(projects[i])
                    + " ProjectGuid=" + (guid.Success ? guid.Groups[1].Value : "?")
                    + " Target=" + (target.Success ? target.Groups[1].Value : "?")
                    + " LangVersion=" + (lang.Success ? lang.Groups[1].Value : "?"));
            }

            if (File.Exists(sln))
            {
                string slnText = File.ReadAllText(sln);
                int declared = slnText.Split(new string[] { "Project(" }, StringSplitOptions.None).Length - 1;
                Log("sln 里声明的项目数：" + declared + " / 磁盘上的 .csproj：" + projects.Length);
            }
        }

        static string ProjectRoot()
        {
            return Directory.GetParent(Application.dataPath).FullName;
        }

        static string SolutionPath(string root)
        {
            string[] sln = Directory.GetFiles(root, "*.sln");
            return sln.Length > 0 ? sln[0] : Path.Combine(root, "My project.sln");
        }

        // ---------------- 实现 ----------------

        static void Log(string message)
        {
            Debug.Log(Tag + message);
        }

        static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            try { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        static string GetCurrentEditorPath()
        {
            Type util = Type.GetType("UnityEditorInternal.InternalEditorUtility, UnityEditor");
            if (util != null)
            {
                MethodInfo get = util.GetMethod("GetExternalScriptEditor", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (get != null)
                {
                    try { return get.Invoke(null, null) as string; } catch { }
                }
            }

            Type codeEditor = Type.GetType("Unity.CodeEditor.CodeEditor, UnityEditor");
            if (codeEditor != null)
            {
                PropertyInfo p = codeEditor.GetProperty("CurrentEditorPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (p != null && p.CanRead)
                {
                    try { return p.GetValue(null, null) as string; } catch { }
                }
            }

            return null;
        }

        static bool SetExternalEditor(string path)
        {
            Type util = Type.GetType("UnityEditorInternal.InternalEditorUtility, UnityEditor");
            if (util != null)
            {
                MethodInfo set = util.GetMethod("SetExternalScriptEditor", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(string) }, null);
                if (set != null)
                {
                    try { set.Invoke(null, new object[] { path }); return SamePath(GetCurrentEditorPath(), path) || !string.IsNullOrEmpty(GetCurrentEditorPath()); }
                    catch (Exception e) { Log("SetExternalScriptEditor 调用异常：" + e.Message); }
                }
            }

            Type codeEditor = Type.GetType("Unity.CodeEditor.CodeEditor, UnityEditor");
            if (codeEditor != null)
            {
                PropertyInfo p = codeEditor.GetProperty("CurrentEditorPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (p != null && p.CanWrite)
                {
                    try { p.SetValue(null, path, null); return true; } catch (Exception e) { Log("CurrentEditorPath 赋值异常：" + e.Message); }
                }
            }

            return false;
        }

        static void SyncSolution()
        {
            Type sync = Type.GetType("UnityEditor.SyncVS, UnityEditor");
            if (sync != null)
            {
                MethodInfo method = sync
                    .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "SyncSolution" && m.GetParameters().Length == 0);
                if (method != null)
                {
                    try
                    {
                        method.Invoke(null, null);
                        Log("已请求重新生成 .sln / .csproj");
                        return;
                    }
                    catch (Exception e) { Log("SyncSolution 调用异常：" + e.Message); }
                }
            }

            AssetDatabase.Refresh();
            Log("没找到 SyncVS.SyncSolution，已退回 AssetDatabase.Refresh（打开工程时也会自动生成）");
        }

        static string DescribeProjectFiles()
        {
            string dir = Directory.GetParent(Application.dataPath).FullName;
            string[] sln = Directory.GetFiles(dir, "*.sln");
            string[] csproj = Directory.GetFiles(dir, "*.csproj");

            string lang = "?";
            string main = Path.Combine(dir, "Assembly-CSharp.csproj");
            if (File.Exists(main))
            {
                Match m = Regex.Match(File.ReadAllText(main), "<LangVersion>([^<]*)</LangVersion>");
                if (m.Success) lang = m.Groups[1].Value;
            }

            return (sln.Length == 0 ? "没有 .sln" : Path.GetFileName(sln[0])) + " / " + csproj.Length + " 个 .csproj / Assembly-CSharp LangVersion=" + lang;
        }

        /// <summary>扫 Program Files 找 VS 的 devenv.exe，优先取版本号最大的。</summary>
        static string FindDevenv()
        {
            List<string> roots = new List<string>();

            string vsinstall = Environment.GetEnvironmentVariable("VSINSTALLDIR");
            if (!string.IsNullOrEmpty(vsinstall))
            {
                string direct = Path.Combine(vsinstall, "Common7", "IDE", "devenv.exe");
                if (File.Exists(direct)) return direct;
            }

            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft Visual Studio"));
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio"));

            string best = null;
            int bestMajor = -1;

            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;

                foreach (string versionDir in Directory.GetDirectories(root))
                {
                    int major = MajorFromFolderName(Path.GetFileName(versionDir));

                    foreach (string editionDir in Directory.GetDirectories(versionDir))
                    {
                        string candidate = Path.Combine(editionDir, "Common7", "IDE", "devenv.exe");
                        if (!File.Exists(candidate)) continue;

                        if (major > bestMajor)
                        {
                            best = candidate;
                            bestMajor = major;
                        }
                    }
                }
            }

            return best;
        }

        /// <summary>目录名可能是 "18"（VS 2026）也可能是 "2022"（VS 2022），统一成 major。</summary>
        static int MajorFromFolderName(string name)
        {
            int value;
            if (!int.TryParse(name, out value)) return -1;
            if (value >= 2015) return value - 2005; // 2019 -> 14, 2022 -> 17
            return value;                          // 18 -> 18
        }
    }
}
