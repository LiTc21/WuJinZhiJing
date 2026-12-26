# 无尽之境（WuJinZhiJing）

一款使用 Unity 制作的 **2D 横版像素动作游戏**：主菜单与关卡选择、4 个关卡、近战与远程剑气、拉杆 / 弹簧 / 传送带 / 传送门机关、带巡逻与攻击的敌人，以及玩家 / 敌人血条。

## 直接下载游玩（Windows 64 位）

前往 [Releases](https://github.com/LiTc21/WuJinZhiJing/releases/latest) 下载 `WujinZhiJing_Windows.zip`：

1. **完整解压** zip 到任意文件夹；
2. 双击 `无尽之境.exe` 开始游戏（不要只复制 exe，也不要压缩包里直接双击）；
3. 若 Windows 弹出"已保护你的电脑"，点"更多信息 → 仍要运行"即可（个人项目无数字签名，属正常现象）。

## 操作

| 按键 | 动作 |
| --- | --- |
| `A` / `D` | 左右移动 |
| `Space` / `W` / `↑` | 跳跃（短按矮跳，长按高跳） |
| `J` / 鼠标左键 | 近战攻击 |
| `K` / 鼠标右键 | 远程剑气 |
| `F` | 交互 / 进入传送门切到下一关 |

玩家绿色血条显示在屏幕左上角，敌人红色血条显示在敌人头顶。

## 从源码运行

- 引擎：**Unity 2022.3.62f3c1**，Built-in 渲染管线，旧版 Input Manager，UGUI。
- 依赖包：`com.unity.feature.2d` 2.0.1（含 Tilemap、Aseprite Importer、Pixel Perfect Camera 等）。
- 用 Unity Hub 打开本仓库根目录，打开 `Assets/Scenes/MainMenu.unity` 后按 **Play** 即可。
- Build Settings 场景顺序：`MainMenu` → `Level01` → `Level02` → `Level03` → `Level04`（传送门按序号进入下一关）。

> `Library/`、`Temp/`、`Builds/` 等生成目录已通过 `.gitignore` 排除，首次打开工程 Unity 会自动重新导入资源。

## 目录结构

| 路径 | 内容 |
| --- | --- |
| `Assets/Scenes/` | MainMenu、Level01 ~ Level04 五个场景 |
| `Assets/Scripts/` | 玩家控制、相机、战斗、敌人 AI、关卡切换、交互机关、UI 血条等运行时代码 |
| `Assets/Prefabs/` | 可复用的 Player、Enemy、CameraRig、Protal、Lever、Spring、Conveyor、SpawnPoint、KillZone 等预制体 |
| `Assets/Art/` | 图集、瓦片切片、UI、血条、Aseprite 源文件 |
| `Assets/Animations/` | 主角 / 敌人 / 机关动画与 Animator 控制器 |
| `Assets/Resources/` | 运行时加载的贴图资源 |
| `Assets/Editor/` | 编辑器辅助脚本 |

## 更多文档

- [README_Demo.md](README_Demo.md)：项目完整说明（开发过程、各系统原理、排查记录；部分早期工具章节为历史参考）。
- `Unity2D像素游戏开发课_精简笔记.docx`：从素材、动画、Tilemap 到关卡切换的 15 课精简学习笔记。
