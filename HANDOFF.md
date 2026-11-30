# The Escapists 2 模组开发交接

更新日期：2026-11-30（Asia/Shanghai）。面向后续新会话、新模组开发；不依赖聊天历史。当前以第14节统一架构和README-ModMenu.txt为准。

## 1. 先确认工作位置

| 位置 | 用途 |
| --- | --- |
| `D:\Escapists2Mod` | **Git 源码仓库，最终源码以此处为准** |
| `D:\SteamLibrary\steamapps\common\The Escapists 2` | 游戏目录，也是当前 Codex 项目的默认工作目录 |
| 游戏目录下 `_mod_work` | 临时构建、测试及资源缓存，可整体删除并按需重建；不是正式源码或运行依赖 |
| 仓库下 `_decompiled\Assembly-CSharp\Assembly-CSharp` | 当前游戏反编译的 C#，仅为本机缓存，不入 Git |
| 仓库下 `tools\dnSpy\dnSpy.Console.exe` | 本机反编译工具，不入 Git |
| 游戏目录下 `BepInEx\plugins` | 实际加载的插件 DLL |
| 游戏目录下 `_mod_releases` | 可分发 ZIP，保留，不入源码提交 |
| 游戏目录下 `_mod_backups` | 已按用户要求删除，今后不再创建安装备份，版本由 Git 管理 |
| 仓库下 `_backup` | 历史本机备份；今后不再新增，源码版本由 Git 管理 |

开始时读本文件、两份 README、`git status --short`，再定位本次需求的代码。早期雏形有很多错误，不应直接照搬；涉及原版行为，以实际游戏 DLL、资源和调用链为依据。不要把 `_stage`、旧 ZIP 或 `_mod_work` 中的旧副本当作最新源码。

当前 Codex 沙箱默认只允许写游戏目录。编辑/编译 `D:\Escapists2Mod`、写 Git 索引和提交需要相应提权工具权限；这是工作区边界，不是需要反复询问用户的产品审批。也可以先在 `_mod_work` 修改验证，再同步回源码仓库。Windows 文件操作使用同一 PowerShell，确认实际目标路径后操作；不再创建 `_mod_backups` 或其他安装前备份。

## 2. 当前可续用的基线

* `src\TE2_Qol`：**1.21.0**。容量和存档兼容、房主控制的联机参数、储物 UI、制作/物品详情、多级 tooltip、NPC 口袋、物品追踪；背包 HUD 常显、多 tab 左键优化也属于此插件。
* 原KeyboardTweak已并入`src\TE2_ModMenu\Input`，不再有独立插件、项目或依赖。
* `src\TE2_ModMenu`：**1.1.0**，统一的配置菜单、本地/房主配置管理、键盘映射与基础输入优化。QoL、ChatCheat仅依赖它；业务插件之间仍互不引用。
* 输入子系统通过可选的`StorageUiAccess.Primary`调用QoL储物行为；通用外部动作由每个模组自己的`*.modmenu.json`的actions段声明并调用拥有者程序集的公开处理器。QoL暂停已采用此协议。
* 配置：`BepInEx\config\te2qol.cfg`、`te2_KeyboardTweak.cfg`、`te2_keyboardbindings.cfg`。保留旧值和迁移逻辑，不把个人配置打包发布。
* 当前安装包：`_mod_releases\TE2_Qol-1.21.0.zip`、`TE2_ModMenu-1.1.0.zip`，都包含 `BepInEx` 顶层目录。

最近的修复已编译并安装，但**没有自动启动游戏实测**。NPC 交易/默认口袋、最新地图提示，以及追踪掉帧的实际改善，需要用户在游戏中复测。不要把离线检查通过写成实机或联机验证通过。

## 3. 新建独立模组的方法

当前环境：Windows、Unity **5.5**、旧 Mono/CLR；BepInEx **5.4.21 x86**，HarmonyX 由本机 `BepInEx\core\0Harmony.dll` 提供。游戏插件项目目标 **net35**，`LangVersion=7.3`；测试项目使用 **net10.0**。测试项目目前有本机绝对 HintPath，换机器时也需调整，生产项目的 GameDir 覆盖不会自动修改测试引用。测试能在现代 .NET 运行，不代表插件可以改成现代 .NET。

1. 在 `src\te2_新名字` 新建项目，复制现有 KeyboardTweak 的 `.csproj` 作为构建模板，修改 `AssemblyName`、`RootNamespace`，不要复制其所有功能源文件。
2. 使用唯一 `BepInPlugin` ID、名称和版本，例如 ID/名称都为 `te2_NewMod`。不要把用户名写进角色背包或工作台标题；显示名应来自当前角色。
3. 新插件优先在DLL旁发布`<名称>.modmenu.json`：类型、范围、默认/原版/推荐、步长、说明、scope均在文件声明。Awake调用`TE2_ModMenu.MenuApi.Load(this,声明文件名)`，用返回值的`Get<T>(section,key)`获取配置句柄。无需写菜单代码。添加`BepInDependency(MenuApi.PluginId)`并引用菜单项目/DLL，Private=false。标准Config.Bind旧插件仍可自动发现。
4. `scope=local`仅本机生效；`scope=host`由房主修改、自动同步普通模组配置，并保护访客个人文件。已有业务同步用`SettingsProvider.HandlesNetwork=true`接管，QoL即此模式。自定义动作写入同一个`*.modmenu.json`的actions段；公开静态处理器实现功能，KeyboardTweak负责页面限定、显示、改绑、取消绑定和输入分发。详读`README-ModMenu.txt`和可编译的`examples/ExampleMod`。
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
| 配置页、折叠、说明、预设 | ModMenu `Manifest`、`MenuApi`、`ModSettings`、`ModMenuPage`、`ModTab`、`MenuTransaction` |
| 普通房主配置同步/访客文件保护 | ModMenu `HostSettingsSync`、`ConfigMirror`；QoL使用`QoLSettingsProvider`接管业务同步 |
| 容量、房主同步、存档保护 | `SessionSettings`、`MultiplayerSession/Patches`、`PlayerContainerCapacity`、`InventorySnapshotBackup` |
| 背包/工作台布局 | `InventoryPaging`、`HudPaging`、`DeskLayout`、`DeskPageLayout`、`NativeInventoryPanels` |
| 制作材料及多级 tooltip | `CraftIngredientNames`、`ItemTooltipDetails/Placement/Transition`、`ItemSpecificDetails` |
| NPC 聊天/交易/口袋 | `NpcInspectionPatches`、`NativePocketPreview`、`NpcPagePolicy`；原版 `TalkInteraction`、`CharacterInventoryInteraction` |
| 物品追踪 | `DeskItemTracker`、`DeskContentIndex`、`NpcInventoryIndex`、`TrackingTopology`、`ItemTrackingPin` |
| 按键编辑和生效 | ModMenu/Input `BindingEditor/Catalog/Policy/Store/Runtime`、`NativeMapFactory`；外部动作`KeyboardApi`、`ExternalBindings`、各插件`*.keybinds.json` |
| 按键提示和焦点 | `BindingPromptPatches`、`MapTextPolicy/Patches`、`KeyboardFocusPatches` |
| 地图名称/滚轮 | ModMenu/Input `MapNameControls/State/Layout`、`MapControls`、`WheelSettingsMigration` |
| 右键使用/丢弃 | ModMenu/Input `HudItemActions/Use`、`HudClickPolicy`、`InventoryDiscardInput/Policy`、`MenuDiscardPatches` |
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
3. 用户已明确不需要 `_mod_backups`：使用 Git 管理版本，不再备份源码、旧 DLL 或配置。游戏退出后替换构建产物，保留个人配置和存档；`_mod_releases` 保留。`_mod_work` 只存可重建临时内容，不能作为唯一源码。
4. 从**源码仓库最终构建输出**打包，目录为 `BepInEx\plugins\模组名\模组.dll`，可另放根目录 `说明.txt`。ZIP 必须保留 `BepInEx` 顶层目录，用户可直接解压到游戏目录。
5. 核对源码构建输出、已安装 DLL、ZIP 中 DLL 的 SHA256 相同。不要打包个人 cfg、存档、日志、游戏 DLL、测试依赖或备份。BepInEx 原版包与插件包分开。
6. 读 `BepInEx\LogOutput.log` 判断实际加载版本、注册数和异常；成功编译或出现 loaded 日志都不代表补丁正确执行。安装后尚未游戏测试就明确说明。
7. 用户要求提交时，检查 `git diff --check` 和 staged 文件清单，提交源码、测试、README、handoff 与自有工具。`bin/obj`、`_backup/_decompiled/_stage/tools` 已忽略。不要提交游戏二进制或个人数据。提交本地 Git 后核对工作区；未经要求不推送远端。本机当前未配置 Git 作者身份，既有提交统一为 `Codex <codex@localhost>`；本次沿用该身份，通过 `git -c user.name=Codex -c user.email=codex@localhost commit ...` 单次指定，不修改全局配置。用户另行指定作者时以用户要求为准。

## 10. 新会话可直接使用的开场说明

> 请先读取 `D:\Escapists2Mod\HANDOFF.md`，并检查该仓库的 Git 状态。游戏在 `D:\SteamLibrary\steamapps\common\The Escapists 2`。我要新增独立模组【名称/需求】；先定位实际游戏逻辑，再实现、编译和验证。保留现有模组边界、配置和存档；不要擅自启动/关闭游戏。

## 11. 独立聊天作弊模组（2026-11-30）

* `src\TE2_ChatCheat`：**1.3.1**，唯一插件ID/名称均为 `TE2_ChatCheat`，独立于QoL与KeyboardTweak。说明：`README-ChatCheat.txt`。
* 当前语法为 `add <金额> [to 玩家名]` 或 `add [数量] <物品名> [to 玩家名]`，替换1.0.0的add item/add money。纯数字代表正整数金额（1至2147483647），非数字按名称生成物品，数量默认1，可在物品名前写正整数数量；不再通过纯数字指定物品ID。省略to给当前输入者，指定目标按完整聊天显示名或角色名匹配；大小写不敏感，支持多词、英文双引号和可选 `/`。名称含独立单词to时需加引号。
* `ChatSubmitPatch` 在 `ChatFeedHUD.InputSubmitted(string message)` Prefix拦截；显式 `CreateClassProcessor(type, true)`，注册数必须为1。提交时要求 `T17NetManager.IsMasterClient` 及输入者本地/拥有的角色；不监听其他玩家收到的聊天。单人视为房主；非房主指令被本地拒绝且不广播。
* 目标来自 `Gamer.GetAllGamers()` 的active且已生成角色，支持远端玩家；未知、重名、别名碰撞时取消，不猜测玩家。给远端增加金钱沿用 `CharacterStats.IncreaseMoney` 的原生owner RPC，保留999上限并反馈实际增量。
* 物品数据来源与原版GetItemDataWithID一致：existing列表优先，空时allowed回退。中英文、内部名、本地化键精确优先，唯一部分名称可用；重名提示完整/内部名称。按提交事件生成 `BepInEx/TE2_ChatCheat/items.txt`，无逐帧搜索。表中ID仅供参考。
* 原生生成链：`AssignItemRPC(目标ownerId, dataId, callback, ref requestId, -1)` → 核对回调ID/会话/房主权限/目标active和原背包 → `AddItemRPC`。失败、目标离开、背包变满/改变、关闭插件或失去房主权限时通过 `RequestReleaseItem` 归还新物品。每个目标背包仅允许一个在途请求；原版隐藏钥匙仍拒绝。
* 配置 `BepInEx/config/TE2_ChatCheat.cfg`，`General.Enabled` 默认true；保留原生聊天键和普通聊天，指令/反馈不广播，角色数据通过原版RPC同步。
* `tests/ChatCheatChecks`：net10.0链接生产源码，替身覆盖语法、权限、目标/重名、同步和异步回调、离开/房主切换/失效清理；Mono.Cecil检查实际生产DLL原生引用、Harmony参数、999上限、owner转发及requestId写入顺序。**275项通过**，编译0警告/0错误；替身不等于实机验证。
* 构建：`dotnet build D:\Escapists2Mod\src\TE2_ChatCheat\TE2_ChatCheat.csproj -c Release`。
* 检查（游戏目录cwd）：`dotnet run --project D:\Escapists2Mod\tests\ChatCheatChecks\ChatCheatChecks.csproj -c Release -- "D:\SteamLibrary\steamapps\common\The Escapists 2" "D:\Escapists2Mod\src\TE2_ChatCheat\bin\Release\TE2_ChatCheat.dll"`。
* 安装 `BepInEx/plugins/TE2_ChatCheat/TE2_ChatCheat.dll`，发行包 `_mod_releases/TE2_ChatCheat-1.3.1.zip`。未自动启动/关闭游戏；实际加载（`ChatSubmitPatch: 1 target`）、给自己/他人加钱/物品、非房主拒绝、存读档和联机两端同步仍需实测。


* 1.2.0数量实现：每个目标背包保持一批在途请求，按原生回调逐件生成。初始GetFreeSpaceCount限定实际生成上限；空间不足只添加能放下的数量。同步回调用迭代pump避免递归栈增长；每件前重新验证会话/房主/玩家/背包，失败停止并反馈实际数/请求数，失败的新物品归还，已成功的保留。数量必须为1至2147483647的正整数，金额格式不变。保留TE2_ModMenu>=1.1.0依赖及同目录modmenu.json，包内须包含JSON。

* 1.3.0补全：`Completion.cs`提供光标上下文、候选排序、唯一别名和Tab循环；`ChatCompletionView.cs`在原生ChatFeedHUD.SingleTimeInitialize后给聊天输入框附加一个组件，通过原生InputFieldFixedCaret.KeyPressed(Event evt)拦截Tab（Continue枚举值0），保留其余键与其他输入框。新增两个补丁各检查注册数量1，连同提交共三个补丁。
* 候选支持中英文前缀/部分名称及中文拼音首字母前缀（dyt/dytgj→多用途工具，xm→小明），Tab循环，Shift+Tab反向；保留数量/原有目标，含空格或to自动加引号。IME组字/文本选择期间不补全；仅启用且房主可见，原生字符上限过滤过长候选。
* 物品别名与拼音索引按会话/语言变更缓存，按文本/光标变动重算，不逐帧扫描物品或刷新文本；玩家名单仅在目标补全时每0.5秒轻量核对。UI复用原生字体，按输入框世界坐标定位到SafeZone/Canvas，裁到父级边界，最多8行并随Tab翻页，不接收鼠标射线。销毁时解绑监听与语言事件。
* `Data/PinyinInitials.txt`是MIT许可mozillazg/pinyin-data 0.16.1派生的26784个BMP汉字首字母表，多音字保留多个首字母；原始数据SHA、来源与许可见Data/README.txt和pinyin-data.LICENSE.txt，表和许可内嵌DLL，发行包另附许可。运行时不联网。275项相关逻辑/实际DLL接口检查通过；候选位置、分屏、中文输入法与Tab配合尚未实机验证。

* 1.3.1：ChatCompletionView.HandleKey在原生KeyPressed事件中处理UpArrow/DownArrow，候选存在才吞键；仅改变CompletionCycle.Selected，首尾循环并随高亮翻页。标记箭头显式选择后，下一次Tab直接补全当前高亮项，不先移动到下一项；后续Tab/Shift+Tab保留原有循环。无候选、IME组字、文本选中、Shift/Ctrl/Alt/Command+方向键沿用原生行为。275项相关检查通过，未启动游戏实测。

## 12. QoL全局暂停（1.19.0）

* 工作台搜索速率推荐值0.1，原版/初次默认仍为1。
* `GamePause.cs`复用`InGameMenuFlow.OpenPauseMenu`、`PauseMenu.ResumeGame`和`Time.timeScale`；`PauseState.cs`在独立房间属性`te2qol.pause`中保存房主ID、会话epoch、单调版本号与暂停标记。不写物品存档、不占用容量配置帧。
* 1.21.0起暂停通过`TE2_Qol.modmenu.json`的actions注册到TE2_ModMenu的“游戏界面→游戏暂停”，默认F9，可改绑/清空；旧暂停键自动迁移。QoL已删去独立按键轮询和暂停键配置声明。单机可控制，联机仅房主有权限，访客ResumeGame入口及按钮受控；原生退出和设置仍可用。
* `Plugin.Update`轮询房间属性与快捷键，LateUpdate维护暂停。`PhotonHandler.Update`用realtime发送/收包，暂停不停止队列；`RoutineManager.ProcessTime`按UpdateManager.deltaTime推进。进入IN_LEVEL且本地玩家就绪才冻结，避免中途加入卡在加载。换房/房主切换/退出关卡清理暂停，恢复原有时间倍率；保留暂停前已打开的原生菜单，房主继续时不强制关闭访客的设置/存档子页。
* `tests/PauseChecks`链接生产控制器并替换游戏边界，覆盖权限、过期帧、暂停/继续、原生菜单、晚加入、房主切换、断线和关卡退出；`verify-multiplayer.ps1`校验实际游戏Harmony入口。尚未实机联机验证。


## 13. 历史双插件协议（已被第14节替代）

详细规范：`README-ModMenu.txt`；可直接编译复制：`examples/ExampleMod`。不要重新把菜单、配置预设或键位轮询塞回QoL。

* **配置声明**放业务DLL旁的`<名称>.modmenu.json`；`schemaVersion=1`、匹配真实BepInPlugin的`pluginId`、`configFile`、`settings`数组。值仍保存在原有`BepInEx/config/*.cfg`，范围和默认等元数据为标准BepInEx ConfigEntry；借鉴ConfigurationManager的自动发现及属性约定，JSON协议为本项目扩展。
* `type`支持bool/int/float/double/string/shortcut，以及本插件程序集里的完整枚举名；`min/max/step`、`choices`、`default/original/recommended`、`label/description/order/visible/readOnly`详见规范。默认不覆盖已有值，原版和推荐只填待应用值。旧迁移/调试项隐藏，仍保留cfg里的旧值。
* **本地与联机**通过`scope=local/host`声明；访客host项自动只读，普通插件的房主值通过`te2modmenu.settings.v1`镜像到内存ConfigEntry.Value，保存时用ConfigMirror的个人快照保护原值；离房/换房/主机变更后恢复个人值。房主配置结构/范围不兼容时拒绝该组。帧和签名变更驱动缓存，检查使用realtime，保持暂停期间可收包。
* **业务扩展**使用`SettingsProvider`：有效值、只读、动态上限、Validate、Confirm、Applied；先验证整批，确认后提交。配置异常回退值和SaveOnConfigSet标志；无法撤回业务代码已删除物品等不可逆副作用。QoL通过`HandlesNetwork=true`保留原有容量RPC/存档/晚加入握手，不能改为通用同步，否则可能重新引入物品丢失。
* **键位声明**放`<名称>.keybinds.json`，由KeyboardTweak在所有插件Awake后的Start扫描；action的`id/name/page/default/handler`必填，`contexts/onRegistered/legacy`可选。page为game/map/minigame/self/interaction，contexts还可含pause。handler只能为所属插件程序集里的public static void无参方法。不可声明执行外部程序集或字符串脚本。
* **暂停实例**：`TE2_Qol.KeyboardActions.TogglePause`处理游戏规则，KeyboardTweak只调度；onRegistered停掉旧轮询，legacy迁移已有F9/组合键/未绑定状态。按键通过原生按键设置编辑并使用同一BindingStore存储；跨不同页面可复用键，同一活动页面执行冲突检查。
* SDK示例构建：`dotnet build D:\Escapists2Mod\examples\ExampleMod\ExampleMod.csproj -c Release`。示例DLL仅用于编译验证，默认不安装。
* 新增`tests/ModMenuChecks`，覆盖声明文件校验、旧cfg保留、预设、权限变化、事务、个人值保护/恢复、自定义动作注册/解绑、真实原生Hook和程序集依赖；旧MenuChecks的业务预设测试迁到这里，其布局/物品回归保留。
* 验证命令（游戏目录cwd）：`dotnet run --project D:\Escapists2Mod\tests\ModMenuChecks\ModMenuChecks.csproj -c Release -- D:\Escapists2Mod\src`。
* 本次：4个net35插件和第三方示例编译0警告0错误；ModMenu108、配置布局3343、联机165、暂停46、Keyboard217、输入1072、实际程序集54、聊天156项通过。未自动启动游戏，真实菜单视觉、按键和联机仍需用户复测。
* 发行包含`TE2_ModMenu-1.0.0.zip`、QoL1.20.0、Keyboard1.1.0、ChatCheat1.1.1及整合包；业务插件依赖菜单，发包须明确要求先装菜单。仅声明动作的模组不必引用KeyboardTweak程序集，未安装时该动作不会注册。


## 14. 统一基础插件（当前规范）

* 现在只安装三个插件：**TE2_ModMenu 1.1.2、TE2_Qol 1.22.1、TE2_ChatCheat 1.3.1**。旧KeyboardTweak的源码已移动到ModMenu/Input，旧项目移除；安装时必须把旧te2_KeyboardTweak.dll移出plugins，防止重复输入补丁。新基础插件声明了与旧插件不兼容。
* **每个其他模组各自提供一份`名称.modmenu.json`，放自己的DLL旁**。不是一个全局modmenu.json。相同文件同时包含`settings`和`actions`，也允许只提供其中一段。现有文件为TE2_ModMenu.modmenu.json、TE2_Qol.modmenu.json、TE2_ChatCheat.modmenu.json。
* 新模组只需引用并依赖`TE2_ModMenu>=1.1.0`。`MenuApi`、`KeyboardApi`、`KeyboardPage`均位于TE2_ModMenu命名空间、同一个DLL。类型/范围/说明/默认/推荐保存在settings；动作的页面/默认键/处理器保存在actions；C#只读取ConfigEntry和实现业务处理器。
* `MenuApi.Load(this,"名称.modmenu.json")`加载设置；复杂配置通过SettingsProvider接入。声明文件在绑定配置前一起验证动作，Start阶段统一注册，避免其他模组Awake尚未完成时执行处理器。
* 配置生成于`TE2_ModMenu.cfg`，改键保存到`TE2_ModMenu.bindings.cfg`。首次导入te2_KeyboardTweak.cfg里的行走/滚轮值，并逐字复制旧te2_keyboardbindings.cfg（含未绑定和第三方动作ID）；新文件已有值优先。旧文件保留，不改写。
* QoL/ChatCheat配置现在只保留Get<T>取句柄；元数据和动作都由各自的声明文件提供。QoL仍通过HandlesNetwork=true保留容量/物品专有网络与存档握手，不能改成普通房主参数镜像。暂停只保留KeyboardActions.TogglePause业务回调，F9检测完全归基础插件，旧暂停配置仅用于首次导入。
* 统一规范：`README-ModMenu.txt`；可编译源码示例：`examples/ExampleMod`（同一个JSON里有settings和actions）。旧独立*.keybinds.json已删除，不再扫描。
* 用户要求减少验证和过程汇报：后续默认只编译受影响插件，运行与改动直接相关的必要检查；不要默认跑整套回归。本次仅0警告0错误编译和15项合并/迁移检查；未启动游戏实测。
* 必要合并检查：`dotnet run --project D:\Escapists2Mod\tests\UnifiedMenuChecks\UnifiedMenuChecks.csproj -c Release -- D:\Escapists2Mod\src`。旧输入测试路径已随源码移动，测试名称可保留；不要再构建已删除的KeyboardTweak项目。
* 发行包：`TE2_ModMenu-1.1.0.zip`、`TE2_Qol-1.21.0.zip`、`TE2_ChatCheat-1.1.2.zip`，以及`TE2-Mods-Unified-1.1.0-All.zip`，均为BepInEx顶层。整合包不包含旧独立KeyboardTweak或个人cfg。

## 15. 固定HUD、智能存放与按键预设（2026-11-30，当前行为）

* QoL1.22.0依赖ModMenu1.1.1。BackpackHud替代HudPaging；6格保持原生尺寸，大于6固定普通格半尺寸两行平铺，手持位不变，直接绝对索引，不再有分页状态。HUD固定展开；删除背包HUD展示方式、背包HUD始终显示、默认工作台tab配置。RetiredStorageSettings在绑定ConfigFile前清理废弃键，不改容量/其他个人值。
* DeskTabMemory按本地玩家记住本局最后选择的双页工作台页签，默认隐藏隔间；单页/NPC工作台不覆盖记忆，GlobalStart.EndLevel清空。Register写原生m_DefaultTab，SwitchToTab后记录。
* 智能存放替代多tab左键优化，local，default/original=false、recommended=true，不将旧true迁到新行为。单页/双页及允许共享隐藏空间的玩家工作台均可使用，NPC/未共享工作台保留原生逻辑。左键背包按ItemData.IsContraband决定IntoHidden，左键工作台按实际列表成员决定FromHidden，统一取回背包；全部复用原生RPC及服务端满格检查，不回退到另一空间。右键工作台继续原生DeskMenu.Update互转；背包右键无动作，由基础插件的可选StorageUiAccess.BlockBackpackSecondary委托桥屏蔽隐藏/丢弃累计。未改容量协议和物品存档流程。
* 按键页新增推荐按钮，布局计算使用原生按钮/列表边界。BindingRecommendations只改地图指定动作及随身/交互导航，游戏/小游戏与第三方动作保留；预设先写pending，应用后生效。地图方向及键盘缩放/图例显隐清空，楼层W/S，上下图例Q/E，左键拖动，R/G不变，鼠标滚轮保留。默认通过Rewired.GetControllerMapInstance读取出厂键位，不再在inherit时隐式清空随身导航。
* 原生CharacterInformation没有制作/日志的快捷键关闭分支。ProfileHotkeyPatches补齐仅MainSelf档案页的再次按“Open Ingame Menu”关闭，先忽略打开这次按键的释放（兼容异步锁），复用RequestCloseContainer，不硬编码Q。BindingRuntime在随身页保留这一游戏动作，即使其原始InGame类别被关闭；不额外激活攻击/世界交互。
* 必要检查：只编译受影响两个插件（0警告/错误）及43项存放/配置迁移/推荐键值检查：dotnet run --project tests/StorageBindingChecks/StorageBindingChecks.csproj -c Release -- D:\Escapists2Mod\src\TE2_Qol 。未启动游戏实测；历史HUD分页/默认随身未绑定断言已过时，后续不要用旧预期否定新需求。
* 安装/发行TE2_ModMenu-1.1.1.zip、TE2_Qol-1.22.0.zip，整合包TE2-Mods-Unified-1.1.1-All.zip含未改动ChatCheat1.1.2；均为BepInEx顶层，不带个人cfg。
## 16. 档案键跨页与重复转移修复（2026-11-30，覆盖第15节相关实现）

* TE2_ModMenu1.1.2 / QoL1.22.1。ProfileHotkeyPatches改为Player.ProcessShowSelfMenu的Postfix，原生返回true（刚打开）不再处理；已有MainSelf菜单且按下映射的Open Ingame Menu时，非档案切索引0，已是档案则原生RequestCloseContainer。保留输入权限、暂停/地图/弹窗、pending、本地玩家和文本焦点检查。删除旧CharacterInformation的Show/Update与释放等待状态，避免从制作切到档案时松开Q又关闭。C/J仍沿用原生切页和关闭。
* 物品左键曾由ModMenu.ItemPrimaryPatches经StorageLayoutBridge分发，又被QoL.DeskLeftClickPatches重复处理；同步转移刷新格子后可能又移动下一件。删除QoL这类补丁及注册，StorageUiAccess只保留业务入口，标准鼠标与改绑主操作均通过ModMenu一次分发。不要重新为QoL添加OnPointerClick智能存放Hook。QoL中键追踪补丁保留。
* 两插件编译0警告/0错误；5项实际程序集接线检查确认Q切页/关闭入口和单次转移分发；未启动游戏实测。安装前已检测游戏退出，个人cfg未改写，旧DLL和源码在游戏_mod_backups/profile-transfer-*。
* 发行：TE2_ModMenu-1.1.2.zip、TE2_Qol-1.22.1.zip、TE2-Mods-Unified-1.1.2-All.zip（ChatCheat不变）。
## 17. 独立暂停（2026-11-30，覆盖第12节菜单联动行为）

* QoL1.22.2，ModMenu仍为1.1.2。F9通过现有JSON动作在游戏/地图/随身/交互/暂停设置等页面切换。GamePause.Acquire只持有原时间倍率并Time.timeScale=0，不打开/关闭任何菜单，不锁访客继续按钮。RequestToggle允许设置/存档子页，仍阻止文字输入、模态确认、失焦和过场中的误触。
* PauseMenu.ResumeGame改为Postfix Enforce：让原生恢复输入类别、关闭本地菜单完整执行，立即重新钳制timeScale=0，不清理/广播暂停状态。因此房主与访客Esc/继续均只能退出菜单，自定义暂停只通过房主再次按快捷键清除。Release恢复旧倍率且不关闭地图/设置；已有原生单人暂停菜单仍拥有自己的0倍率。
* PausedMapPatches只替换MainMap.Update中3处UpdateManager.deltaTime读取；Active时返回Time.unscaledDeltaTime，其余用原值。不修改全局UpdateManager，游戏模拟和Photon消息机制不变。ModMenu的地图滚轮速度补丁与此修改作用于不同字段，保持兼容。
* PauseState房主属性协议、晚加入等待加载完成、房主切换/断线/退出清理不变。只编译受影响插件，41项独立暂停/联机生命周期场景通过，另确认实际游戏地图有3处时间读取且控制器已无OpenPauseMenu调用。未启动游戏进行实机/实机联机验证。
* 安装前检测游戏未运行；旧DLL和源码备份在游戏_mod_backups/independent-pause-*，个人cfg未动。发行TE2_Qol-1.22.2.zip与TE2-Mods-QoL-1.22.2-All.zip，BepInEx顶层，不含个人配置。
## 18. 保存模式诊断（2026-11-30）

* TE2_ModMenu1.1.3，QoL不变。SaveModeDiagnostics由基础插件Awake隔离注册4个原生目标：SaveManager.CycleSaveMode、set_CurrentSaveMode、LoadSaveManagerData、ResetUIMode。Prefix快照+void Finalizer记录，不抑制/修改原生异常、不写保存模式；Cycle内部setter通过ThreadStatic深度合并，避免同一次点击重复日志。已加载的LoadSaveManagerData入口立即跳过，不做逐帧轮询或重复堆栈收集。
* 输出[save-mode]，含本机ISO时间、入口名、前后effective/runtime/preference、游戏阶段、offline/online及房主状态、原生事件系统当前选中/鼠标悬停对象路径、最多12层调用方法。首次载入全局偏好也记录，即使值没变；可区分本次切换与原本已保存为手动。诊断失败只警告，业务继续。
* 同时写BepInEx/LogOutput.log与追加文件BepInEx/TE2_ModMenu/save-mode.log。后者跨重启保留，不记录存档内容/聊天或输入文本。没有改变原生自动保存/手动保存、Esc或F9规则。
* 只编译基础插件（0警告/错误），确认实际游戏4个方法都存在。用户已退出后替换DLL；未启动游戏实测。备份游戏_mod_backups/save-mode-log-*；发行TE2_ModMenu-1.1.3.zip。不要覆盖其他聊天正在更新的ChatCheat源码/二进制。
## 19. 业务行为与映射解耦（2026-11-30，当前规范）

* TE2_ModMenu1.2.0 / QoL1.23.0。只处理本次指定的随身移动和缩放步长归属，未擅自改动其他键盘功能或ChatCheat。基础插件settings为空，这两项元数据迁入QoL的TE2_Qol.modmenu.json，旧cfg/按键绑定及保存模式日志保留。
* 基础插件新增InputInheritance：KeyboardApi.RegisterInputInheritance返回IDisposable。业务提供目标/来源页面、动作白名单、配置启用/运行可用谓词；每玩家Selection缓存活动集合及单调版本，稳定帧不重建映射。BindingRuntime只组合许可动作和来源绑定；BindingEditor通过注册信息作冲突检查，不再引用Walking/地图步长。无QoL注册时不会启用随身移动。
* QoL.SelfMenuMovement注册Self<-Game的Move_Horizontal/Move_Vertical/Walk并保留暂停/对话/文本输入/失焦/角色限制，卸载Dispose。MenuControlPolicy随业务迁移。原SelfMenuMovementPatches的“只有已绑定UI动作才能抢焦点”属于基础输入正确性，保留并改名InputFocusPatches；未把选格/Tab强制禁用塞回QoL。
* QoL.MapControls只读取KeyboardApi.GetActionInput的ZoomIn/ZoomOut鼠标Pulse应用配置步长，不再轮询Input.mouseScrollDelta；通过GetButtonExcept排除原生鼠标缩放，其他设备/拖动继续原逻辑，不会重复或长按叠加。原生MainMap.Update有3处GetButton读取，QoL对应Transpiler仅将这些读取导向设备过滤包装器；暂停地图delta补丁仍兼容。
* MappedActionInput属于框架：读取当前启用的Rewired.GetCurrentInputSources，按实际映射解析按钮/相对轴。按钮单次按下Pulse=1，相对轴保留变化量，重复源取最大不叠加。只有实际绑定来源是滚轮时框架适配层才读取平台滚轮格数，改绑或解绑后旧物理键不响应；业务代码不能硬编码滚轮。接口读取不会自动替换任意游戏函数，具体业务入口的接管仍由业务模组负责。
* 用户澄清：鼠标侧键仅举架构例子，禁止为其新增鼠标缩放配置行。BindingCatalog继续隐藏原生ZoomIn/ZoomOut鼠标轴，按键UI仍只展示原有键盘缩放行；不要再添加重复鼠标按键条目。已有动作复用动作API，原生没有的动作继续由每个模组自己的名称.modmenu.json/actions注册。
* BehaviorSettingsMigration在QoL绑定配置前读取一次旧值，优先当前TE2_ModMenu.cfg，再旧KeyboardTweak，再QoL遗留值；兼容/操作体验配置迁移版本=1后不再覆盖QoL新值。标记为隐藏本地配置。基础插件只保留按键文件迁移，旧业务cfg保留作兼容输入、不再生效。
* 移除基础插件的MapControls、MapControlState、MenuControlPolicy、WheelSettingsMigration、SelfMenuMovement业务类型及配置字段。更新相关历史检查引用路径和已变更的原版默认值预期；本次只编译两个插件并运行29项输入继承/一次迁移/来源改绑与重复抑制检查，另核对实际程序集边界及原生3个按钮读取，未启动游戏实测。
* SDK规范README-ModMenu.txt说明新API及归属。安装/发行TE2_ModMenu-1.2.0.zip、TE2_Qol-1.23.0.zip、TE2-Mods-Unified-1.2.0-All.zip；整合包保留当前已安装ChatCheat，不替换其源码。个人cfg安装时原样备份，不修改保存模式。
## 20. 独立键鼠业务插件（2026-11-30，覆盖第14—19节相关归属）

* 当前版本：TE2_ModMenu **1.3.0**、TE2_Qol **1.24.0**、新增 **TE2_BetterKBM 1.0.0**。ChatCheat源码和已安装二进制保持原样。BetterKBM只依赖ModMenu1.3.0，不依赖QoL；QoL也不依赖BetterKBM。联机各端请保持QoL版本一致。
* ModMenu只保留模组菜单/声明文件/联机配置权限、上下文按键映射、推荐键位、输入焦点和通用API。移出MapNameControls/MapText/MapPrompt、HUD右键使用丢弃、菜单丢弃、物品主操作、ProfileHotkey。原生动作的中文标题/列表分组属于映射UI，保留核心。每个插件仍各自提供“名称.modmenu.json”。
* BetterKBM负责地图NPC/地名常显与中键单个固定、动态底部提示/图例名称/重复滚轮提示去重，原QoL的地图鼠标缩放步长，以及上述物品/档案快捷键业务。缩放继续调用KeyboardApi.GetActionInput/GetButtonExcept，不直接轮询物理滚轮；原生鼠标缩放改键行仍隐藏。QoL的随身移动、HUD平铺常显、智能存放、物品追踪、容量网络/存档及暂停保持QoL归属。
* BetterKBM配置TE2_BetterKBM.cfg，manifest随DLL。ZoomMigration在MenuApi.Load前捕获旧值：新配置已有键则不导入；QoL兼容标记>=1时QoL值优先，否则ModMenu优先，最后兼容旧KeyboardTweak。旧文件原样保留。5个动作通过actions/pollOnly声明，legacyBindingIds逐字导入旧“地图/mouse/MapNpcNames、MapPlaceNames”和“游戏/mouse/HudUseDrop、ItemPrimary、MenuDrop”记录；包含0:0/修饰键，新记录存在即不再覆盖。
* KeyboardApi新增GetBinding返回公开只读KeyBinding（Key/Modifiers/Down/Held/Up/ModifiersHeld），IsContext查询页面。pollOnly无需handler、不会自动派发，业务自行处理按住/释放及安全上下文；sharedInputWith声明确实可共用手势的原生或pluginId/actionId，冲突检查全部活动页面仍生效。旧一键handler规范不变。
* 通用RegisterPointerFilter(owner,id,priority,filter)返回IDisposable，优先级递减，false消费。QoL.SmartStorage优先级0，BetterKBM改绑闸门1000，核心只Hook一次T17Button.OnPointerClick。合成点击调用FilterPointerClick后直接Invoke一次onClick，不能再次走OnPointerClick或另加QoL的智能存放Hook。这样未安装BetterKBM时QoL智能存放也可独立使用。
* RMB用原生InventoryItem/GetLinkedItem和Player/Item方法/RPC，不依赖QoL格子实现。仅缓存可选StorageUiAccess.BlockBackpackSecondary委托，保留智能存放时自身背包右键无动作规则。原生工具不可短按使用，<200ms只用消耗品，长按从按下时就累计/显示。
* 档案快捷键特殊行为已迁BetterKBM，Self<-Game Open Ingame Menu通过RegisterInputInheritance注册；ModMenu不再硬编码强行启用该动作。QoL行走继承另行注册，两者合并且卸载独立Dispose。
* SaveModeDiagnostics作为游戏诊断迁至QoL，仍只观测4个原生保存模式入口。跨重启日志仍追加BepInEx/TE2_ModMenu/save-mode.log，保留历史路径，无保存模式变更。
* 必要验证：三个net35插件0警告0错误编译，15项旧键位/未绑定/修饰键保留、单次迁移、缩放优先级和程序集边界检查，以及39个原生游戏补丁目标核对通过。命令dotnet run --project tests/BetterKBMChecks/BetterKBMChecks.csproj -c Release -- 游戏目录 src/TE2_BetterKBM/TE2_BetterKBM.modmenu.json src/TE2_BetterKBM/bin/Release/TE2_BetterKBM.dll。未启动游戏或进行完整回归。
* 安装前检查游戏关闭；备份到游戏_mod_backups/better-kbm-*。三个插件单独发包和整合包均包含BepInEx顶层，不包含个人cfg/日志/存档。安装不写个人配置，迁移在下次启动执行。旧te2_KeyboardTweak必须继续停用，不得与BetterKBM并用。

## 21. 随身移动归并与地图原生红叉（2026-11-30，覆盖第20节随身移动归属）

* BetterKBM **1.1.0**、QoL **1.24.1**，ModMenu仍1.3.0。随身界面允许移动及MenuControlPolicy/SelfMenuMovement完全迁往BetterKBM，QoL不再注册移动输入/持有Walking字段。地图与随身的键鼠业务统一由BetterKBM提供；仍独立于QoL。
* “操作/随身界面允许移动”保持bool、default/recommended=true、original=false、local，移动到TE2_BetterKBM.modmenu.json。MovementMigration在绑定配置前捕获旧值：新BetterKBM已有该键则不覆盖；QoL旧兼容迁移标记>=1优先其值，否则沿用旧ModMenu→KeyboardTweak→QoL优先级。保留旧cfg及孤立旧键，避免启动顺序影响旧值来源。删除QoL旧迁移控制器及隐藏标记元数据，不删除用户文件里的标记。
* 地图标记不是自绘图钉或追踪任务。MapTagControls将鼠标坐标按RawImage实际rect/uvRect，经PinManager.CalculateMapPos原生投影逆算至世界XY，再调用FloorManager.GetTileGridPoint取得当前显示楼层的行列，沿用原生边界检查。地图平移、缩放和楼层切换均使用当前显示数据。
* 通过RegisterInputInheritance注册Map<-Game仅Tag动作，直接GetButtonUp("Tag")，跟随游戏界面原生标记改键/取消绑定，不新增重复快捷键。默认显示提示[IN=Tag]标记/取消，核心映射源码无业务补丁。按下再松开执行，与原版Tag使用GetButtonUp一致。Player.ProcessTagTile在地图中跳过，避免同时在人物面前落叉。
* 创建调用原生TagManager.PlaceTagForPlayer，复用RPC_Master_SetTag→RPC_Others_SetTag和原生每玩家1个Tag、替换、颜色、大小、显示层/地图图标、多人广播及TagManager现有序列化。合作模式其他人可见，原版对战的可见性规则不改变。不新增Photon属性、自定义网络协议或场景扫描。
* 指向自己的红叉图标或其MapToolTip名称，标记键调用原生RemoveTag取消；只允许操作自己的标记，不删除队友标记。MapNameControls复用原生名称模板显示悬停Tag，文本上沿/下沿紧接图标边界，鼠标进入文本保持可选，支持G常显名称；离开图标和名称立即取消悬停文本。未改变原NPC名称功能。
* 输入检查本地玩家、地图活动上下文、焦点、弹窗/文字输入、TagManager初始化及本玩家原生Tag槽已准备；放置还避开UI Selectable控件且只接受当前地图区域。原版一人一个红叉，在空白处再标记会移动现有红叉，不扩容Tag槽，不动存档与联机协议。
* 必要验证：受影响QoL/BetterKBM编译0警告0错误，26项迁移/地图坐标/原生RPC入口检查、29项输入继承/解绑检查及42个原生补丁目标核对通过；不自动启动/关闭游戏，不运行全套回归。后续联机双方请保持QoL版本一致；保存模式诊断/暂停机制不变。

## 22. 地图非导航键焦点修复（2026-11-30）

* ModMenu1.3.1 / BetterKBM1.1.1，QoL不变。用户报告地图T键只闪楼层按钮；现有绑定楼层W/S，与T未重复。原生UpdateActiveConfig使用任意键盘输入DisableMouse并恢复楼层按钮选中，旧Focus过滤仅随身/交互，不含地图。该通用修复属于ModMenu，禁止把地图标记业务塞进框架。
* KeyboardFocusPolicy.FilterRawKeyboard统一声明随身/交互/地图，KeyboardFocusPatches.IsKeyboardActive与InputFocusPatches.BlockAutoFocus都使用它：仅实际已映射UI导航/确认等输入可夺取鼠标焦点，Tag/缩放/NPC名称等业务键不触发楼层选中闪烁，原生手柄导航和其他页面保持处理。
* BetterKBM.OverControl缩小误拦范围：地图RawImage本身、其子节点及画布自身Selectable祖先不算遮挡控件；其他真正的Selectable仍阻止在按钮下方放置标记。创建/取消仍走原生TagManager，不硬编码T，不修改用户键位。
* 增加按动作触发的[map tag]诊断：每次打开地图一次记录当前启用Tag绑定/上下文；按标记键松开时记录请求行列/楼层，或明确的上下文、管理器、槽位、UI遮挡、无效坐标拦截原因。没有逐帧日志/场景扫描，便于后续实机确认红叉入口是否仍被拦截。
* 编译受影响ModMenu/BetterKBM与输入焦点/继承小范围检查，未自动启动游戏实测；保留个人cfg。

## 23. 地图标记松键重放（2026-11-30）

* 实机1.1.1日志确认active bindings=Keyboard:T/T、state=InGameMainMap，并出现大量相同行列/floor=3的request；无rejected/异常。输入、上下文、UI和坐标检查已通过，前一版焦点修复未解决红叉本身问题，不要再把这次现象归因于T与楼层W/S冲突。
* 代码中MainMap.Update逐渲染帧直接GetButtonUp("Tag")，同一原生输入采样的Up状态若跨多个渲染帧会反复执行放置/取消，最终可能没有红叉。ModMenu1.3.2新增公开通用ButtonReleaseGate，Read(player,action)读取实际映射的Down/Held/Up；Step对Down/Held边沿武装、Up边沿只交付一次，Reset清除跨场景/焦点的半次手势，不修改键位或全局输入循环。每个消费方持有独立gate。
* BetterKBM1.1.2依赖ModMenu1.3.2；地图用gate.Read替代原始GetButtonUp，地图隐藏或上下文无效Reset。每次完整按松只发一次TagManager原生操作。新日志明确区分place/remove/cancel并记录nativeActive、实际原生行列楼层、master状态；远端房主回复前的nativeActive=false只是尚未返回，不作为失败或重复提交依据。
* 必要验证：编译ModMenu/BetterKBM；测试渲染/输入采样比1、2、6、20、60下三次手势恰好触发三次，持续Up不重放、进入时残留Up不触发、重置取消、同采样按松事件仅一次。尚未重启游戏实机确认最终红叉表现，日志没有证明此前RPC被服务端拒绝。保持个人cfg和QoL/ChatCheat不变。

## 24. 多个原生红叉与长按清空（2026-11-30，覆盖21—23节单标记规则）

* 用户已实测1.1.2红叉正常；新BetterKBM **1.2.0**，ModMenu仍1.3.2、QoL仍1.24.1。地图和游戏主界面都允许多个红叉，不再覆盖前一个；短按映射的Tag键在鼠标目标/人物面朝地块切换自己的单个红叉，按住1.5秒立即清空自己的所有楼层红叉，松手不补建、不重复清空。不删除队友红叉。未添加额外键位或配置项。
* TagGesture复用ModMenu.ButtonReleaseGate，统一通过Plugin.Update里的MultiTagInput按每本地玩家轮询原生映射，Time.realtimeSinceStartup计时不受游戏倍率影响；失焦、无效页面、角色切换、地图/世界模式切换重置。原生Player.ProcessTagTile只禁用重复入口，原生面朝位置/输入限制/放置音效/统计在业务里沿用；地图保留图标/名称优先及坐标转换。世界与地图共享一套手势，不再分别读Up造成重放。
* MultiTagStore把TagManager.m_PlayerTags扩展为按需增长的原生Tag数组，使用各玩家原生prefab、SetPosition/SetTagActive、PinManager图标与AllocateSceneViewID。固定槽位索引和viewID，取消不压缩，复用空闲槽后同一ID仍在同一槽；无空闲槽才增长，不覆盖活动标记。内存/场景ID使用量取决于本关历史同时标记数量，清空后复用已有槽。
* 所有联机玩家须更新BetterKBM1.2.0。不新增RPC名称或独立网络对象管理器，扩展原生TagManager.RPC_Master_SetTag四整数请求：正常非负floor仍为放置；row/column/floor全-1为清空；floor=-2时row为目标Tag viewID、column为原生10bit行/10bit列/4bit楼层打包位置校验，用于取消。只操作提交玩家ID的池。
* 放置、取消、清空统一经房主再广播：放置用RPC_Others_SetTag原有(player,row,column,floor,viewID)，单个取消用RPC_DeactivateTag原有(player,index)，清空用同一RPC的index=-1扩展，各端SetTagActive(false)全部本玩家槽。这样清空可涵盖尚未到访客的在途放置，其他玩家按同一房主消息顺序处理，不会跨发送者乱序后误删复用的新标记。取消同时校验viewID和旧位置，重复放置相同地块在房主幂等忽略。
* Tag.Serialize的单个标记64位布局保持原样。TagManager.Serialize仍逐项生成完整池，但Postfix把兼容字段m_SerializedTags保留为每玩家一个（优先活动标记），扩展字段m_BetterKBMSerializedTags保存完整有序池。原版/旧版读取兼容字段可继续加载，新版Deserialize优先完整字段，按playerID分组并按原顺序重建全部槽和viewID，避免原版固定单槽与错误的玩家索引逻辑。兼容旧单标记快照；无效地块标记忽略/停用，不阻止其他游戏数据恢复。原生ClearDestroyedPlayer/OnGamerDisconnected的数组循环继续适用。
* Plugin.LateUpdate仅在房主TagManager dirty时调用原生UpdateNetPrisonViewData并清dirty，同帧合并一次更新，使暂停时和中途加入也能取得最新原生PlayerTagData。未修改QoL物品存档、容量或网络参数协议。
* 必要验证：BetterKBM编译0警告0错误；83项直接相关迁移、重复松键、1.49/1.5秒阈值、长按只清一次且松手不建标记、12个原生槽的房主/访客索引一致及空槽/viewID复用检查通过。48个原生补丁目标核对通过，含PlaceTag重载精确签名。不自动启动游戏，实机多标记及联机/中途加入仍待验证。

## 25. 精简同类动作与固定 Esc（2026-11-30）

* ModMenu1.4.0；BetterKBM/QoL/ChatCheat不变。主要互动（拾取、打开）合并PrimaryInteraction/Pickup/Open；次要互动（使用）合并Use/SecondaryInteraction。每个组内原生action各保留一个实际绑定，改键不会只留下单个action而使同组其他入口失效。三级互动独立，默认Q。
* 档案/制作/日志独立列出，默认H/C/J，补齐缺失桌面元素；保留已有显式自定义/解绑记录。UI_Close的原Backspace入口改默认Q，显示关闭（工作台、交互）；Esc原生入口不展示、不可改绑。地图中UI_Close固定Esc，不受游戏页Q关闭配置影响，地图Q仍可切图例。
* BindingGroups保存动作身份/标题及一组多动作分配规则，BindingDefaults保存有效默认键/固定Esc规则。BindingEditor按逻辑组归并但保留每个原生目标的action、pole、store ID与模拟轴类型；小游戏仅两行，Alternate_Key2原生Negative方向保留，不再生成重复正负空绑定。鼠标轴标签读取实际elementIdentifierName/axisRange，替代含混的原版输入。
* 38项聚焦检查覆盖合并多action改键、H/C/J、Q与Esc关闭、地图Q图例互不干扰、小游戏负方向和缺失原生快捷键。仅编译基础插件与相关检查，不自动启动游戏；DLL替换前确认游戏已退出，备份源码/DLL/个人cfg，配置文件不覆盖。

## 26. 游戏页默认键与当前页重置（2026-11-30）

* ModMenu1.4.1。只移除键盘设置的推荐按钮，模组配置的推荐按钮不变；Defaults不再清空全局pending或遍历所有页面，只恢复当前页所拥有的目标，其他页面的已保存/待应用值保留。隐藏的本页内置目标仍在冲突/预设集合，其他页继承的游戏通用目标不参与当前页重置。
* 游戏页隐藏UI_Submit，保留原生点击/确认功能；UI_PutIntoHidden只留鼠标右键并隐藏，原H删除；TertiaryInteraction解绑隐藏。档案H、制作C、日志J、StopInteraction Q；Attack/Block/CombatTargetting默认仅Mouse0/Mouse1/Mouse2，主要互动组E，次要互动组Space。默认键按原生来源设备及slot0选择，其余替代槽默认None，避免把键盘副键改成重复鼠标键。移动名称沿用原版并按清单排序，其余保持。
* BindingStore在原生Actions准备后只迁移一次：兼容/游戏默认键位版本=1，已知游戏页的上述指定action记录恢复native新预设；其他上下文及第三方动作不重置。后续可见动作的用户自定义保留，两个隐藏动作持续保持规定输入。只在迁移时写绑定cfg，不改变保存模式或模组业务cfg。
* 原版资源Text.RewiredAction.UI_Drop的简中放下，Player.ProcessDropItemHUD长按超过m_DropItemHoldTime默认0.5秒后丢弃选中容器物品/手持物；场景搬运物由ProcessStopInteraction→RequestStopInteraction结束。StopInteraction原版在AnyMenusOpen且非SmallMenu时返回false，因此它不是关闭制作/工作台的动作；ProcessCloseContainer等读UI_Close。未为其擅自添加关闭页面语义。
* 84项相关默认值、重复设备/槽、隐藏解绑、旧值迁移隔离与运行时映射检查通过，ModMenu编译0警告0错误。只替换该DLL；游戏已退出时安装，保留旧DLL和cfg备份，未自动启动实测。

* 1.4.2：按用户补充要求撤回移动方向名称覆盖，继续显示原版向上/下/左/右移动；其余1.4.1修改不变。仅重新编译并替换基础DLL。

## 27. 统一丢弃与独立背包消耗品使用（2026-11-30）

* ModMenu1.5.0、BetterKBM1.3.0（依赖ModMenu>=1.5.0）；QoL/ChatCheat无需重编译。UI_Drop标题统一丢弃，默认只有Mouse1，旧MenuDrop从manifest移除，业务不再读取独立丢弃配置。原生物品提示继续读同一个UI_Drop映射。键位兼容版本2只迁移UI_Drop，版本1后的其他游戏改键保留；旧MenuDrop cfg仍保留不消费。
* BetterKBM HudUseDrop稳定ID/既有绑定保留，显示背包消耗品使用、默认右键。BackpackGesture把使用/丢弃分别跟踪：同键自然同时启动，按下立即显示长按进度；短按<200ms尝试原生即时消耗品，原版长按阈值触发丢弃，之后松开不使用；分键时使用键无丢弃动画/计时。目标变化、失焦、页面关闭取消手势，不跨页面累计。HUD和独立PlayerInventoryMenu均使用同一手势与HudItemUse所有权/原生CanUse/Use接口。
* 丢弃输入只读原生Rewired UI_Drop的Down/Held/Up，BetterKBM用通用RegisterInputInheritance注册Self/Interaction<-Game的UI_Drop，改键/解绑与原生提示一致；MenuDrop cfg不再参与。CancelHudHold移除硬编码鼠标右键，跟随实际丢弃/使用输入。菜单短按若消费成功则不再触发隐藏/取出；非消耗品保留可用的原生短按隐藏操作。智能存放桥仍能禁止背包的次操作丢弃/隐藏，但不阻止独立的消耗品使用。
* ModMenu ExternalBinding保存OwnerName，ActionLabels统一生成前缀（根name/插件Metadata.Name，省略TE2_）；QoL-游戏暂停、BetterKBM-背包消耗品使用等，不修改稳定ID/配置记录。actions新增visible（默认true），用于ItemPrimary隐藏设置行；输入/冲突/默认预设仍有效。原生丢弃是复用动作，因此不加模组前缀。
* 针对同键短按/长按、分键使用/丢弃、200ms边界、跨目标取消、前缀及manifest隐藏/合并的检查通过；两个net35插件编译0警告0错误。只替换两个DLL和BetterKBM声明文件，保留业务cfg与绑定，未自动启动游戏实测。

## 28. 页面默认值与初始折叠（2026-11-30）

* ModMenu1.5.1、BetterKBM1.3.1。停止互动默认Z；地图可见键盘平移/ZoomIn/ZoomOut与ToggleKey默认None，UpAFloor W、DownAFloor S、CycleFilter2 A（向左切换图例）、CycleFilter1 D（向右切换图例）、MoveMap0 Mouse0。BetterKBM地图提示同步改向左/右，不硬编码提示键名。
* 原BindingRecommendations改为BindingPageDefaults，由BindingGroups.Effective在native/inherit时统一处理，编辑器默认和运行时一致；每源slot0及来源设备选择避免重复替代绑定，缺失原生按钮的虚拟键盘源允许默认Mouse0拖动。Self/Interaction独有Navigation动作均默认None，游戏页共享H/C/J、UI_Close Q及第三方动作仍按所属页规则处理；用户显式改键不作本次迁移重置。当前页默认不改变其他页/全局待应用值。
* BindingRuntime仅让Mouse原生Axis在inherit/native时旁路按钮改绑，保留鼠标滚轮缩放/拖动轴；Keyboard轴元素也经过默认规则，防止导航默认None而原生键盘轴仍生效。手柄保持原生。ModMenuPage改用空的ExpandedGroups集合，初始各组均收起，会话内手动展开状态保持。
* 关闭路径核对：原生CraftingMenu.Update监听Hotkey_CraftingMenu松键并RequestCloseContainer；JournalFavoursMenu同理Hotkey_Journal。原生Player.ProcessShowSelfMenu只打开/切换C/J，档案重复H关闭来自BetterKBM.ProfileHotkeyPatches。原生ProcessCloseContainer监听UI_Close且要求m_OpenContainer有效（原版Backspace，当前默认Q），并在必要时结束交互；Payphone/JobBoard等小页面还有各自UI_Cancel检查，不能泛称所有交互页都一定响应Q。停止互动不是关闭页面动作。
* 编译受影响两插件0警告0错误；109项聚焦检查涵盖新默认、保留明确自定义、虚拟拖动默认及共享关闭Q。只替换两个DLL，不修改个人配置，不自动启动游戏。

## 29. 通用关闭键接入活动菜单映射（2026-11-30）

* ModMenu1.5.2，其他插件不变。用户实机报告设置显示Q但工作台/制作/交互无响应，前版仅按原元素改键/隐藏Esc，未保证可编辑的关闭键进入菜单实际启用的Default/UI类别；Backspace模板在停用类别、或当前模板只有固定Esc时均可能漏掉Q。旧测试只覆盖已启用UI内有Backspace的布局，不能证明实机关闭有效。
* BindingCatalog新增稳定CloseBindingId=游戏/native/UI_Close、CloseAction/CloseSource/ImportClose。选择当前已启用Keyboard UI（否则Default）承载一份可编辑关闭映射；不启用PCPause或其他非菜单类别。原Esc别名保留，旧非Esc关闭元素从临时映射删除，避免残留Backspace/重复来源。默认Q、用户改键/解绑与恢复默认均读此一个ID；地图继续固定Esc。
* 编辑器跳过旧原生UI_Close元素/旧虚拟元素，游戏页显示唯一关闭行，随身/交互页作为共享冲突目标继承，不增加页面独有默认键。首次导入旧非Esc关闭元素的显式改键/解绑（优先UI来源）；无显式值则native。保留原旧cfg，不调用页面关闭函数，不硬编码轮询Q；游戏原生ProcessCloseContainer继续消费UI_Close动作及其RPC。
* 116项聚焦检查通过，新增禁用PCPause内Backspace、菜单仅Esc源、Self/Desk实际活动UI类别注入Q、改为R、解绑保留Esc、默认恢复Q场景。编译基础插件0警告0错误；确认退出后仅替换该DLL，未自动启动实机测试。

## 30. 关闭默认E与列表顺序（2026-11-30）

* ModMenu1.5.3。通用UI_Close默认改E，通过BindingGroups.CloseDefault统一编辑器/运行时/缺失默认来源；游戏页GameOrder=14，紧接次要互动Use=13。CombatTarget_Next加入HiddenGame，仅隐藏设置行，不清空其原生绑定或禁用功能。
* 地图UI_Close仍固定Esc，原版不可编辑Esc别名保留，关闭与主要互动在各自场景可共用E；已有显式改键保留，默认按钮仍只处理当前页面。118项相关关闭映射/默认/解绑/排序/隐藏检查通过，基础插件编译0警告0错误；退出后替换DLL，不改个人cfg。

发行目录维护约定（2026-11-30）：`_mod_releases` 只保留原始 BepInEx_x86_5.4.21.0.zip、每个现行模组一个最新版ZIP，以及一个含原始BepInEx和全部现行模组的 TE2-All-in-One.zip。新包验证DLL与已安装版本一致后删除旧版本、旧整合包、退役KeyboardTweak包及展开暂存目录。当前版本：ModMenu1.5.3、BetterKBM1.3.1、QoL1.24.1、ChatCheat1.3.2。原始BepInEx包保持原样；不含个人cfg、存档、日志或缓存。

## 31. 暂停入房、精简提示与展开组预设（2026-11-30）

* 当前ModMenu1.5.4、BetterKBM1.3.2、QoL1.24.2。MapTextPolicy中文底栏将向左/右切换图例、放大/缩小、NPC名称显隐、地图名称显隐分别缩短为切换图例、缩放、名称、地标，仍读取实际映射并保留标记提示。
* ModMenuPage.Original/Recommended统一FillExpanded，只遍历ExpandedGroups命中的EditorGroup.Rows；未展开组及其已有pending保持，Apply仍提交全部pending。无展开组时仅显示提示，不填预设。
* E关闭闪选的具体冲突是原生UI_Submit也可绑定E，且UI_Close被计入键盘焦点切换。BindingRuntime仅在Self/Interaction临时删除与关闭键/修饰键完全相同的Keyboard UI_Submit元素，保留鼠标和其他确认键；关闭改键或退出菜单原生元素恢复。KeyboardFocusPolicy不再让UI_Close夺取焦点，InputFocusPatches不把关闭当导航，且改用真实存在的UI_CycleLeft/Right，不再查询不存在CycleLeft/Right。
* 原生PhotonHandler收发已使用realtime，暂停故障点还在T17NetManager.RealTime=Time.time、T17NetView.RPCWrapper.ResetTime重试截止、CharacterSerializer.ControlledLateUpdate读取UpdateManager.time，以及PeriodicUpdateController受systemDeltaTime调度。QoL.NetworkClockPatches将前两个网络时钟改为Time.unscaledTime，PausedNetworkPatches把角色序列化调度两处改同一真实时钟；QoL暂停且在线时LateUpdate额外调用原生CharacterSerializer.ControlledLateUpdate，原方法自带间隔避免重复发送。不解冻场景、不修改TimeScale=0、不强制打开房间或绕过原生加载流程。
* 暂停网络新增原生RPC_RequestLoadStates后日志[pause net]，便于确认host快照请求确已处理。请求/重试时钟从插件启动起统一unscaled，避免暂停切换时偏移造成重试风暴；角色移动/物理/游戏时钟继续冻结。联机各端更新QoL，保留原PauseState房主下发与访客加载完成才冻结规则。
* 三插件编译0警告0错误；123项相关映射检查通过，新增E关闭不同时确认、保留Space及鼠标确认、关闭改键后恢复原E确认、关闭不抢焦点。按实际程序集核对网络时钟1+1、序列化时钟2处、原生快照入口；未启动游戏或真实跨客户端入房实测，不能将检查等同于联机验证。按用户要求不创建备份；安装后更新三份单包与含BepInEx的All-in-One，只保留各模组最新版。
