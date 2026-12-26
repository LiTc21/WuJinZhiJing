# 横版像素 Demo（Animator 驱动 · 关卡制）

> 动画的播放、过渡、条件判断都在 Unity 的 **Animator Controller** 里，C# 只负责输入、重力、碰撞和给 Animator 喂参数。
> 工程已经按用途分好目录、能复用的东西都做成了 **Prefab**，关卡也从"一张场景"变成了**关卡制**（黑幕转场）。

## 一、怎么跑起来

> **当前状态（2026-12-27 更新）**：Build Settings 现在是 `MainMenu.unity`（索引 0）+ `Level01`~`Level04`（索引 1~4），
> 从 `Assets/Scenes/MainMenu.unity` / `Level01.unity` 打开后 Play 即可。
> 旧的自动生成/整理工具（LevelKit、PrefabLibrary、ProjectOrganizer、LevelPaletteWindow、CharacterAnimatorBuilder、LeverBuilder、SpringBuilder、PixelArtImportPostprocessor）和旧的独立道具精灵/Props 已经删除，关卡统一用 Tilemap 手工搭建；
> 下文提到这些菜单、目录或 F1 调试开关的段落仅作历史参考。
> 游戏界面现在只保留基础按键指引与交互提示（调试 HUD 与 F1 区域显示已移除）。

1. 打开 `Assets/Scenes/MainMenu.unity`，按 **Play**；或在 Build Settings 里选关卡场景直接 Play。
2. 关卡切换：`LevelDoor`（Protal.prefab）按 F 直接切到下一关的 SpawnPoint（黑幕转场）。
3. 新增关卡：手动 **File → New Scene** 或复制现有关卡，保存进 `Assets/Scenes`，
   再把它拖进 **File → Build Settings**（列表顺序 = 关卡号）；目标关要放 `SpawnPoint.prefab`。
4. 现在还保留的编辑器工具：`Tools / Pixel Demo / 开发工具 / 显示交互范围`（开发模式）和 VS 2026 相关菜单（`VisualStudioSetup.cs`）。

### 操作

| 按键 | 动作 |
| --- | --- |
| A / D | 左右移动 |
| Space / W / ↑ | 跳跃（短按矮跳，长按高跳） |
| **鼠标左键** / J / Z | **Attack**（近战挥砍，状态名 `Attack`） |
| **鼠标右键** / K / X | **Remote Attack**（远程攻击，状态名 `RemoteAttack`，**最后一帧**射出一道**剑气**） |
| **F** | 交互：拉杆（拉下 / 推回）、**进入传送门**（直接切到下一关的出生点）。站在范围内时屏幕下方会出现提示 |

掉出地面会由 `KillZone` 送回**本关的出生点**（`LevelSpawn`）。每关左右两侧 x=±13.4 各有一面隐形墙。
第一关地面左侧 x≈-1.2 有一个**弹簧**，右边 x≈3.4 那个是横放的，演示"顶部朝哪就弹去哪"；
出生点右边 x≈-5.6 有一个**拉杆**，走近按 F 拉下、再按 F 推回。

弹簧和拉杆的触发范围辅助框（`InteractionZoneVisual`）是**开发者工具**：
正常 Play 默认不显示，可在编辑器菜单 Tools / Pixel Demo / 开发工具 里临时打开，尺寸可以在 Inspector 里直接改（详见第八章）。游戏界面上已不再提供 F1 调试开关。

> **命名对照**：图集里原来叫 `attack` 的那组（粉红爆点）现在是 **RemoteAttack**（远程，**右键**）；
> 原来叫 `attackk` 的那组（浅色挥砍）现在是 **Attack**（近战，**左键**）。

## 二、文件结构

```
Assets/
  Art/
    Atlas/industrial.v2.png             <- 原始图集（sprite 切片都在它的 .meta 里）
    Sprites/Industrial/obj_000..174.png <- 从图集切出来的 175 张独立小图（道具素材库）
  Animations/
    Player/Idle.anim  Run.anim  Jump.anim  Fall.anim  RemoteAttack.anim  Attack.anim
    Spring/SpringIdle.anim  SpringBounce.anim
    Lever/LeverUp.anim  LeverDown.anim  LeverPull.anim  LeverReturn.anim
    Controllers/Player.controller  Spring.controller  Lever.controller   <- 状态机本体，可直接在 Animator 窗口改
  Prefabs/
    Player/Player.prefab                <- 主角（渲染 + 刚体 + 碰撞 + Animator + PlayerController + HUD）
    Camera/CameraRig.prefab             <- 相机（含 CameraFollow）
    Level/Platform.prefab  Spring.prefab  Lever.prefab  KillZone.prefab  SpawnPoint.prefab
    Protal/Protal.prefab                <- 传送门（Idle 循环 + IsTrigger + LevelDoor）
    Props/Prop_*.prefab                 <- 10 个暂时没用的工业道具，以后直接拖回场景
  Scenes/
    Level01.unity                       <- 第一关（原来是 PlatformDemo.unity）
  Scripts/
    Player/PlayerController.cs  CameraFollow.cs
    Level/LevelManager.cs  LevelDoor.cs  LevelSpawn.cs
    Interaction/LeverInteractable.cs  SpringPad.cs  InteractionZoneVisual.cs
    Combat/SwordQiProjectile.cs
    UI/DemoHUD.cs
    Core/KillZone.cs
  Editor/
    Builders/CharacterAnimatorBuilder.cs  SpringBuilder.cs  LeverBuilder.cs
    Setup/ProjectOrganizer.cs  PrefabLibrary.cs  ScenePaths.cs  LevelKit.cs  VisualStudioSetup.cs
    Inspectors/InteractionZoneVisualEditor.cs
    Import/PixelArtImportPostprocessor.cs
  Resources/
    Player/{idle,run,jump,fall,remoteattack,attack}/*.png  <- 统一 20x20 画布，脚底在 pivot
    Projectiles/SwordQi/swordQi_01..04.png             <- 剑气 4 帧
    Level/platform.png                                 <- 16x8 平台瓦片（Tiled 模式平铺）
    Spring/spring_01..06.png                            <- 弹簧 6 帧（17x21，pivot 在底边中点）
    Lever/lever_01..05.png                              <- 拉杆 5 帧（pivot 在底边中点）
```

## 三、关卡制（Level）

思路很简单：**一个场景 = 一个关卡**，它在 **Build Settings 里的索引 = 关卡号**。
传送门只记"我要去 Build Settings 的第几个场景"，不记路径，所以以后加关卡不需要改代码。

### 三个组件

| 组件 | 挂在哪 | 干什么 |
| --- | --- | --- |
| `LevelManager` | 运行时**自动创建**（`RuntimeInitializeOnLoadMethod`），`DontDestroyOnLoad` | 黑幕、异步加载场景、换关后把玩家摆到出生点；右上角 `LEVEL n / m` 也读它 |
| `LevelDoor` | 传送门（`Protal.prefab` 自带） | 只管**交互与切关**：玩家进入触发区 + 按 F → 调 `LevelManager` 切到目标关（不再控制动画） |
| Animator | 传送门（`Protal.prefab` 自带） | 只循环播 Aseprite 导入生成的 Idle 动画，不参与切关 |
| `LevelSpawn` | 每关一个空物体 | 换关 / 掉坑之后玩家出现的位置，可设朝向 |

### 转场时序（黑幕，不用 UGUI）

```
按 F
 → LevelManager.LoadLevel(i)
 → IsTransitioning = true（这期间玩家操作、HUD 都停）
 → 黑幕 alpha 0→1        （fadeOutDuration，默认 0.35s）
 → SceneManager.LoadSceneAsync(i)，等它 isDone
 → 再等一帧（让新场景的 Awake/Start 跑完）
 → 玩家 Respawn 到 LevelSpawn + CameraFollow.SnapToTarget()（不会从上一关的位置滑进来）
 → 黑幕 alpha 1→0        （fadeInDuration，默认 0.45s）
 → IsTransitioning = false
```

黑幕就是 `OnGUI` 里 `GUI.DrawTexture` 铺一张纯色（`fadeColor`，默认纯黑），
**没有 Canvas、没有额外资源**，所以不会跟 UI 的排序打架，也不会因为场景里没 UI 就失效。

### 传送门（Protal）怎么工作

传送门现在只有**一条 Idle 循环动画**：

- 动画来自 `Assets/Art/Portal/portal.aseprite`：Unity 用 Aseprite Importer（Animated Sprite 模式）自动生成
  Frame_0..7、`Idle` Clip、`portal_Controller`（一个 Idle 状态循环播放）和 Root 预制体。
  这些是导入器生成的**只读子资产**，想改动画就回 Aseprite 改源文件并保存（或在 Unity 里复制一份自己的 Clip）。
- `Assets/Prefabs/Protal/Protal.prefab` 由 Root 改出来，组件：
  - `SpriteRenderer`：World 排序层，显示当前帧；
  - `Animator`：Controller = `portal_Controller`（Idle 循环，自动播）；
  - `BoxCollider2D`：**Is Trigger**，只当交互范围，不挡路（门不需要实体碰撞）；
  - `LevelDoor`：`Target Scene Index` 默认 -1（下一关），`Target Scene Name` 留空，`Interact Key` = F，`Cooldown` = 0.5。

```
玩家走进触发区 → 屏幕下方出现 "F 进入下一关"
  → 按 F → LevelDoor.Enter()
  → LevelManager.LoadLevel(目标关) → 黑幕淡出 → 异步加载下一关
  → PlacePlayerAtSpawn() → 找到下一关的 SpawnPoint(LevelSpawn) → 把玩家 Respawn 到那里
  → 黑幕淡入
```

所以**每一关都要有一个 SpawnPoint（预制体 `Level/SpawnPoint.prefab` 自带 `LevelSpawn`）**；
没有的话 LevelManager 会打警告并保留玩家在场景里预置的位置。当前只剩 Level01，Level02/03 已删除。

> 因为 Build Settings 里现在只有 `Level01`（索引 0），第一关传送门的
> `Target Scene Index = -1` 会回到同一个场景（LoadLevel 对同场景直接返回），按 F 暂时不会切关；
> 以后建好第二关并加入 Build Settings 后就会正常切过去。

### 参数

| 参数 | 在哪个组件 | 默认值 | 作用 |
| --- | --- | --- | --- |
| Fade Color | LevelManager | 纯黑 | 转场颜色 |
| Fade Out / In Duration | LevelManager | 0.35 / 0.45 | 淡出、淡入时长（0 = 瞬间切） |
| Target Scene Index | LevelDoor | -1 | Build Settings 索引，**-1 表示"下一关"** |
| Interact Key | LevelDoor | F | 交互键 |
| Prompt | LevelDoor | F   进入下一关 | 提示文字 |
| Face Right | LevelSpawn | true | 出生时朝右还是朝左 |

### 以后手动加第二关 / 第三关（三步）

1. **File → New Scene** 新建场景（或复制 `Assets/Scenes/Level01.unity` 当模板），保存为 `Level02`、`Level03` 等。
2. **File → Build Settings** 里把新场景拖进去（列表顺序 = 关卡号，Level01 = 0、Level02 = 1、Level03 = 2）。
3. 在上一关放一扇传送门（`Prefabs/Protal/Protal.prefab`），`Target Scene Index` 填目标场景索引
   （或留 **-1** = Build Settings 里的"下一个"场景）。

不用写一行代码。想让"最后一关通了回第一关"，把它的 `Target Scene Index` 填 0 即可。

### 自己拼关卡：零件面板（推荐）

不想一个个去 Project 窗口找 Prefab、再拖进 Hierarchy —— 打开零件面板：

**Tools ▸ Pixel Demo ▸ 关卡 ▸ 零件面板（自由拼关卡）**（快捷键 **Ctrl + Shift + L**）

左边挑零件，右边在 Scene 里点着放：

| 操作 | 结果 |
| --- | --- |
| 单击零件格子 | 变成"画笔"，格子四角出现粉框 |
| 在 Scene 视图里点左键 | 在那个位置放一个，**可以连续点、连续放** |
| 双击零件格子 | 直接放到当前视图中心 |
| **Shift** + 点 | 这一次不吸附网格（默认吸附 1/16 单位 = 1 像素） |
| **Esc** | 退出画笔（否则点场景一直在放东西） |

放进去的东西**自动归到对的父节点**（和 `LevelKit` 的归组规则一致，不用手动拖）：

| 零件类别 | 落到哪 |
| --- | --- |
| 机关（弹簧 / 拉杆 / 传送门 / 出生点 / 死亡区） | `Level/Gameplay`（弹簧再进 `Springs`） |
| 平台 / 地面 / 隐形墙 | `Level/Geometry`（平台在 `Platforms`） |
| 装饰道具（图集切出来的 175 个） | `Level/Backdrop` |

面板顶部还有三个数值，放之前先填：

| 选项 | 默认 | 说明 |
| --- | --- | --- |
| 平台宽 / 高 | 4 / 0.5 | 平台和地面的世界尺寸（`SpriteRenderer.size` 和 `BoxCollider2D.size` 一起改） |
| 装饰 sortingOrder | -3 | 比地面（10）小 = 在人物后面。想让它挡在人物前面就调大 |
| 装饰带碰撞体 | 关 | 打开后装饰也有 `BoxCollider2D`（尺寸 = 图大小），可以站上去当实体箱子 |

> 装饰那一栏是**直接扫 `Assets/Art/Sprites/Industrial`** 生成的（现在 175 个）。
> 以后切了新的道具图，丢进这个目录，点面板左上角的 **刷新** 就会出现，不用建 Prefab。

**拼一关的推荐顺序**：铺地面（"地面段"）→ 摆平台 → 放出生点 → 放机关（弹簧 / 拉杆 / 传送门）→ 撒装饰 →
调相机的 `minBounds / maxBounds` → 给传送门填 `Target Scene Index` → **Ctrl + S** → Play 走一遍。

面板底部还有两个省事的按钮和一个清单：

- **新建关卡**：等同菜单里的「新建空白关卡」（相机 + 玩家 + 地面 + 死亡区 + 隐形墙，自动进 Build Settings）
- **复制当前关卡**：把当前关存成一个新 `.unity`（新名字），自动加进 Build Settings 末尾并打开它 ——
  做"第二关改一改当第三关"最快
- **Build Settings 里的关卡**（可折叠）：序号 + 名字 + 打开按钮。**传送门的 `Target Scene Index` 就是这里的序号**

常见坑：

- **装饰没有碰撞是故意的**，只是背景；要能站上去，就勾「带碰撞体」再放。
- **平台的原点在中心**，地面段顶面放在 `y = -2.75` 才能接住玩家（玩家脚底就在这条线上）。
- **隐形墙没有贴图**，放完看不见，只会在 Scene 里显示绿色 `BoxCollider2D` 框。
- **死亡区默认 60 × 1**（比一关还宽），换小关卡要自己改 `BoxCollider2D.Size`。
- 面板只在**非 Play 模式**下能动场景（Play 里点会警告）。

- **一组搭好的东西可以存成模板**：选中它们（比如平台 + 弹簧 + 装饰）→ 直接拖进 `Assets/Prefabs/Props/` 就变成一个 Prefab，
  以后从 Project 窗口重复拖；想原地复制一份就 **Ctrl + D**。
- 面板代码在 `Assets/Editor/Tools/LevelPaletteWindow.cs`（零件名字 / 提示都在 `Rebuild()` 里，想加一句说明就改那里）。

## 四、Prefab 库与目录整理

### 为什么要 Prefab

之前所有东西都是**直接摆在场景里**的裸物体：想再放一个弹簧得手动复制一堆组件，改一个参数得挨个改，
关掉场景就找不回来了。现在能复用的都抽成了 Prefab —— 改一次 Prefab，场景里所有实例一起变。

### 有什么

| Prefab | 内容 | 怎么用 |
| --- | --- | --- |
| `Player.prefab` | 画面 + Rigidbody2D + BoxCollider2D + Animator + `PlayerController` + `DemoHUD` | 每关放一个；参数在 Inspector 里调（移动速度、跳跃、重力…） |
| `CameraRig.prefab` | Camera + `CameraFollow` | 每关一个，`Target` 拖玩家 |
| `Level/Platform.prefab` | Tiled SpriteRenderer + BoxCollider2D | 拖进场景改 `Size` 就是任意长度的地面 / 浮台 |
| `Level/Spring.prefab` | 精灵 + Animator + 实心碰撞 + 顶部 trigger + `SpringPad` + 触发区可视化 | 旋转 Z 决定往哪弹 |
| `Level/Lever.prefab` | 精灵 + Animator + 碰撞 + `LeverInteractable` + 触发区可视化 | 走近按 F |
| `Protal/Protal.prefab` | 门的精灵 + Animator(Idle 循环) + trigger + `LevelDoor` | 按 F 直接切到目标关的 SpawnPoint；填 `Target Scene Index` 决定去哪一关（-1 = 下一关） |
| `Level/KillZone.prefab` | 大 trigger + `KillZone` | 掉下去回出生点 |
| `Level/SpawnPoint.prefab` | 空物体 + `LevelSpawn` | 每关一个 |
| `Props/Prop_*.prefab` | 10 个工业道具（管道、锅炉、机柜、警示牌、吊顶…），**没有碰撞**，纯背景 | **暂时用不到**，就躺在 Project 里；要做布景时直接拖进场景 |

`Props` 这 10 个就是你说的"现在不需要、以后可能会用"的东西：做成 Prefab 之后既不占场景，
也不用担心以后找不到——打开 `Assets/Prefabs/Props` 一眼就能看到它们长什么样（Project 窗口右下角有预览）。

### Hierarchy 长什么样（同类物体只留一个）

场景里不再是一堆平铺的裸物体，`LevelKit` 把它们收成**父节点 + 子节点**（世界坐标一点没变）：

```
Level01
└─ Level                     ← 父节点：这一关的所有东西
   ├─ Main Camera
   ├─ Player
   ├─ Geometry               ← 父节点：地形
   │  ├─ Ground                 （地面只有一条，直接放这里）
   │  ├─ Platforms              ← 子节点：所有平台
   │  │  ├─ Platform_A
   │  │  ├─ Platform_B  …
   │  └─ Walls                  ← 子节点：隐形墙
   │     ├─ Wall_Left
   │     └─ Wall_Right
   ├─ Gameplay               ← 父节点：玩法物件
   │  ├─ Springs                ← 子节点：所有弹簧
   │  │  ├─ Spring_A
   │  │  └─ Spring_B
   │  ├─ Lever_A
   │  ├─ Protal
   │  ├─ KillZone
   │  └─ SpawnPoint
   └─ Backdrop               ← 父节点：纯装饰
      └─ Prop_*（没有碰撞）
```

为什么要多这一层：**同类的都在一个父节点里**，折叠起来只占一行，找东西不用在几十个平级物体里翻；
搬一整套平台/弹簧也只要拖父节点。归类是幂等的，重复跑菜单只会补缺，不会重复套娃。

### 要找零件？去 Project 窗口，Hierarchy 里不再放"空中货架"

想**看着缩略图挑**、还带自动归位/网格吸附的，用上面那节的**零件面板**（Ctrl + Shift + L）。
想直接拖，就照下面的表去 Project 窗口拿。

以前版本在场景 y = 120 的高处放过一个 `Palette` 货架（每种 Prefab 一个 `Kit_` 实例）。
现在**取消了**：场景里只有真正用到的物体，找模板直接看 Project 窗口。

| 想要什么 | 去哪里拿 |
| --- | --- |
| 平台 | `Assets/Prefabs/Level/Platform.prefab` |
| 弹簧 / 拉杆 / 传送门 | `Assets/Prefabs/Level/Spring.prefab`、`Lever.prefab`、`Assets/Prefabs/Protal/Protal.prefab` |
| 死亡区 / 出生点 | `Assets/Prefabs/Level/KillZone.prefab`、`SpawnPoint.prefab` |
| 传送门的动画 | `Assets/Art/Portal/portal.aseprite`（Aseprite 源文件，改完保存由导入器重新生成 Idle Clip / portal_Controller） |
| 主角 / 相机 | `Assets/Prefabs/Player/Player.prefab`、`Assets/Prefabs/Camera/CameraRig.prefab` |
| 10 个备用道具 | `Assets/Prefabs/Props/Prop_*.prefab` |

把 Prefab **从 Project 拖进 Hierarchy**（拖到 `Level/Geometry/Platforms` 这类父节点上，位置就落在那组里），
改位置、改 `Size`、转 Z 就行——拖出来的还是 Prefab 实例，改 Prefab 会一起变。

旧场景里如果还留着那个货架：菜单 **Tools / Pixel Demo / 关卡 / 移除场景里的 Palette 零件架**，
或者直接跑一次「整理当前场景的 Hierarchy」——`LevelKit` 会自动把它删掉（日志：
`[Level] 已移除 Level01 里的 Palette 零件架（空中货架），找零件请用 Project -> Assets/Prefabs。`）。

### 新建一关（三种方式，从省事到自由）

1. **一键生成**：**Tools / Pixel Demo / 关卡 / 新建空白关卡** → 选路径（默认 `Assets/Scenes/NewLevel.unity`）。
   会自动放好 CameraRig + Player + SpawnPoint + 一条 26 单位的地面 + KillZone + 左右隐形墙，
   Hierarchy 已归组，并**自动追加进 Build Settings**。打开就能 Play，剩下的平台/道具从 `Assets/Prefabs/Level` 拖。
2. **复制现有关卡**：Project 里右键 `Assets/Scenes/Level01.unity` → **Duplicate** → 改名 → 打开后删掉不要的、从 Prefabs 拖新的。
3. **从空场景搭**：New Scene → 从 `Assets/Prefabs/` 拖 Player/Player / Camera/CameraRig / Level/Platform / Level/SpawnPoint →
   手动加进 Build Settings（File / Build Settings → Add Open Scenes）。

### 切关后人物消失过？出生点规则

第一关的 `SpawnPoint` 曾经只剩一个空物体（没挂 `LevelSpawn`），切关时找不到真出生点，
程序退而取到了货架上 y = 120 的模板，角色被扔到天上——看起来就是"人物消失了"。现在有三条保险：

- **找出生点**用 `LevelSpawn.FindReal()`：跳过 `Kit_` 开头、挂在 `Palette` 下的对象，跳过未激活的；
  一个都没有就返回 `null`，**角色保持场景里预置的位置**（不会再被搬走）
- **掉出边界**（`KillZone`）同样用 `LevelSpawn.FindReal()`，找不到就只警告、不动角色
- **场景里的 `SpawnPoint` 必须挂 `LevelSpawn` 组件**——`LevelKit` 每次整理时会检查并自动补上
  （日志：`[Level] Level01 的 SpawnPoint 缺 LevelSpawn 组件，已补上。`）

### 以后新建的关卡怎么编辑？（每关都是独立文件）

**每一关都是一个独立的 `.unity` 场景**，Hierarchy 一次只显示**当前打开的那一个**。
现在只剩 `Level01.unity`；以后新建的 Level02 / Level03 同样是独立文件，不在 Level01 的 Hierarchy 里。

打开 / 编辑另一关的三种方式：

| 方式 | 操作 | 说明 |
| --- | --- | --- |
| **直接打开**（最常用） | Project 窗口 → `Assets/Scenes` → **双击** 目标 `.unity` | 会先问要不要保存当前关卡；打开后 Hierarchy 就是那一关的内容 |
| **叠加打开**（两关对照着改） | Project 里 **右键** 目标 `.unity` → **Open Scene Additive** | 两个场景都加载，Hierarchy 里按场景分组显示；只有一个"活动的"（粗体那个），新增的物体进活动场景 |
| **拖进 Hierarchy** | 把目标 `.unity` 从 Project 拖到 Hierarchy | 也是叠加打开，适合把第一关的平台/道具 Ctrl+C 过去 |

改完记得 **Ctrl + S**（叠加模式下想只存一个场景：File → Save Scene，或右键场景标签只存当前那个）。
确认各关都在 Build Settings 里：目前只有 Level01（索引 0）；新建的关卡拖进去后按顺序排 0、1、2…
传送门的 `Target Scene Index` 就是这里的序号（留 -1 就是"下一个"）。

要让新关卡能被传送门跳过去，两件事必做：**加进 Build Settings**（新建空白关卡菜单会自动加；手动新建的拖进去），
**给上一关的传送门实例填对 `Target Scene Index`**（= Build Settings 里的序号，从 0 开始：Level01 = 0、Level02 = 1、Level03 = 2；留 -1 = 下一个）。
另外目标关里要放一个 **SpawnPoint（`Level/SpawnPoint.prefab`）**，否则玩家不会被摆到出生点。

### 整理后的规矩

- **美术** 在 `Assets/Art/`：`Atlas/` 放原始图集，`Sprites/` 放切好的小图（`Industrial/`），门 / 剑气这类**动起来的帧**放 `Assets/Resources/`，**动画** 在 `Assets/Animations/`（按角色 / 弹簧 / 拉杆分文件夹，Controller 单独放 `Controllers/`）。
- **代码** 在 `Assets/Scripts/`，按 `Player / Level / Interaction / Combat / UI / Core` 分；**编辑器脚本** 在 `Assets/Editor/`，按 `Builders / Setup / Inspectors / Import` 分。
- **能被拖进场景的东西** 一律进 `Assets/Prefabs/`。场景里留下的只有"每关独有的摆放"，不该再出现裸的复用物体。
- 新加一个道具（比如以后切的箱子）：丢进 `Assets/Art/`，在场景里搭好 → 拖到 `Assets/Prefabs/Props/` → 删掉场景里那份（或者留着当实例）。
- 所有移动都是 `AssetDatabase.MoveAsset`，**GUID 不变**，所以场景 / 动画 / Prefab 里的引用不会断。

## 五、Animator 状态机长什么样

```
Any State ──trigger Attack──────► Attack         （鼠标左键）
Any State ──trigger RemoteAttack──► RemoteAttack   （鼠标右键）

Idle ──Speed>0.1──► Run            Run ──Speed<0.1──► Idle
Idle ──!Grounded & vy>0.05──► Jump
Idle ──!Grounded & vy<0.05──► Fall
Run  ──!Grounded & vy>0.05──► Jump
Run  ──!Grounded & vy<0.05──► Fall
Jump ──vy<0.05──► Fall              （到顶点自动切下落）
Fall ──Grounded & Speed<0.1──► Idle
Fall ──Grounded & Speed>0.1──► Run
RemoteAttack ──exitTime 0.95 & Speed>0.1──► Run / ──exitTime 0.95──► Idle
Attack       ──exitTime 0.95 & Speed>0.1──► Run / ──exitTime 0.95──► Idle
```

参数（5 个）：

| 参数 | 类型 | 谁在写 |
| --- | --- | --- |
| `Speed` | Float | PlayerController，= `abs(rb.velocity.x)` |
| `Grounded` | Bool | PlayerController，由碰撞法线算出来 |
| `VerticalSpeed` | Float | PlayerController，= `rb.velocity.y` |
| `Attack` | Trigger | PlayerController（鼠标左键 / J / Z） |
| `RemoteAttack` | Trigger | PlayerController（鼠标右键 / K / X） |

**想加"受击""冲刺""二段跳"？** 在 Animator 窗口里加一个 State 和几条 Transition，
再在 `PlayerController` 里 `SetTrigger` 一下就行，不用碰动画代码。

## 六、剑气（Sword Qi）

RemoteAttack **播到最后一帧时**（`normalizedTime >= swordQiFireNormalized`，默认 0.8），
`PlayerController.FireSwordQi()` 在角色手部位置生成一发剑气，朝角色朝向直线飞出，
**贴图随飞行距离切换**，越远越"散"、越大、越淡，飞满 6.4 单位自动销毁。

> 现在 `RemoteAttack.anim` 是 5 fps、5 个关键帧（0 / 0.2 / 0.4 / 0.6 / 0.8 秒），stopTime 1.0，
> 所以 0.8 之后看到的就是最后一帧；状态在 0.95 处退出，0.8–0.95 有约 0.15 秒的窗口。
> 如果以后重跑生成器（14 fps、0.286 秒），0.8 依然正好落在最后一帧上，不用改阈值。
> 想让它更早出现，把 `Sword Qi Fire Normalized` 调小；调到 0 就是起手帧。

| 参数（`SwordQiProjectile`） | 默认 | 作用 |
| --- | --- | --- |
| `stageDistance` | 1.6 | 每段贴图持续飞多远（世界单位） |
| `speed` | 15 | 飞行速度（单位/秒），6.4 单位约飞 0.43 秒 |
| `maxDistance` | 6.4 | 总射程，到了就销毁 |
| `startScale` / `endScale` | 1.0 / 1.8 | 越远放大，让"散开的碎点"也能看见 |
| `fadeStart` | 0.85 | 飞到 85% 射程后开始淡出 |
| `sortingOrder` | 30 | 画在角色（20）前面 |

发射时机（`PlayerController`）：`Sword Qi Fire Normalized` 默认 **0.8**（最后一帧）。
掉帧错过窗口时，会在切出 RemoteAttack 的那一帧补放；如果状态根本没切进来（被别的 trigger 打断），
0.3 秒后放弃这一发。

帧序：

| 距离 | 贴图 | 观感 |
| --- | --- | --- |
| 0 – 1.6 | `swordQi_01` | 完整的月牙 + 粉色刃光 |
| 1.6 – 3.2 | `swordQi_02` | 月牙开始散 |
| 3.2 – 4.8 | `swordQi_03` | 只剩几段碎光 |
| 4.8 – 6.4 | `swordQi_04` | 零星像素，淡出消失 |

想改手感：选中场景里生成的剑气是改不到的（运行时临时对象），直接改
`Assets/Scripts/Combat/SwordQiProjectile.cs` 里的字段默认值即可；
也可以在 `PlayerController` 的 Inspector 里关掉 `Spawn Sword Qi`、
调 `Sword Qi Offset X/Y`（发射点相对脚底的位置）。

> 以后要做"剑气打中敌人"：给剑气加 `BoxCollider2D (isTrigger)` + `Rigidbody2D (Kinematic)`，
> 在 `OnTriggerEnter2D` 里判断 Layer 即可，飞行逻辑不用动。

## 七、弹簧（Spring Pad）

图集里只有 `spring01`（顶盖压到底）和 `spring02`（顶盖弹起、中间带火花）两帧。
我把这两帧拆成"箱体 / 顶盖"两个部件重新组合，补成 6 帧：

| 帧 | 顶盖位置 | 说明 |
| --- | --- | --- |
| `spring_01` | 0 | 静止，顶盖压在箱体上 |
| `spring_02` | -1px | 压扁（踩下去的那一下） |
| `spring_03` | +4px | 弹起，中间露出连杆 |
| `spring_04` | +5px | 顶点，直接用你原来的 `spring02`（带火花） |
| `spring_05` | +3px | 回落 |
| `spring_06` | +1px | 快归位 |

画布统一 17×21、pivot 在**底边中点**，播放 24fps（整个弹射约 0.25 秒）；
`SpringIdle` 就是第 1 帧。文件在 `Assets/Resources/Spring/spring_01..06.png`。

### 怎么工作

- 弹簧物体上挂了**两个 BoxCollider2D**：一个是实心本体（玩家能站在上面），
  另一个是盖在**顶部**外面的 trigger。踩进 trigger 就调 `PlayerController.Launch()`。
- 弹射方向**只看弹簧自己的 `transform.up`**，不看世界坐标：
  竖直放就往天上弹，Z 旋转 90° 就往水平弹，转 45° 就斜着弹。
- `Launch(direction, speed)` 把速度直接设成 `direction * speed`，然后在
  `launchControlLock`（0.25 秒）之内不接管水平速度 —— 否则横向弹射会在一两帧内
  被"走路速度"盖掉。这 0.25 秒里也不做"短按跳更矮"的重力处理，不然弹射高度会被吃掉一半。
- 站在弹簧上不会每帧疯狂弹：只有"正在往弹簧里掉"（速度在 `-up` 方向）才会重新触发，
  而且有 `cooldown`。

| 参数 | 在哪个脚本 | 默认值 | 作用 |
| --- | --- | --- | --- |
| Launch Speed | SpringPad | 15 | 弹射速度，15 大约 2.5 个身位 |
| Cooldown | SpringPad | 0.25 | 两次弹射的最短间隔 |
| Launch Control Lock | PlayerController | 0.25 | 弹出去多久之内不接管水平移动 |

### 关卡里的两个演示弹簧

- `Spring_A`：地面 `(-1.2, -2.75)`，Z 旋转 0 → **往上**弹。
- `Spring_B`：地面 `(3.4, -2.25)`，Z 旋转 90° → 顶部朝左，碰到会被**往左**弹（横放的效果）。

不想要就删掉；想试"斜着弹"，把 Z 旋转改成 30~45° 再进 Play 看方向怎么变。

### 自己摆一个

1. 菜单 **Tools / Pixel Demo / 把弹簧放进关卡**：补齐这两个演示弹簧（已有的不覆盖）。
2. 或者直接复制场景里的 `Spring_A`，改位置 / 旋转即可，组件是通用的。
3. 改了帧想重新生成动画：**Tools / Pixel Demo / 重建弹簧动画**。

## 八、拉杆与交互（Interaction）

### 美术：5 帧正好是一个来回

图集里切的 `pull_rod01..05`（都导出成 `Assets/Resources/Lever/lever_01..05.png`，pivot 在底边中点）：

| 帧 | 图集 rect (x, y, w, h) | 姿态 |
| --- | --- | --- |
| lever_01 | 80, 368, 16, 11 | 向右倾（初始） |
| lever_02 | 97, 368, 14, 12 | 稍微回正 |
| lever_03 | 115, 368, 10, 14 | 竖直（最高点） |
| lever_04 | 129, 368, 14, 12 | 向左倾 |
| lever_05 | 144, 368, 16, 11 | 向左更多（01 的镜像，终点） |

01→05 是一整段「推过去」，05→01 反过来就是「拉回来」，所以 **一套帧能做两个方向的动画**。

**锚点是「底边中点」，而且底座在动画里一动不动**：5 张切片在图集里共用同一条底边（y = 368，底行就是图集第 143 行），
导出时又统一放到了 **16 × 14 的画布、底边对齐、水平按底座居中**，所以 5 帧的底部 3 行是逐像素一样的。
pivot 固定 (0.5, 0) 之后，动画里变动的只有杆子，底座既不上下跳也不左右漂——这正是切片时保住的那个点。

![拉杆 5 帧：底座不动，只有杆子在摆](SpriteSheet_Catalog/lever_frames_fixed.png)

### 状态机（`Assets/Animations/Lever.controller`）

```
                 Pull (trigger)
   AnyState ─────────────────► Pulling ──exitTime 1──► Down  (loop)
   AnyState ─────────────────► Returning ──exitTime 1──► Up   (loop, default)
                 Return (trigger)
```

- 4 个状态：`Up`（默认，播 lever_01）、`Pulling`（01→05，20fps，播完停在 05）、`Down`（停在 lever_05）、`Returning`（05→01）。
- 2 个参数：`Pull`、`Return`，都是 **Trigger**。
- 4 条过渡：AnyState→Pulling / AnyState→Returning（0.02s，`canTransitionToSelf = false`，连点不会打断）；Pulling→Down / Returning→Up（`exitTime = 1`，播完自动接上静止循环）。
- Clip 都是真的 .anim 资产，可以在 Animation 窗口里直接改；菜单 **Tools / Pixel Demo / 重建拉杆动画** 会原地重建（GUID 不变，场景里的引用不会断）。

### 交互是怎么触发的

1. 玩家走进拉杆的 **trigger BoxCollider2D**（1.5 × 1.2，中心在底面上方 0.6）→ `LeverInteractable` 记下「玩家在范围内」。
2. 屏幕下方弹出提示 `F   拉下拉杆`（HUD 每帧读 `LeverInteractable.ActivePrompt`，范围内有拉杆才显示）。
3. 按 **F** 且过了 `cooldown`（0.4s）→ 调 `Interact()`：
   - 角色先转身面向拉杆（`PlayerController.FaceTowards`）；
   - 播一次近战 **Attack** 动画（`PlayerController.PlayAttack()`，同时锁 0.28s 移动）；
   - 拉杆 `animator.SetTrigger(Pull / Return)` 摆到另一侧；
   - `isPulled` 取反。
4. `Toggle = false` 时只允许拉下、不允许推回（适合「一次性开关」）。

### 参数表

| 参数 | 在哪个组件 | 默认值 | 作用 |
| --- | --- | --- | --- |
| Interact Key | LeverInteractable | F | 交互键，可换 |
| Prompt | LeverInteractable | F   拉下拉杆 | HUD 显示的文字 |
| Cooldown | LeverInteractable | 0.4 | 两次交互的最短间隔，防连按 |
| Toggle | LeverInteractable | true | 关掉就变成一次性开关 |
| Pull / Return Trigger | LeverInteractable | Pull / Return | 对应 Animator 里的 Trigger 名 |
| Zone Size / Offset | 拉杆上的 trigger BoxCollider2D | (1.5, 1.2) / (0, 0.6) | 交互范围有多大 |

### 触发范围可视化（开发者工具，`InteractionZoneVisual`）

这个粉色框是**开发者工具**，不是游戏内容：正常游玩时默认不画，只在调试关卡的时候打开。
它画的是**真实的 trigger 范围**（运行时渲染，不只是 Scene 视图里的 Gizmos），用来核对"判定区到底多大、有没有摆偏"。

三种打开方式，按需要选：

| 方式 | 怎么用 | 适合 |
| --- | --- | --- |
| 开发模式 | 菜单 **Tools / Pixel Demo / 开发工具 / 显示交互范围（开发模式）**，或 Play 中按 **F1** | 想一次看全场所有触发区 |
| Show In Play Mode | 单个物体 Inspector 里勾上，只影响这一个 | 只想调某个拉杆 / 弹簧 |
| 都不勾 | 选中物体，Scene 视图里就有 Gizmos 线框 | 摆位置、拖数值的时候 |

**数值可以在 Inspector 里直接改**：选中带 `InteractionZoneVisual` 的物体，Inspector 下方多出一栏
「触发区（= BoxCollider2D）」——

- `Size (单位)` / `Offset (单位)`：直接写回那个 trigger 碰撞体，带 Undo（Ctrl+Z 可撤回）。
- 旁边同步显示换算后的**像素尺寸**（×16）和世界尺寸，方便对着 16 PPU 的格子调。
- 还有「是否 Trigger」「当前是否显示中」的提示，以及两个按钮：**选中这个 Collider**、**Play 时显示：开/关**。

实现细节：用 4 条 1×1 的白色运行时 Sprite 拼出上下左右四条边，`localScale` 直接按**像素**算
（1 像素 = 1/16 世界单位），所以边框永远是 1 像素粗，不会因为相机缩放糊掉。
`zone` 留空会自动找本物体第一个 `isTrigger` 的 Collider2D；Size/Offset 改了下一帧就跟上。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| Zone | 自动 | 要可视化的 trigger |
| Color | (1, 0.31, 0.47, 0.85) 粉 | 框的颜色 |
| Thickness Pixels | 1 | 线宽（像素） |
| Sorting Order | 45 | 画在最上层（角色是 20） |
| Visible | true | 关掉就只留 Gizmos |
| Show In Play Mode | **false** | 勾上 = 正常 Play 也一直显示（正式发布记得别勾） |

开发模式开关存在 `EditorPrefs`（key `PixelDemo.DevMode`），重启 Unity 也记得住；
组件上的 `Show In Play Mode` 是跟着场景 / 预制体保存的，管的是"这一个物体要不要一直显示"。

### 触发区都调小了

| | 上一版 | 现在 |
| --- | --- | --- |
| 弹簧触发区 | (1.3, 0.5)，offset (0, 1.25) | **(0.9, 0.4)，offset (0, 1.15)** |
| 拉杆交互区 | — | (1.5, 1.2)，offset (0, 0.6) |

弹簧之前站偏一点就弹、人从旁边过也会被弹；缩小之后要**真的踩到顶部**才触发。
预览图：`SpriteSheet_Catalog/lever_preview.png`（上半张是拉杆交互框，下半张是弹簧触发区的新旧对比）。以后从零重建弹簧（**Tools / Pixel Demo / 把弹簧放进关卡**）也会用新尺寸，并自动挂上可视化。

### 自己再加一个可交互物

1. 建个物体，挂 SpriteRenderer + Animator + 一个 `isTrigger` 的 BoxCollider2D（大小 = 你想要的范围）。
2. 挂 `InteractionZoneVisual`，把 Zone 指到那个 trigger 上。
3. 交互逻辑照抄 `LeverInteractable.cs`：范围进出维护 `playerInRange`，按 F 时做事。做宝箱就把「播 Pull 动画」换成「播开盖动画 + 生成道具」。

## 九、接到 Visual Studio 2026

本机装的是 **Visual Studio 2026（VS 18）Community**，路径 `C:\Program Files\Microsoft Visual Studio\18\Community`；
**Visual Studio Tools for Unity 已装**（`Common7\IDE\Extensions\Microsoft Visual Studio Tools for Unity\SyntaxTree.VisualStudio.Unity.dll` 存在，所以能 attach 调试）。
Unity 这边用的是 `com.unity.ide.visualstudio` **2.0.28**（从 2.0.22 升上来的，原因见下面「一开始打不开」那节；
`Packages/packages-lock.json` 里已经是 2.0.28，`Library/PackageCache` 里也能看到 `com.unity.ide.visualstudio@2.0.28`）。

### 一次性验证

编译完成后 Console 里已经出现过这些（也可以从菜单 **Tools / Pixel Demo / VS / 连接 Visual Studio 2026** 手动跑）：

```
[PixelDemo][VS] Unity 2022.3.62f3c1
[PixelDemo][VS] 当前 External Script Editor：C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\devenv.exe
[PixelDemo][VS] 找到 Visual Studio：C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\devenv.exe
[PixelDemo][VS] 已经指向 VS 2026，不需要改
[PixelDemo][VS] 已请求重新生成 .sln / .csproj
[PixelDemo][VS] 工程文件状态：My project.sln / 2 个 .csproj / Assembly-CSharp LangVersion=9.0
```

（如果之前 External Script Editor 不是 VS，会多一行"**已把 External Script Editor 设为 VS 2026**"。）

### 一开始打不开（Unknown error）的原因：包版本太老，已修

原来装的是 `com.unity.ide.visualstudio 2.0.22`——**2023 年 10 月**的版本，那时候还没有 VS 2026。
它的版本表只写到 VS 2022（17.x），打开工程靠一个老的 COM 桥 `Editor/COMIntegration/Release/COMIntegration.exe`，
在 VS 2026（18.x）上会失败，Unity 那边只会弹一句 **"Opening file failed / Unknown error"**，没有更多信息。

官方 changelog（[Visual Studio Editor 2.0 changelog](https://docs.unity3d.com/Packages/com.unity.ide.visualstudio@2.0/changelog/CHANGELOG.html)）能对上：

| 版本 | 日期 | 和这件事相关的改动 |
| --- | --- | --- |
| 2.0.22 | 2023-10-03 | 当前装着的版本，早于 VS 2026 |
| 2.0.24 | 2025-09-04 | **VS Code 和 Visual Studio 2026 默认改用 SDK-Style 工程** |
| 2.0.27 | 2026-01-20 | 修了 VS 集成"**等待解决方案真正打开**"的问题 |
| 2.0.28 | 2026-05-26 | 最新；`WindowsVersionTable` 里已经有 **`new VersionPair(18, 0, 14, 0)`**，即明确认识 VS 2026 |

**改动**：`Packages/manifest.json` 里 `com.unity.ide.visualstudio` 从 `2.0.22` 升到 **`2.0.28`**。
切回 Unity 时 Package Manager 会自动下载（约 870 KB，国内 `packages.unity.cn` 上有这个版本），然后重编译、重新生成工程文件。
之后 **Assets / Open C# Project** 和双击脚本应该就正常了。

- 升级后如果反而出问题（比如网络拿不到包）：把 manifest 改回 `2.0.22` 即可，其余文件不受影响。
- 升级会重新生成 `.sln` / `.csproj`（可能变成 SDK-Style，甚至出现 `.slnx`），旧的 `.sln` 被覆盖是正常的。

### 三条兜底路径（升级没生效时按顺序试）

1. **Tools / Pixel Demo / VS / 直接启动 VS 并打开解决方案（绕开 Unity 的桥）**：
   不走 Unity 的 COM 桥，直接 `Process.Start(devenv, "My project.sln")`，最直接，也不受包版本影响。
2. **Tools / Pixel Demo / VS / 在资源管理器里打开工程根目录**：在资源管理器里**双击 `My project.sln`**。
3. 手动：VS 菜单 **文件 → 打开 → 项目/解决方案（Ctrl+Shift+O）**，
   在"文件名"栏直接粘贴完整路径 `D:\Unity_learn\My project\My project.sln` 回车
   （VS 2026 的起始页现在默认是"打开文件夹"，在里面翻目录容易找不到 .sln，用路径最稳）。

还有 **Tools / Pixel Demo / VS / 检查 VS 与工程文件（诊断）**，会把下面这些打到 Console：
devenv 的 ProductVersion、sln 是否存在/多大、sln 里声明的项目数、每个 csproj 的 ProjectGuid / TargetFrameworkVersion / LangVersion。
出问题时先跑这个，把 Console 里那几行发我就能定位。

### 日常流程

1. 双击工程根目录的 `My project.sln`；或者用 Unity 菜单 **Assets / Open C# Project**（会用刚才设好的 VS 打开）。
2. 在 VS 里改脚本 → 保存 → 切回 Unity，它会自动重新编译。
3. 调试：先 Play，再在 VS 里 **调试 / 附加到 Unity**（或直接点 VS 的附加按钮选 Unity 进程），
   就能在 `PlayerController` 里打断点、看 `body.velocity`、单步走跳跃逻辑。这条靠的就是上面那个 VSTU 插件。
4. 新加了脚本但 VS 里搜不到：**Tools / Pixel Demo / VS / 重新生成解决方案**。

### 关于 LangVersion（VS 里如果出现"语法不支持"的红线，看这里）

VS 2026 是 18.x，比旧包 `com.unity.ide.visualstudio 2.0.22` 里那张版本表（只到 VS 2022 / 17.4）还新。
看过这个包的源码后确认：它生成 csproj 时算的是 **`min(VS 支持的 C# 版本, 当前 Unity 支持的 C# 版本)`**
（`ProjectGeneration.cs` 里的 `GetLangVersion`）——

- VS 2026 命中表里第一行 `17.4 → C# 11`，所以 VS 侧支持 11.0；
- Unity 2022.3 自己是 C# 9.0；
- 取小的那个 → 生成 `<LangVersion>9.0</LangVersion>`，**正好和 Unity 实际编译用的一致，不会报红，也不用额外打补丁**。
  我一开始以为它会掉到 7.0，写了个 `OnGeneratedCSProject` 钩子去兜，实测多余，已经删掉了。

只有一种情况需要管：如果 csproj 里出现 `<LangVersion>7.0</LangVersion>`，说明 Unity **没扫到 VS**、
落到了兜底值。这时先 **Tools / Pixel Demo / VS / 打印当前设置** 看它找到了什么路径，
确认没问题就 **重新生成解决方案**，然后**关掉 VS 重新打开 `.sln`**（VS 只在打开工程时读 LangVersion）。

> ⚠️ `.csproj` / `.sln` 是 Unity 自动生成的，**不要手改**，下次生成就覆盖了。
> 真要加编译选项，写 `Assets/Editor` 下的 `AssetPostprocessor` 钩子（`OnGeneratedCSProject`）。

## 十、这一版和上一版的区别

| | 上一版（已删除） | 这一版 |
| --- | --- | --- |
| 视角 | 俯视（星露谷式） | 横版（空洞骑士式） |
| 移动 | 上下左右自由走 | 左右 + 重力 + 跳跃 |
| 动画 | `FrameAnimator` 自己按帧号切图 | Animation Clip + Animator 状态机 |
| 状态 | 自定义 `PlayerState` 类 | Animator 里的 State / Transition |
| 手感 | 无 | coyote time、跳跃缓冲、短按矮跳、下落加速 |
| 工程组织 | 全部平铺在场景里 | 按用途分目录 + **Prefab 库**（可复用物 / 背景道具） |
| 关卡 | 一张场景 | **关卡制**：Build Settings 索引 = 关卡号，传送门（Idle 循环 + 按 F 直接切关）+ 黑幕转场 + SpawnPoint 出生点 |

## 十一、接下来可以做的（按优先级）

0. **把关卡内容补起来**：`Level02` / `Level03` 已删除，先完善 `Level01`；
    以后要加关就从 `Assets/Scenes` 手动新建，按「三、关卡制」的三步加入 Build Settings 和传送门。
   换关逻辑已经跑通，加关卡不需要写代码。
1. **补跳跃/下落帧**：现在 Jump/Fall 复用了 run 的两帧，是占位。等美术出了
   jump_up / jump_apex / fall / land 四组帧，放进 `Resources/Player/jump`、`fall`
   重新跑一次生成器就会自动更新 Clip。
2. **攻击判定**：在 Attack 状态里挂 `Animation Event`，在事件里 `Physics2D.OverlapBox`
   打一次伤害窗口 —— 这是 Unity 里做攻击帧的标准做法。剑气同理，可以给
   `RemoteAttack.anim` 第 1 帧挂事件直接调 `PlayerController.FireSwordQi()`，比按状态名轮询更"正统"。
3. **Pixel Perfect Camera**：项目已装 `com.unity.2d.pixel-perfect`，给 Main Camera 加
   `PixelPerfectCamera` 组件，Assets PPU 设 16、参考分辨率 320x180。
4. **URP + 2D Light**：现在是 Built-in 管线，没有 2D 光照。要做空洞骑士那种氛围光，
   得先装 URP 再升级材质。
