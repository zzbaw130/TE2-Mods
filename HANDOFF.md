# The Escapists 2 模组开发交接

更新日期：2026-11-30（Asia/Shanghai）。面向后续新会话、新模组开发；不依赖聊天历史。

## 1. 先确认工作位置

| 位置 | 用途 |
| --- | --- |
| `D:\Escapists2Mod` | **Git 源码仓库，最终源码以此处为准** |
| `D:\SteamLibrary\steamapps\common\The Escapists 2` | 游戏目录，也是当前 Codex 项目的默认工作目录 |
| 游戏目录下 `_mod_work` | 可写实验区、源码镜像、测试日志和资源解析缓存；不是 Git 仓库 |
| 仓库下 `_decompiled\Assembly-CSharp\Assembly-CSharp` | 当前游戏反编译的 C#，仅为本机缓存，不入 Git |
| 仓库下 `tools\dnSpy\dnSpy.Console.exe` | 本机反编译工具，不入 Git |
| 游戏目录下 `BepInEx\plugins` | 实际加载的插件 DLL |
| 游戏目录下 `_mod_backups` / `_mod_releases` | 安装前备份 / 可分发 ZIP，不入源码提交 |
| 仓库下 `_backup` | 源码修改前的本机备份，不入 Git |

开始时读本文件、两份 README、`git status --short`，再定位本次需求的代码。早期雏形有很多错误，不应直接照搬；涉及原版行为，以实际游戏 DLL、资源和调用链为依据。不要把 `_stage`、旧 ZIP 或 `_mod_work` 中的旧副本当作最新源码。

当前 Codex 沙箱默认只允许写游戏目录。编辑/编译 `D:\Escapists2Mod`、写 Git 索引和提交需要相应提权工具权限；这是工作区边界，不是需要反复询问用户的产品审批。也可以先在 `_mod_work` 修改验证，再同步回源码仓库。Windows 文件操作使用同一 PowerShell，明确路径，先备份再移动或替换。

## 2. 当前可续用的基线

* `src\TE2_Qol`：**1.18.4**。容量和存档兼容、房主控制的联机参数、储物 UI、制作/物品详情、多级 tooltip、NPC 口袋、物品追踪；背包 HUD 常显、多 tab 左键优化也属于此插件。
* `src\te2_KeyboardTweak`：**1.0.7**。上下文改键、随身界面移动、键鼠焦点、右键使用/长按丢弃、地图键鼠操作、名称常显和滚轮缩放。
* 两插件可以独立加载，KeyboardTweak 不引用 QoL 程序集。其改绑主操作通过可选的 `StorageUiAccess.Primary` 接口调用 QoL 的储物行为；没有 QoL 时保留原版操作。
* 配置：`BepInEx\config\te2qol.cfg`、`te2_KeyboardTweak.cfg`、`te2_keyboardbindings.cfg`。保留旧值和迁移逻辑，不把个人配置打包发布。
* 当前安装包：`_mod_releases\TE2_Qol-1.18.4.zip`、`te2_KeyboardTweak-1.0.7.zip`，都包含 `BepInEx` 顶层目录。

最近的修复已编译并安装，但**没有自动启动游戏实测**。NPC 交易/默认口袋、最新地图提示，以及追踪掉帧的实际改善，需要用户在游戏中复测。不要把离线检查通过写成实机或联机验证通过。

## 3. 新建独立模组的方法

当前环境：Windows、Unity **5.5**、旧 Mono/CLR；BepInEx **5.4.21 x86**，HarmonyX 由本机 `BepInEx\core\0Harmony.dll` 提供。游戏插件项目目标 **net35**，`LangVersion=7.3`；测试项目使用 **net10.0**。测试项目目前有本机绝对 HintPath，换机器时也需调整，生产项目的 GameDir 覆盖不会自动修改测试引用。测试能在现代 .NET 运行，不代表插件可以改成现代 .NET。

1. 在 `src\te2_新名字` 新建项目，复制现有 KeyboardTweak 的 `.csproj` 作为构建模板，修改 `AssemblyName`、`RootNamespace`，不要复制其所有功能源文件。
2. 使用唯一 `BepInPlugin` ID、名称和版本，例如 ID/名称都为 `te2_NewMod`。不要把用户名写进角色背包或工作台标题；显示名应来自当前角色。
3. 普通配置优先使用 `BaseUnityPlugin.Config.Bind`，文件名由插件 ID 决定。若安装 QoL，`ModSettingsCatalog` 会自动枚举其他已加载 BepInEx 插件的配置并分组显示；无需为每个新插件重写设置界面。
4. 配置说明、范围、默认值在插件内声明。通用设置 UI 支持 `ConfigDescription.Tags` 中的 `KeyValuePair<string, object>("RecommendedValue", 值)` 作为推荐预设元数据，参见 KeyboardTweak 的滚轮配置。
5. 优先复用原版方法、事件、UI 和网络请求。新功能不要默认塞进 QoL 或 KeyboardTweak；先判断其归属，保持独立模组边界。

项目中的 `GameDir` 默认是本机游戏路径，也可以在构建时用 `-p:GameDir="实际游戏目录"` 覆盖。引用游戏程序集时保留 `<Private>false</Private>`，避免复制游戏 DLL 到输出和发布包。

常用引用：

| 程序集 | 位置/用途 |
| --- | --- |
| `BepInEx.dll`, `0Harmony.dll` | `BepInEx\core`；插件入口和补丁 |
| `Assembly-CSharp.dll` | `TheEscapists2_Data\Managed`；原版游戏 API |
| `UnityEngine.dll`, `UnityEngine.UI.dll` | 同上；Unity 5.5 UI/API |
| `Rewired_Core.dll` | 同上；按键动作与控制器映射 |
| `Photon3Unity3D.dll` | 同上；用到联机接口时需要 |

一个可编译的入口轮廓（实现功能后再调用 `Apply` 注册对应补丁类）：

```csharp
using System;
using BepInEx;
using HarmonyLib;

namespace TE2_NewMod
{
    [BepInPlugin(Id, "te2_NewMod", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "te2_NewMod", Version = "1.0.0";
        private Harmony _harmony;
        private void Awake()
        {
            _harmony = new Harmony(Id);
            // Apply(typeof(实际补丁类));
            Logger.LogInfo("te2_NewMod " + Version + " loaded");
        }
        private void Apply(Type patchType)
        {
            var result = _harmony.CreateClassProcessor(patchType, true).Patch();
            if (result == null || result.Count == 0)
                throw new InvalidOperationException("No patches: " + patchType.Name);
            Logger.LogInfo(patchType.Name + ": " + result.Count + " targets");
        }
        private void OnDestroy()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
        }
    }
}
```

**必须检查补丁实际注册数量。** 本机 Harmony 的默认 `CreateClassProcessor(type)` 会静默跳过只有方法级 `[HarmonyPatch]`、没有类级标注的类，甚至能正常输出“插件已加载”。KeyboardTweak 曾因此整套功能都未生效。新代码使用显式 `true` 重载并检查返回结果；也要检查方法名、重载、参数名、Prefix 的返回语义。

## 4. 如何定位原版实现

先搜已有反编译文件和当前代码，使用 `rg` / `rg --files`，只读目标调用链，不反复全量反编译。需要补充反编译时：

```powershell
$game = 'D:\SteamLibrary\steamapps\common\The Escapists 2'
$dnSpy = 'D:\Escapists2Mod\tools\dnSpy\dnSpy.Console.exe'
& $dnSpy --no-color -t MainMap "$game\TheEscapists2_Data\Managed\Assembly-CSharp.dll" |
    Set-Content "$game\_mod_work\MainMap.native.cs"
```

`-t` 指定类型，`--md` 指定元数据成员，`-o` 指定输出目录；用 `--help` 核对本机版本。查清：谁调用、何时调用、是否每帧、谁拥有数据、是否走 RPC、存档怎样恢复。Harmony 补丁字符串要对着实际 DLL 校验，不能凭名称猜测。

UI 字符串、图标和布局还在序列化资源里，不只在 C#。常见位置是 `TheEscapists2_Data\resources.assets` 和 `StreamingAssets\Windows\AssetBundles` 中的 UnityFS 包（例如 `ingamemenus`）。本仓库的 `scripts\unity-assets` 保存了现有轻量解析脚本：

* `unpack-unity.cjs`：解出当前 UnityFS 包的序列化文件，支持本游戏使用的未压缩/LZ4 块。
* `inspect-unity.cjs`：读取本游戏序列化对象索引、外部引用、GameObject、RectTransform；导出 `open/str/ptr/gameObject/transform`。

这些是针对本机 Unity 5.5 资源格式的工具，不是通用 Unity 解析器。保持原资源只读，输出到 `_mod_work\assets`。本机现有缓存包括 `global`、`frontend`、`ingamemenus` 和地图资源，相关一次性审计脚本也在 `_mod_work`。

若有 Node CLI，可直接运行 CJS。当前 shell 的 Node 不一定在 PATH；有 Node REPL 工具时可这样读取对象：

```javascript
var {createRequire} = await import('node:module');
var req = createRequire('D:/Escapists2Mod/scripts/unity-assets/entry.cjs');
var u = req('./inspect-unity.cjs');
var a = u.open('D:/SteamLibrary/steamapps/common/The Escapists 2/TheEscapists2_Data/resources.assets');
// 只输出所需对象、引用和字段，不整份打印二进制。
```

提取包可用 `node unpack-unity.cjs <包路径> <输出目录>`；Node REPL 中使用 `req('./unpack-unity.cjs').unpack(包路径, 输出目录)`，不需要 eval 或动态代码生成。不要把游戏程序集、原版资源、dnSpy 或个人存档提交到 Git。

## 5. 现有源码的导航

| 需求 | 主要入口 |
| --- | --- |
| 配置页、折叠、说明、预设 | QoL `ModSettings.cs`、`QoLMenuPage.cs`、`ModTab.cs` |
| 容量、房主同步、存档保护 | `SessionSettings`、`MultiplayerSession/Patches`、`PlayerContainerCapacity`、`InventorySnapshotBackup` |
| 背包/工作台布局 | `InventoryPaging`、`HudPaging`、`DeskLayout`、`DeskPageLayout`、`NativeInventoryPanels` |
| 制作材料及多级 tooltip | `CraftIngredientNames`、`ItemTooltipDetails/Placement/Transition`、`ItemSpecificDetails` |
| NPC 聊天/交易/口袋 | `NpcInspectionPatches`、`NativePocketPreview`、`NpcPagePolicy`；原版 `TalkInteraction`、`CharacterInventoryInteraction` |
| 物品追踪 | `DeskItemTracker`、`DeskContentIndex`、`NpcInventoryIndex`、`TrackingTopology`、`ItemTrackingPin` |
| 按键编辑和生效 | Keyboard `BindingEditor/Catalog/Policy/Store/Runtime`、`NativeMapFactory` |
| 按键提示和焦点 | `BindingPromptPatches`、`MapTextPolicy/Patches`、`KeyboardFocusPatches` |
| 地图名称/滚轮 | Keyboard `MapNameControls/State/Layout`、`MapControls`、`WheelSettingsMigration` |
| 右键使用/丢弃 | Keyboard `HudItemActions/Use`、`HudClickPolicy`、`InventoryDiscardInput/Policy`、`MenuDiscardPatches` |
| HUD 常显 / 多 tab 转移 | QoL `HudVisibilityPatches`、`DeskLeftClick/DeskClickRoute`、`StorageUiAccess` |

## 6. UI 和输入的已知陷阱

* 不用 `+3` 等屏幕像素补丁修对齐。用实际 RectTransform、父级坐标、格子大小、原生间距和边框资源推导位置。转换坐标时考虑 Canvas、分屏、世界缩放和屏幕边界。
* 克隆原生界面时，在不可见 staging 父节点下创建，复制布局后再启用；重绑按钮事件，不保留源页面的错误回调。不要每次切页重新初始化整页，否则会重播动画。
* 每页自身也可能有 `TabSplitter`。新增 NPC 口袋页曾复用搜身页的第二标签开口，看起来像礼物标签仍置顶；现在按实际标签序号复用原生页面背景。不能只改按钮 sibling 顺序。
* tooltip 置于合适 SafeZone 浮层，保持世界缩放、避开源单元格并裁到屏内。名称文字不触发下级 tooltip，只有物品格触发；鼠标仍在父格、对应 tooltip 或有效转移走廊时保留，无关闭延迟。嵌套框使用实际生成位置判断走廊。
* 制作材料的子 tooltip 以**所选材料格**右下角计算，保留 25% 重叠入口；不是以整个蓝色配方 tooltip 的右下角计算。
* Rewired 按动作读取输入；同界面检查冲突，不同界面允许复用按键，也允许解绑。五组是游戏、地图、小游戏、随身、交互。原生映射必须在保存/加载前恢复，临时上下文映射不得写进原版存储。
* 本机 Rewired 的 `MouseMap` 复制构造函数会丢失轴，默认构造的控制器类型还可能是 Keyboard。使用 `NativeMapFactory` 显式设置类型/分类/layout、深拷贝轴，检查元素数量、独立 ID 和删除后原始映射未受影响。不要只用空 map 测试。
* “解绑了仍闪烁/响音”可能来自另一层：原版 `IsKeyboardActive` 用物理 `GetAnyButton` 抢鼠标焦点。当前修复只对实际生效的 UI 动作判断焦点，保留暂停、对话框、输入框和手柄；不是硬编码禁止 WASD/方向键/Tab。
* 原版地图底栏引用了错误的 UI 翻页动作。实际地图读取 `ZoomIn/ZoomOut`、`UpAFloor/DownAFloor`、`CycleFilter1/2`、`ToggleKey`、`MoveMap0` 等。提示应引用有效动作并清缓存；R/G 等扩展键用共享绑定存储格式化，不能写死字面键名。原版“钥匙”标题在此处实际指图例。
* 短右键使用只针对适合立即使用的消耗品，通过原生 `CanUse/Use`，临时使用者/所有者须在 finally 恢复。按下即开始丢弃计时和动画，松开不足 200ms 才尝试使用，长按只丢弃一次。

## 7. 联机、存档和性能

联机数据改变先确定权威方：当前三个玩家容量、削土豆、搜索速率、移动倍率、玩家工作台共享由房主控制，客人这些配置只读；其他本地显示配置独立。扩容不影响 NPC；追踪排除所有玩家的工作台、隐藏隔间、背包和口袋。

**容量必须在物品反序列化前恢复/同步。** 曾发生联机读档按原版六格截断，事后自动保存可能覆盖物品。保留房主下发、晚加入等待、存档参数恢复、RPC 重放和物品快照备份顺序，不为新功能重排这些步骤。版本兼容和普通/隐藏列表必须分别核对；不能假设隐藏列表就是正常可见口袋。

聊天扩展要保留原生任务、交易、档案、礼物，再附加口袋。普通聊天条件不能抢先吞掉原版商人交互；普通 NPC 默认口袋，任务和商店保留原生默认页。只读口袋不得触发拿取、制作或偷窃副作用。钥匙发现复用 `MapItemTracker`，不另造一套地图标记。

性能上禁止在 Update/LateUpdate 中反复全场景搜索、反射查字段、重建 UI、创建数组或刷新相同文本。缓存 FieldInfo/对象引用，复用缓冲区，内容更新优先订阅事件。工作台不只每日刷新时会变动，拿走、放入和 NPC 行为也可能改变库存，不能只按天缓存。

最新追踪修复：工作台对象列表按 Init/Destroy 等拓扑事件缓存；库存索引靠 `OnItemsChangedEvent`，每秒只轮流核对单个容器兜底；NPC 移动不增加内容版本，原生 pin 跟随目标并单独核对楼层；商人换人事件触发同步，另有 30 秒轻量兜底发现。没有实机 profiling 时，只报告已消除的开销，不宣称帧率问题已彻底解决。

## 8. 构建与验证

本机 .NET SDK 10 已安装。以游戏目录为 cwd 运行以下命令，部分测试使用其 BepInEx 文件和 `_mod_work` 临时目录。新机先 restore；已有 assets 后才能用 `--no-restore`。仓库在沙箱外时，构建测试也需要写 bin/obj 的权限。

```powershell
$repo = 'D:\Escapists2Mod'
dotnet build "$repo\src\TE2_Qol\TE2_Qol.csproj" -c Release
dotnet build "$repo\src\te2_KeyboardTweak\te2_KeyboardTweak.csproj" -c Release

# 按改动选择测试，不必每个小改动都全量重复跑。
dotnet run --project "$repo\tests\MenuChecks\MenuChecks.csproj" -c Release
dotnet run --project "$repo\tests\KeyboardChecks\KeyboardChecks.csproj" -c Release
dotnet run --project "$repo\tests\InputChecks\InputChecks.csproj" -c Release
dotnet run --project "$repo\tests\NativeKeyboardChecks\NativeKeyboardChecks.csproj" -c Release
dotnet run --project "$repo\tests\MultiplayerChecks\MultiplayerChecks.csproj" -c Release

& "$repo\tests\verify-input-controls.ps1"
& "$repo\tests\verify-map.ps1"
& "$repo\tests\verify-conversation-tabs.ps1"
& "$repo\tests\verify-expanded-tracking.ps1"
& "$repo\tests\verify-detailed-ui.ps1"
& "$repo\tests\verify-group-fold.ps1"
& "$repo\tests\verify-hud-display.ps1"
& "$repo\tests\verify-inventory-discard.ps1"
& "$repo\tests\verify-multiplayer.ps1"
```

交接时五套检查分别通过：Menu 3404、Keyboard 217、Input 1072、NativeKeyboard 54、Multiplayer 165。测试量不等于实际覆盖：stub 测试适合纯逻辑，NativeKeyboard 使用实际程序集但不启动 Unity，也包含少量边界替身。新补丁需要核对真实非空数据、真实方法签名和真实资源，再由用户实测。

不要在 .NET 10 测试宿主里强行运行旧 Harmony 的 Unity/Mono detour 后端；当前 NativeKeyboard 检查刻意避开该操作。用 Mono.Cecil 核对方法/参数/IL，用真实 Rewired 检查构造、轴复制和格式化器，用游戏日志确认补丁注册。

PowerShell 校验脚本以异常表示失败；**不能把未定义或残留的 `$LASTEXITCODE` 当成脚本失败**。该变量用于 dotnet/git 等原生命令；纯 PowerShell 调用使用终止异常或 `$?`。测试输出可能很多，应写临时日志，只展示汇总或失败片段。

## 9. 安装、打包和 Git

1. 构建输出在 `src\模组\bin\Release\模组.dll`。先完成可审查源码和检查，再安装。
2. 只检测 `Get-Process -Name TheEscapists2 -ErrorAction SilentlyContinue`。游戏运行时先继续编译准备，等用户退出再替换；不要擅自关闭或启动游戏。
3. 在 `_mod_backups\功能_时间戳` 备份旧 DLL 和相关配置。可先复制为 `目标.dll.new` 再 `Move-Item -LiteralPath ... -Force` 替换，不删除或覆盖用户存档。
4. 从**源码仓库最终构建输出**打包，目录为 `BepInEx\plugins\模组名\模组.dll`，可另放根目录 `说明.txt`。ZIP 必须保留 `BepInEx` 顶层目录，用户可直接解压到游戏目录。
5. 核对源码构建输出、已安装 DLL、ZIP 中 DLL 的 SHA256 相同。不要打包个人 cfg、存档、日志、游戏 DLL、测试依赖或备份。BepInEx 原版包与插件包分开。
6. 读 `BepInEx\LogOutput.log` 判断实际加载版本、注册数和异常；成功编译或出现 loaded 日志都不代表补丁正确执行。安装后尚未游戏测试就明确说明。
7. 用户要求提交时，检查 `git diff --check` 和 staged 文件清单，提交源码、测试、README、handoff 与自有工具。`bin/obj`、`_backup/_decompiled/_stage/tools` 已忽略。不要提交游戏二进制或个人数据。提交本地 Git 后核对工作区；未经要求不推送远端。本机当前未配置 Git 作者身份，既有提交统一为 `Codex <codex@localhost>`；本次沿用该身份，通过 `git -c user.name=Codex -c user.email=codex@localhost commit ...` 单次指定，不修改全局配置。用户另行指定作者时以用户要求为准。

## 10. 新会话可直接使用的开场说明

> 请先读取 `D:\Escapists2Mod\HANDOFF.md`，并检查该仓库的 Git 状态。游戏在 `D:\SteamLibrary\steamapps\common\The Escapists 2`。我要新增独立模组【名称/需求】；先定位实际游戏逻辑，再实现、编译和验证。保留现有模组边界、配置和存档；不要擅自启动/关闭游戏。
