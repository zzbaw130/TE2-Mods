# 测试目录与运行说明

每个模组只使用一个顶层目录。不同测试项目有不同的Unity/Photon替身或原生程序集宿主，不强行合并成同一个csproj；各套件仍可单独构建和选择性执行。

| 目录 | 保留项目/检查 | 范围 |
| --- | --- | --- |
| TE2_AutoLoad | AutoLoadChecks.csproj | 预加载同步、Steam/Mock配置/环境切换、失败保护、隔离安装 |
| TE2_ChatCheat | ChatCheatChecks.csproj | 指令、权限、生成回调、补全、本地化及原生接口 |
| TE2_ModMenu/Menu | ModMenuChecks.csproj | 配置菜单、事务、文本输入 |
| TE2_ModMenu/Input | BindingGroupsChecks.csproj | 键鼠分组、映射和上下文；手柄档案隔离、设备切换、轴与按钮录入、松开保护、临时映射及原版保存恢复、右侧图标替换／分页焦点／精简合并行、实际DLL原生入口检查、物品场景冲突/运行时门控、手柄独有切换键默认值、制作入口补充映射及右摇杆语义读取；不再需要外部临时目录参数 |
| TE2_Qol/Sources | QolSourceChecks.csproj | 来源策略/分类/词条，保留原版提取的两个小型fixture |
| TE2_Qol/Tooltip | TooltipChecks.csproj | 直接编译生产tooltip浏览控制器、HUD输入隔离、菜单快捷键优先级、存放焦点恢复、HUD快捷使用、刷新焦点与诊断边界、原生轮询场景门控、提示行测量及物品数据解析，以引擎边界替身检查选中即预览/按Y推进、右摇杆选择、左摇杆正常移动、配方纯数据格、十二类HUD场景输入隔离、菜单按下/按住/松开优先、异步入库/最后一个物品精确聚焦/隐藏区切页/失败与主动切焦点保护、独立使用键按下/共享鼠标短按与长按/面板禁用、解析后提示高度及图标中心坐标、逐层返回/追踪、松开保护、切设备/离页/换场景及停用清理；不启动Unity |
| TE2_Qol/Pause | PauseChecks.csproj | 仅保留当前PauseState的权威、修订、过期/非法载荷校验 |
| TE2_Qol/Combat | CombatChecks.csproj | 直接编译友伤补丁与会话设置，检查合作玩家双向保护、键鼠/手柄锁定候选、已有锁定解除、范围命中/联机事件过滤、NPC/自伤/对战保留、开关与房主修订、旧存档兼容和停用/恢复。使用引擎与Harmony反射/指令边界替身，并对实际游戏IL执行生产transpiler、核对发行DLL补丁登记与配置接线，不启动Unity |
| TE2_Qol/SwagBags | SwagBagChecks.csproj | 直接编译包裹状态补丁，检查位置同步解除隐藏、旧可见包裹校正、真正隐藏包裹保留、所属玩家失败日志及不改物品/锁。Cecil核对实际目标；引擎边界替身，不执行游戏 |
| TE2_Qol/DeskMarks | DeskMarksChecks.csproj | 直接运行生产搜索记录、相机渲染及清理路径，检查本机/远端和同屏隔离、实际玩家配色、0–100强度及非零调节保留记录、取消搜索/非工作台排除、重复打开去重、原生逐日刷新/同日同步、开关及场景/角色/桌体清理、原有光照/透明度/材质属性恢复，保留纹理明暗着色、玩家变体缓存/销毁、只读贴图读回的渲染目标及sRGB状态恢复/失败回退。Unity边界替身，不执行GPU渲染；Cecil核对实际7个原生目标及纯本地设置 |
| TE2_Qol/Sleep | SleepChecks.csproj | 直接编译睡眠控制器、豁免窗口、单人确认与补丁：多人自动/单人日间确认、取消仅休息且不反复询问、原版Hide先于回调/排队弹窗/池复用/过期回调/初始化失败清理、上床与确认取消按键松开隔离、任意人起床停止、晨间整段禁止/准确停点/点名后已确认会话自动重启、原版夜间保留、日程结束分钟与大步长夹紧、混合/待确认房间、客机延迟标志过滤、原版可靠校时、换主/回拨/场景、工作/搜桌/任务保护及v1-v3存档兼容。引擎与Harmony边界替身，原生DLL核对17个补丁/16个目标及4段生产transpiler，不启动Unity |
| TE2_Qol/Resize/SplitScreen | SplitScreenChecks.csproj | 直接编译生产快照、容器、刷新、复制钩子、玩家视口及相对放置，以引擎边界替身检查扩容后加入、2至4玩家容量往返、隐藏界面更新、明确恢复6格、刷新顺序、提示缩放恢复、重复放置及原生布局变更后的还原；模拟1920×1080显示与2304×1296超扫描渲染纹理、活动绑定重排、非对称三人分屏及分辨率切换，按原版显示布局而非render-target pixelRect核对边界。额外模拟菜单/HUD使用独立或共享UI相机、不同世界原点与屏幕投影比例，核对最终屏幕像素内的主面板、小地图、背包及跨Canvas提示锚点。不启动Unity，替身仅覆盖平移、缩放和仿射屏幕投影；原生导航登记和钩子入口由Resize的--inventory-controller核对 |
| TE2_Qol/Native | verify-*.ps1 | NPC页签、提示布局、只读追踪原生接口；verify-friendly-fire.ps1和verify-sleep-acceleration.ps1使用隔离x86 .NET Framework进程和实际游戏/Harmony DLL，分别检查7/17个补丁的发现及2/4段生产transpiler处理真实原生IL。共用Native检查宿主，不执行Unity detour或游戏方法 |
| TE2_Qol/Vendors | VendorRecoveryChecks.csproj | 商人恢复控制器的房主补齐、原生限制、客机延迟恢复及过期取消 |
| TE2_Qol/Resize | QolResizeChecks.csproj | 初次显示/隐藏失效调度、分辨率往返的背包/工作台边界、刷新依赖顺序和纯界面入口检查；--storage-layout 仅检查双面板等宽/留白左2中1右2/窄屏回退、原生工作台格子外观及恢复、原生标签/分区留白、18/12格背景切换、格子间距缩放及条件对齐；--map-footer 检查地图提示溢出缩字、位图字体先设置组件字号再测量、图标同比例缩放及恢复、原生文本解析边界与清理；--inventory-controller 检查首次四向入口、格子导航/循环、长短返回手势、跨面板最近行列、各页面右摇杆背包/手持位往返与制作材料详情追踪入口、确认/丢弃后退出、鼠标与确认共用智能存储及原生输入消费 |
| TE2_Lan/Client | LanChecks.csproj | 客户端生命周期、离线配置锁、连接诊断、自定义模式 Steam 检查范围及恢复 |
| TE2_Lan/Native | verify-steam-session.ps1 | 实际游戏／Harmony 目标与参数、两段生产联机入口改写，不执行 Unity 方法或 Steam API |
| TE2_Lan/Transport | PhotonLanChecks.csproj | 源码归属LAN的共享Photon后端；不是另一份后端实现 |
| TE2_LanServer | LanServerChecks.csproj | 独立服务器入口、自定义类型、初始化与真实UDP |
| CrossMod/Release | test_release.py，无csproj | 发布脚本离线模拟（HTTP/外部进程全部mock） |
| CrossMod/Lifecycle | LifecycleChecks.csproj | 通用启停与QoL/ChatCheat协作、在线收尾/恢复 |
| Shared | TestPaths.cs，无独立项目 | 定位仓库及每模组的固定工作目录 |

各入口按上表选择运行。根Directory.Build.props统一RepoRoot/GameDir与共享辅助代码引用；项目引用用RepoRoot定位，不再靠固定的父目录层数。工作输出放work/<模组名>/<suite>；CrossMod输出放work/CrossMod。不要并发执行会重置同一工作子目录的同套检查。

SplitScreen的JoinDispatchChecks在生产克隆准备逻辑中模拟正在分发的相机事件：先以立即销毁复现ResetTooltip已退订仍被当前通知调用、中断后续选人回调，再验证隐藏/脱离/帧末销毁以及同帧刷新排除。原生DLL元数据检查确认InventoryItem的Start/OnDestroy订阅约定；引擎边界替身不启动Unity。

Resize --split-layout同时检查物品提示三列宽度适配：小/大原生格、窄/宽正文均填满扣除间距后的三列，保持长宽比及重复计算稳定，覆盖原生格过小导致名称列过窄的回归。

分屏小地图检查覆盖原版尺寸保持、只平移不写缩放、主面板/背包独立适配、手持位避让以及HUD与打开页面共用布局的接线。SplitScreen宿主直接运行生产RelativeUiPlacement.PlacePositionPixels，比较独立/共享HUD相机下正常放置、关闭、再次打开时的实际地图像素矩形，并核对后续原生缩放更新及退出适配后的还原。原生HUD首次隐藏页面定位、共享壳缓存、复制前恢复模板及停用清理由Resize --split-layout的生产DLL接线检查覆盖；真实游戏开关界面观感仍需实测。
条件分布场景保留原生主面板完整矩形，覆盖半屏与各四分屏的12/18/24格：不重叠时保留原地图位置和主面板横向中心，实际重叠才使用2:1:2；碰撞结果基于原生快照计算，反复开关不漂移。跨Canvas检查同时比较原版横向位置，仅对原先超出玩家边界的部分做限制。
SplitScreen宿主直接编译AdaptiveInventoryLayout，覆盖窄高半屏、宽矮四分屏、普通全屏及单人窄窗口的12/18/24格，核对可读性比较、有效区域/碰撞、地图尺寸、两种手持位、几何缓存与近似候选保持方向。跨Canvas场景同时实际放置自适应结果并验证开关往返稳定；Resize --split-layout核对实际方向接入跨面板和右摇杆手持位导航，以及6格仍走原生Populate，不进入自适应面板。引擎替身不等于Unity实机验证。
左右候选额外检查两侧等宽与2:1:2留白、原生左侧内容底部作为背包前两行锚点、12/18/24格额外行只向下延伸、手持位允许位于地图旁空白且互不遮挡，以及锚点度量变化时缓存重算。生产接线核对TryGrid提供第二行而非最后一行给工作台对齐，避免三行背包反向拉动左侧面板。

同一宿主的TooltipFirstLayoutChecks检查生产TooltipLayoutGate的首次显示、重复绑定、递归阻止、物品更换、回收再打开及玩家隔离；直接编译TooltipNativeSpace，与原版“在菜单父层应用SetLocalScaleSplit”的结果比较，检查单/双/三/四人、反复复用时提示和文字尺寸完全一致。Transform替身的SetParent(true)保留实际位置和继承缩放，明确反证在浮层重设局部缩放会放大提示。Resize --split-layout核对生产首次布局/测量/回收接线、手持位与首行对齐、最近格导航及小地图受限时的等比适配；SplitScreen同时核对手持位实际投影到各屏后的上沿与格子尺寸。视口场景按原生SetCameraViewportRects与GameCamerasUpdate的真实上下顺序检查2→3→4→3→2、绑定重排和各屏主面板/背包/地图/手持位边界，并核对原生DLL中的坐标差异，避免仅验证公式范围而认错所属屏幕。以上不等于Unity排版或真实手柄实测。

## 使用

生产DLL引用读src下的bin/Release，游戏引用只读GameDir，不依赖游戏中安装的旧版菜单DLL。原生DLL检查之前先正常构建对应生产项目；需要独立服务器引用的测试也应先构建服务端。

针对目录/引用改动，只编译所选测试项目，不顺带构建或发布依赖：

```powershell
dotnet build tests/TE2_AutoLoad/AutoLoadChecks.csproj -c Release -p:BuildProjectReferences=false
dotnet run --project tests/TE2_AutoLoad -c Release --no-build -- --release-paths
```

其他常用选择性入口（先构建对应测试项目）：

```powershell
dotnet run --project tests/TE2_ModMenu/Menu -c Release --no-build -- --text-core
dotnet run --project tests/TE2_ModMenu/Menu -c Release --no-build -- --migration-core
dotnet run --project tests/TE2_ModMenu/Menu -c Release --no-build -- --controller-ui
dotnet run --project tests/TE2_ModMenu/Input -c Release --no-build
dotnet run --project tests/TE2_Qol/Sources -c Release --no-build -- --input-prompts
dotnet run --project tests/TE2_Qol/Resize -c Release --no-build -- --map-footer
dotnet run --project tests/TE2_Qol/Resize -c Release --no-build -- --inventory-controller

dotnet run --project tests/TE2_Qol/Resize -c Release --no-build -- --split-layout

dotnet run --project tests/TE2_Qol/Resize/SplitScreen -c Release --no-build
dotnet run --project tests/TE2_Qol/Tooltip -c Release --no-build
dotnet run --project tests/TE2_Qol/Pause -c Release --no-build
dotnet run --project tests/TE2_Qol/Combat -c Release --no-build
dotnet run --project tests/TE2_Qol/Sleep -c Release --no-build
pwsh -NoProfile -File tests/TE2_Qol/Native/verify-friendly-fire.ps1
pwsh -NoProfile -File tests/TE2_Qol/Native/verify-sleep-acceleration.ps1
dotnet run --project tests/TE2_ChatCheat -c Release --no-build -- "D:/SteamLibrary/steamapps/common/The Escapists 2" "D:/Escapists2Mod/src/TE2_ChatCheat/bin/Release/TE2_ChatCheat.dll" --network-core
```

Sources的3个参数与fixture来源见TE2_Qol/Sources/README.txt。Lan/Client传仓库根目录，可加--room-lock或--advertise（对外端点菜单/校验/重连/默认自动）；CrossMod/Lifecycle传仓库根目录和游戏目录。
Lan/Client 的 --steam-session 直接运行生产自定义平台访问逻辑，覆盖官方／自定义、同屏入场、票据等待、Steam 断线、排行榜与其他平台保留、切回官方和启停恢复。实际原版入口验证：powershell -NoProfile -ExecutionPolicy Bypass -File tests/TE2_Lan/Native/verify-steam-session.ps1；它使用隔离 x86 .NET Framework 宿主发现七个补丁，并把两段生产 transpiler 应用于真实游戏 IL，不启动游戏或调用 Steam。
ModMenu/Menu 的 --declaration-core 读取实际 QoL/LAN/ChatCheat 声明，以真实 BepInEx 配置读取器检查精简字段、JSON 数组排序及重排、默认重置、内部状态键与未知个人配置保留，并确认工作台标记推荐值及个人值80。
ModMenu的--migration-core使用真实BepInEx配置读取器和隔离cfg，覆盖迁移链、目标优先、失败/降级保护、未知项与手柄档案保留，以及声明动作/提示SDK；Input套件另含逐玩家统一输入、轴阈值/连续值、焦点/对话框/捕获隔离和原生默认映射。QoL的--input-prompts验证地图键鼠/手柄分支共用模板与动态动作标记，无需来源fixture参数。
ModMenu的--controller-ui检查三按钮布局、设置草稿的左右步进和原生弹窗/导航契约；Input套件执行生产焦点组件、按动作匹配设备切换焦点、固定左摇杆及键鼠/手柄原生动作继承。QoL的--input-prompts同时检查地图标记短按/长按/切换取消，以及地图中心定位、当前NPC动作和统一继承入口，无需真实手柄或启动游戏。
Input还包含原生Cancel/Decline回调后只关闭一次、返回B释放保护，以及Xbox/PS/Switch不同编号的语义肩键/右摇杆/十字键默认映射、垂直方向、旧缩放备用槽清理及显式改键/解绑保留。--controller-ui核对实际编辑器使用相同关闭路径和返回焦点入口；QoL的--input-prompts覆盖手柄直接使用原生GetButton持按、键盘连续缩放与鼠标滚轮步进的独立路径、原版速度/范围未改，检查选定NPC仅走一个统一动作入口。另直接编译生产MapLegendPatches，执行Unity已销毁对象仍有托管引用、原生CheckMarkup提前返回、主菜单标签、地图两设备分支和共享页恢复的生命周期回归；使用引擎边界替身，不启动游戏。
Lan/Transport有--friends-cache、--oversize-join、--compatibility选择；LanServer有--custom-types、--initialization-audit选择。这些是真实本地UDP/子进程检查，按网络相关任务选择，不作为每次整理的默认全量回归。
三个Native脚本可以直接调用，默认读本机游戏和对应生产bin；换机器传-GameDir/-PluginPath。
TE2_GAME_DIR环境变量同时为测试编译和TestPaths运行期指定游戏位置；也可构建时-p:GameDir覆盖HintPath，但需要游戏路径的命令行参数仍需同步。

## 已移除的历史检查

- QolManifestChecks：指定新旧版本之间强制设置数量/默认值不变的一次性比较。
- NetworkTargetResolverChecks.cs：无项目的临时探针，仍引用已不存在的旧输入保存补丁。
- 5个旧脚本：verify-group-fold、verify-hud-display、verify-inventory-discard、verify-map、verify-multiplayer。它们仍断言旧字段、旧分页/归属或旧RPC扩展/备份机制；本轮实际静态执行均失败，不作为当前实现的通过标准。
- 旧MultiplayerChecks：模拟已淘汰的房间属性/ACK和RPC扩展机制，缺少当前NetworkApi/QolPeers/HostProfilePolicy，已不能编译。当前协作规则保留在CrossMod的协调生命周期检查中，但不能据此宣称覆盖了全部QoL联机行为。
- Pause旧场景替身：直接读写房间暂停属性、旧热键和旧加载假设，不再模拟当前能力确认/协调收尾。保留原套件中仍有效的13项PauseState检查，删除其旧RuntimeStubs与GamePause/KeyboardActions链接。

本轮10个保留项目编译通过；选择性运行AutoLoad5、PauseState13、ChatCheat20、ModMenu文本28、Input123项及三个Native脚本通过。未执行其他完整业务/UDP回归，未启动游戏。ChatCheat仅补齐既有替身对生命周期/启动扫描的适配，依赖检查允许ModMenu>=1.8.0，原生解析读正式构建的菜单DLL；未改生产代码。

发布脚本的必要离线验证：python -B tests/CrossMod/Release/test_release.py -v。
其工作目录固定work/CrossMod/release-checks，23项Steam上传检查完全模拟SteamCMD，覆盖用户名全局变量优先、多选分隔/去重/顺序、单进程单次登录批量上传、批量缺失VDF整体拒绝及失败后逐项ID同步、交互选择、默认预览、取消、无效输入重试、账号/工具提示及终端输入输出继承。覆盖缺失VDF/ID直接报错、不生成模板或ZIP、Create/Update选择、首次写回及失败后保留ID、更新可选字段/多行/BOM/CRLF保留、重复准备不改字节及凭据隔离。无需真实账号或SteamCMD，不向平台发送请求；不把本地解析写成真实平台渲染通过。

AutoLoad来源切换入口：dotnet run --project tests/TE2_AutoLoad -c Release --no-build -- --sources。它使用Steam替身与隔离文件，包含原生ABI元数据核对，不调用真实Steam SDK。
BootstrapChecks.cs复用该入口与同一测试项目，复制实际AutoLoad合包到固定sandbox的数字工坊目录，检查自身整包跳过、与三个普通模组并存、更新/取消/切换和普通受保护包拒绝；先构建AutoLoad生成当前release，不新增测试根目录或调用真实SDK。
来源检查包含直接删除mock条目和删空有效清单后的卸载/恢复；--release-paths接受当前用户的任意订阅数（包括零个），不固定四个，并检查清单不包含环境、AutoLoad自身或服务器条目。

已搜索工作台标记：`dotnet run --project tests/TE2_Qol/DeskMarks -c Release`；实际游戏/Harmony补丁发现：`powershell -NoProfile -ExecutionPolicy Bypass -File tests/TE2_Qol/Native/verify-desk-marks.ps1`。后者使用隔离x86宿主，仅发现7个补丁，不执行Unity detour或游戏渲染。

QoL标记强度迁移也包含在ModMenu的`--migration-core`：通过正式QoL DLL调用绑定前C#迁移计划，覆盖历史布局清理、旧开关转0/75、已有新值优先、重复迁移与非法值保留原文件。JSON不再重复维护迁移计划。

包裹检查：`dotnet run --project tests/TE2_Qol/SwagBags -c Release`；实际游戏/Harmony发现：`powershell -NoProfile -ExecutionPolicy Bypass -File tests/TE2_Qol/Native/verify-swag-bags.ps1`。仅校验生产钩子及真实原生元数据/补丁发现，不执行Unity detour或真实打开包裹。

QoL界面性能改动原生接线用 `powershell -NoProfile -ExecutionPolicy Bypass -File tests/TE2_Qol/Native/verify-ui-performance.ps1` 验证。用实际游戏和Harmony DLL初始化HUD/地图的字段访问器，发现HUD和菜单生命周期补丁。DeskMarks替身检查禁用、非激活或相机排除的网格无属性块操作，并在重新可见时仍渲染原标记。两者均不测量Unity实际帧耗时。

统一区域输入（ModMenu 2.0 / QoL 1.46）：Input 的 --routing 直接编译生产路由，检查页面/细分 activeIn、同键确定性优先、区域取消、释放不穿透、同屏隔离、HUD 原生入口及按住期间改键；既有完整 Input 检查继续覆盖绑定与设备保存。运行前构建对应测试项目。
原生入口检查：powershell -NoProfile -ExecutionPolicy Bypass -File tests/TE2_ModMenu/Input/Native/verify-routing.ps1。隔离x86进程使用真实游戏/Harmony DLL，发现 GetButton/Down/Up、GetNegativeButton/Down/Up 与 GetAxis/Raw 的字符串及整数重载、制作更新和私有字段，不执行Unity detour或游戏。
QoL Tooltip 检查只验证浏览和物品操作业务，旧QoL的原生拦截/优先级断言已移至ModMenu路由检查；Resize --inventory-controller 验证新生产接线与既有导航。

绑键穿透回归：构建 Input 测试项目后运行 `dotnet run --project tests/TE2_ModMenu/Input -c Release --no-build -- --capture`。34项直接编译生产录入锁和路由，覆盖独占区域及activeIn拒绝普通动作、主菜单/关卡、普通/系统UI玩家、按钮全阶段/负方向/轴/指针屏蔽、物理RB仍可录入、手柄与键鼠长按结束后消费松开当帧、延迟轮询及正常恢复；真实游戏IL确认T17TabPanel通过两处GetButtonUp切页。未执行Unity输入或真手柄操作。

原版按键隔离与默认恢复：Input 的 --storage 直接编译NativeBindingPersistence，17项检查覆盖普通原生保存禁止、明确默认交易才能写入、隐藏/退役映射、出厂键位、取消前的草稿接线、其他设备保留与断开时拒绝提交。--capture扩展至46项，覆盖LT静止0/-1、通用HID端点、录入释放与其他轴持续活动时UI恢复；完整Input新增LB/RB默认检查，共393项。Native verify-routing同时验证实际SaveControllerMap保存拦截的签名及Harmony发现。替身检查不调用真实存档写入，不等于Unity实机验证。

LT/RT冲突重试回归：Input --capture现91项，新增两扳机0/-1/+1静止值的“按下→冲突→仍按住→松开→重录→首次释放”矩阵、延迟创建录入器时复用弹窗前静止值，以及正式DLL中Conflict调用Retry而不重建采样器的接线。目标是成功录入后不需要额外按一次触发器来解除UI锁；不代替真实手柄实测。

区域目录与作者接入（ModMenu 2.0持续完善）：Input `--routing` 现100项，覆盖原生随身子页、NPC子页、四类容器、同屏页面独立、集合/旧别名兼容、切页持键取消和前端/对话框输入消费。Menu `--migration-core` 现106项，新增22个区域及集合名称通过实际声明加载器读取、SDK目录一致、动作ID/page保留、大小写与录入保留区拒绝。范围和命名以 `src/TE2_ModMenu/SDK/README-ModMenu.txt` 的“activeIn 区域目录”为准；不等于Unity/真手柄实测。

旧新版输入差异修复：Input `--routing` 现202项，新增慢速模拟轴正负方向/三种动作类型的连续值和0.5/0.35阈值轨迹，真实键鼠/手柄映射的确认→离开HUD→同键场景/别名/轴/指针消费、后续按住/松开/新按键、同屏独立和无QoL原生UI回退。`--capture` 现168项，新增LT/RT静止0/-1/+1、Edit前已持按、有/无历史采样的矩阵，并检查正式运行时确实在Edit前持续采样。全部使用引擎边界替身，不执行真实存档写入或替代Unity实机验证。

HUD左摇杆导航回归：Input `--routing` 现224项，新增启用的原生人物移动轴与UIHorizontal/UIVertical及下划线别名重叠的正负方向检查，覆盖轴和正负按钮入口、左右摇杆独立、肩键、十字键/键盘与左摇杆同时操作、原生确认及消费，以及暂停/普通面板/地图保持原生导航。真实游戏IL确认GetRawMoveVector同时读取GetAxisRaw、GetButtonDown和GetNegativeButtonDown，避免只测试自定义轮询遗漏原生UI通道。

nativeInputs声明与统一路由：
```
dotnet run --project tests/TE2_ModMenu/Input -c Release --no-build -- --native-inputs
dotnet run --project tests/TE2_ModMenu/Menu -c Release --no-build -- --native-inputs
```
Input现31项验证无模组基础回退、示例左杆范围声明、多来源合成、原生/显式/旧映射API的统一范围、真实出厂移动轴分类、跨页面声明、多模组交集和恢复、范围改变时持按保护、右杆两重载及场景→HUD连续入口、原改键ID保留。Menu现61项通过实际声明加载器检查全部目录ID、native-only、空范围、严格字段/类型/别名/未知ID/重复项拒绝、SDK示例及QoL不再屏蔽HUD左杆、个人/未知CFG保留、真实启停撤销与重应用、正式DLL加载及读接口接线。BepInEx测试配置固定写入work/TE2_ModMenu/checks/native-bootstrap，不接触游戏配置。运行前构建对应生产DLL与测试项目，SDK示例也需先构建。

HUD焦点由QoL轮询管理，原生方向连接清理与还原：
```powershell
dotnet run --project tests/TE2_Qol/Resize/SplitScreen -c Release -- --hud-navigation
```
直接编译生产清理和快照代码，检查6/12/18格、隐藏克隆与独立手持位、重复刷新、原始导航恢复、复制前恢复及复制后重新清理，确保无关格子不变。Resize --inventory-controller同时核对HUD不再接WireNavigation、右杆/LB/RB直接计算焦点以及打开页面的背包仍保留方向连接；没有执行Unity真实导航。

输入性能优化与同帧失效：
```powershell
dotnet run --project tests/TE2_ModMenu/Input -c Release -- --performance
python tests/TE2_ModMenu/Input/Performance/compare.py
```
--performance检查18项：每次独立查询只做一次鼠标命中、原生同帧采样共享、无分配玩家查找、同帧原生值变化/新HUD或提示/玩家移除/映射更新/文本焦点变化立即可见，以及旧改键持按和首次松开继续受保护、保护结束后回收。--routing/--capture/--storage/--native-inputs仍覆盖优先级、消费、模拟轴迟滞、录入、保存隔离和声明启停。
compare.py从Git 4df308c读取优化前源码与固定检查边界，在work/TE2_ModMenu/input-performance构建前后两组，不读取个人CFG、不启动Unity。固定720帧/两玩家/7个自定义动作，比较56260条状态与布尔/轴输出；单独用每帧40次空闲读取、0/7/24个动作统计射线、附加原生读取、映射枚举、玩家数组及.NET边界替身分配。数字不代表Unity/Mono分配或实机帧耗时，不比较FPS；发现轨迹差异直接失败。Tooltip检查默认关闭输入诊断并验证启用后的日志路径，正常物品使用不依赖诊断。
