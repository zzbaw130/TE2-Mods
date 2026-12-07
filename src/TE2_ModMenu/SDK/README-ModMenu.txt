TE2_ModMenu 1.16.0 —— 模组配置、统一输入、动态提示、配置迁移与生命周期 SDK

接入与构建
需要 BepInEx 5.4.21 x86、游戏原版程序集；目标 net35 / C# 7.3 / Unity 5.5。
业务模组依赖 [BepInDependency(MenuApi.PluginId,"1.14.0")]，自己的 DLL 和 名称.modmenu.json 放在同一目录；每个模组独立声明。
Awake 中调用 var menu=MenuApi.Load(this,"ExampleMod.modmenu.json")；menu.Get<float>("Gameplay","Rate") 返回菜单使用的同一个 ConfigEntry<float>。
统一声明负责配置、绑定与显示；游戏业务、玩家归属、房主权限、物品状态仍由模组检查。
菜单模组标题显示“本地化名称 v版本号”，版本直接读取 BepInEx 已加载插件的 Metadata.Version；无需在声明或配置中重复填写，停用但仍已加载的模组也显示其实际版本。
完整可编译示例在 SDK/ExampleMod：Plugin.cs、ExampleMod.modmenu.json，以及独立展示复杂转换的 MigrationExample.cs。
示例在仓库内引用 ModMenu 项目，在发行 SDK 中引用上两级的 TE2_ModMenu.dll；所有游戏依赖 Private=false。
修改 ExampleMod.csproj 的 GameDir 或传 -p:GameDir=游戏目录，然后 dotnet build ExampleMod.csproj -c Release。不要把个人 cfg 随插件分发。
仓库构建 ModMenu：dotnet build src/TE2_ModMenu/TE2_ModMenu.csproj -c Release；成品和完整 SDK 自动更新到 release/steam/TE2_ModMenu，不安装游戏或上传。

一份动作声明，键鼠与手柄共同使用
示例：
"actions": [
  {"id":"ToggleHint","name":"切换提示","nameKey":"Hints.Toggle","page":"map",
   "default":"F10","controllerDefault":"None","handler":"ExampleMod.Actions.ToggleHint"},
  {"id":"PreviewAxis","name":"预览轴","page":"map","kind":"axis","pollOnly":true}
]
public static void ToggleHint(InputActionEvent input) {
    // input.Player 是所属 Rewired.Player，input.Gamer 是本机玩家；input.State 是本次按下状态。
    // 在此切换该玩家的提示，或执行其他业务操作。
}

id 在本模组内稳定唯一，只允许字母、数字、_、-、.；pluginId 必须匹配 BepInPlugin GUID。
page 为按键设置分类：game / map / minigame / self / interaction；self 合并档案、制作与日志。
默认只在 page 激活；contexts 数组可追加这些页面及 pause。pause 仅作活动上下文，不能单独作为设置分类。
name/nameKey 控制显示名，不改身份；动作列表显示“模组名-动作名”。visible=false 隐藏行，仍保留输入和冲突检查。
default 为键鼠初始快捷键，例如 F10、P + LeftControl、Mouse1；省略或 None 表示未绑定。
controllerDefault 为可选的原版 Rewired 动作名，例如 Tag 或 UI_Submit。它从该玩家该手柄的现有原生映射解析默认物理输入；不写死 Xbox/PS/Switch 的按钮编号。
省略或 None 表示手柄初始未绑定，玩家仍能在设置中绑定。原版没有该动作或映射时也保持未绑定。
支持硬件语义默认值：gamepad:LeftShoulder、gamepad:RightShoulder、gamepad:LeftStickPress、gamepad:RightStickPress、gamepad:FaceWest、gamepad:RightStickUp、gamepad:RightStickDown、gamepad:DPadLeft、gamepad:DPadRight。
例如 "controllerDefault":"gamepad:LeftShoulder"。JSON和InputActionOptions.ControllerDefault使用相同格式；未知语义名称会报错。
语义通过实际Rewired物理元素名称解析，支持Xbox肩键/PS的L1、R1、R3/Switch肩键等别名及按钮/轴形式的十字键，不共用物理编号；右摇杆上下沿用原生垂直轴方向约定。原生硬件定义缺少可识别名称时保持未绑定，不猜其他厂商编号。
这些值只是默认值，显式改绑和清空优先；恢复默认后才重新采用声明值，提示仍按实际绑定查原生图标。
手柄动作与键鼠动作同时出现在同一设置界面；用户使用哪种设备就显示哪种设备的绑定。两类配置独立，不用开发者分别注册。
手柄按玩家、硬件 GUID 和硬件标识保存，使用原版支持的每一种设备映射和图标。相同玩家的同一硬件档案共用配置；Steam Input 转换后按游戏实际识别的设备保存。
这是输入框架能力，不新增驱动或游戏不存在的硬件映射；没有图标时回退 Rewired 物理按钮/轴名称。
设置沿用精简分类、合并原生动作及隐藏细项；右侧图标替换键名。恢复默认仅作用当前设备与当前分类，应用前保留草稿。
录入先等手柄回中，只接受当前玩家正在编辑的这一只手柄；键鼠和其他手柄不参与录入，超时取消，并等待新绑定松开后恢复导航。

kind 默认 button：按钮、扳机或有方向的轴都可以作为按键；kind:axis 接受整轴，保留连续正负值。
handler 可为本插件程序集内 public 类型的 public static void Method(InputActionEvent)；每个按下的本机玩家分别调用。
旧的 public static void Method() 仍可使用，并可由手柄触发；同一帧多名玩家同时按下只调用一次。涉及分屏归属时请使用新签名。
pollOnly:true 不自动调用 handler；省略 handler 也视为轮询动作。onRegistered 仍为 public static void Method()，仅用于注册通知。
sharedInputWith 数组允许与指定原生动作名或完整 pluginId/actionId 共用输入。它只解除对应冲突，不会自动消费或屏蔽原版行为。
不同活动页面可复用输入，同页默认检查冲突。多上下文动作会检查其活动页面；仅当业务确实互斥或共同处理时声明共用。
既有 legacy:{configFile,section,key} 与 legacyBindingIds 导入仍兼容，但新设计优先保持动作 id、page 和配置键稳定。

轮询与代码注册
var state=InputApi.Read(player,"ExampleMod","PreviewAxis");
// state.Down：按下；state.Held：按住；state.Up：松开；state.Value：连续输入值。
框架按玩家、动作和帧缓存，多处读取能看到同一按下。按钮值为 0/1；整轴保留 Rewired 校准后的正负值；键鼠快捷键作用于轴时提供 0/1。
轴按下/松开分别采用 0.5 / 0.35 阈值抑制抖动；Value 保留连续值，不等同于 Held。
自动检查关卡、本机玩家、活动页面、模组启停、窗口焦点、文本输入、该玩家的对话框及改键捕获；不可用时返回空状态。
进入页面、恢复焦点或重新绑定时，已经按住的输入需先松开再触发，避免误操作；不可用期间不发送业务松开事件。长按业务在页面关闭/失焦时也应取消自身状态。
只读取该玩家拥有的键盘、鼠标和手柄；同一动作接受这些已分配设备，合并输入不重复触发；多个轴取绝对值最大的输入，不相加。
InputApi.IsContext(player,InputPage.Map) 查询页面；InputApi.IsController(player) 查询当前提示/交互使用的设备。
InputApi.GetUiTarget(player) 返回该手柄玩家当前选中对象，或鼠标最上层 UI 命中；不扫描全场景，也不穿透遮挡。
业务可在该对象上 GetComponentInParent<InventoryItem>() 等，但必须继续核对组件/容器属于该玩家。没有对象时返回 null。
鼠标拖拽路径、指针命中的文字位置、焦点导航和滚动布局仍属于界面语义；逻辑动作及提示可以共用，复杂手势不会自动变成摇杆操作。

不使用 JSON 时，在 Awake 只注册一次：
InputApi.Register(this,new InputActionOptions {
    Id="ToggleHint",Name="切换提示",Page=InputPage.Map,
    KeyboardDefault=new KeyboardShortcut(KeyCode.F10),ControllerDefault=null,
    Kind=InputValueKind.Button
}, input => { /* 处理 input.Player 的动作 */ });
Contexts 可提供 InputPage[]；SharedInputWith 可提供 string[]；省略回调即轮询。
同一 pluginId/id 不可同时在 JSON 和代码重复注册；生命周期重新 Start 时无需重复注册。
现有 KeyboardApi.Register 保持兼容并获得手柄设置行。KeyboardApi.GetBinding/GetBindingLabel 仍只返回键鼠绑定，直接读取该接口的旧业务需改用 InputApi.Read 才能消费手柄。

一份本地化模板适配各种设备
声明 localization.strings：
"Hints.Footer": {
  "en":"[ACTION=ToggleHint] Toggle hints  [IN=UI_Cancel] Back",
  "zh-CN":"[ACTION=ToggleHint] 切换提示  [IN=UI_Cancel] 返回"
}
创建自己的 T17Text 后调用 PromptApi.Bind(footer,"ExampleMod","Hints.Footer")。
[ACTION=id] 引用当前模组的逻辑动作；[IN=原生动作名] 继续使用游戏原生提示；两种标记可以混用。
PromptApi.Bind 绑定语言模板，启用期间随游戏语言更新；设备切换及应用改键沿原生 T17Text 刷新路径更新键名/图标。控件必须使用所属玩家的原生 UI/事件系统，否则会显示错误玩家的提示。
PromptApi.Action(pluginId,id) 返回完整 [IN=mod:pluginId/id] 标记；PromptApi.Native(name) 返回原生标记。
动态拼接时用 PromptApi.SetText(text,template)，它开启原生输入标记处理；动态业务内容或语言变化时由调用者重建模板。手工刷新可调用 PromptApi.Refresh()。
只需要纯文字时用 PromptApi.GetBindingLabel(player,pluginId,id)。纯字符串不会自动刷新；显示时重新查询。
手柄图标按当前硬件和实际改绑的物理输入查询 TextIconManager；未绑定不伪造默认图标。无图标回退名称，停用/未知动作显示未绑定。
原生界面可能选择 Tag 与 Tag_PC 两个文本标签。改原生界面时，两条入口都接入同一模板；ModMenu 不会自动改写所有原版翻译标签。
QoL 的地图图例标题/页脚已采用这一方式，键鼠和手柄使用相同翻译、原生动作标记及新增动作标记。

版本化配置迁移
DLL 版本、schemaVersion 和 configVersion 含义不同：schemaVersion 固定 1，描述声明格式；configVersion 是本 cfg 的结构版本，只在迁移结构时递增。
普通功能更新、文案翻译、新增设置不需要提高 configVersion。default 仅用于没有记录的新项，不应用它覆盖用户已有值，尤其不能因升级自动套用推荐键位。
保持 pluginId、section、key、类型、动作 id 和 page 稳定。文案使用 labelKey/nameKey 修改；范围/单位/语义确需变化时明确提供迁移，不反复改用户配置。

JSON 的常见迁移示例：
"configVersion":1,
"migrations":[{"version":1,"operations":[
  {"op":"move","section":"Gameplay","key":"ExampleRate","toSection":"Gameplay","toKey":"Rate"},
  {"op":"remove","section":"Display","key":"LegacyHints"}
]}]
MenuApi.Load 在 Bind 当前设置之前执行迁移；不要再 Bind 已废弃字段或保留“兼容用”设置行。
未标记的旧 cfg 从版本 0 开始，按顺序执行尚未完成的步骤；直接跨多个发行版本升级也依次执行。必须保留从 1 到当前版本的全部步骤，空步骤可用 operations:[]。
move 在新旧键同时存在时保留新键，即使其值等于默认值，然后移除旧键。remove 只删明确指定项目；不按“当前未声明”批量删除，以免丢失延迟绑定、第三方或未连接手柄档案。
同一个 cfg 只使用一个迁移计划。内部 [_ModMenu]/ConfigVersion 标记只保存最后成功结构版本，不随 DLL 版本持续堆积兼容开关。
迁移在内存快照上完成并校验当前声明的类型/范围，再通过同目录临时文件原子替换；转换、校验或写入失败不提交新版本/旧键删除。
下次启动仍可重试；遇到比程序更新的结构版本会拒绝改写，避免降级程序破坏配置。发生错误会抛出异常，调用方应停止该模组初始化并查看日志，不捕获后强制保存旧默认值。
迁移不会积累备份；临时文件使用固定后缀并在本次操作结束时清理。BepInEx 后续保存会重新生成其管理的注释，不保证保留手工注释的原排版。

复杂转换、拆分/合并在独立模块中使用 C# 计划，示例见 MigrationExample.BeforeBind：
var file=new ConfigFile(path,false);file.SaveOnConfigSet=false;
ConfigMigrations.Apply(file,new ConfigMigrationPlan(1).Step(1,c=> {
    c.Transform("Old","RatePercent","Gameplay","Rate",raw=>
        (double.Parse(raw,CultureInfo.InvariantCulture)/100).ToString(CultureInfo.InvariantCulture));
    c.Remove("Old","RetiredOption");
}));
// 然后 file.Bind(...)，或 MenuApi.Load(this,manifest,file)。该 manifest 不重复声明另一份迁移计划。
Context 提供 TryGet/Contains/Set/Remove/Move/Transform。值为 BepInEx 的单行序列化字符串，数值转换使用 InvariantCulture，复杂业务范围需在 C# 步骤中自行校验并抛异常。
Transform 跨键时仍以已有目标优先；原地改同一个键可转换单位。拆分/合并可结合 TryGet、Contains、Set 完成，并显式 Remove 原键。
必须在绑定业务 ConfigEntry 之前运行。已被业务持有的绑定对象若会改变或删除，框架会拒绝迁移，避免内存引用和磁盘配置不一致。
迁移模块只做确定性的配置转换，不发网络请求、不改存档或安装文件。多人房间临时生效参数不应写回个人配置。
QoL 当前只移除三个已废弃布局项；ModMenu 绑定文件清理旧默认预设标记、归并旧分类记录，保留显式改键及全部手柄档案。既有未识别配置不会凭空清理。

设置声明
通用手柄设置交互（1.12.0）：开发者使用 settings 声明即可自动获得这些能力，不需另写手柄配置页。
上下选择模组组头，原生确认键（Xbox默认A）展开/折叠，再上下逐项选择。组头右侧启停按钮使用左右导航到达，不插入纵向配置序列。
每一行有明确高亮；在数值、布尔、枚举/choices项上，左摇杆或十字键左右直接改变待应用值，遵循步长、范围和只读权限；开关左关右开，按住不反复翻转；点击应用才保存。
字符串/快捷键等文本项仍使用原生键盘输入框，确认进入编辑；鼠标的输入框、滑条、加减按钮继续有效。
鼠标指向一行后切为手柄，按动作身份保留对应行，第一下上下移动或确认照常处理，不跳回列表顶部，也不先触发旧设备的改键弹窗。
角色移动和地图平移分别合并为“移动”，锁定该硬件原生角色移动的左摇杆轴，保留反转/校准，不能改绑或清空。不会把键鼠移动一起锁定。
历史手柄移动覆盖不再应用，但不删除其他键位记录或重置其他设备；游戏原生档案/存档映射仍不改写。无原生轴可解析的设备保留其现有原生映射，不猜物理轴编号。
手柄改键选择弹窗只显示“重新绑定/清空”，B直接返回；不额外显示返回按钮。返回、清空、录入结束后恢复原条目高亮和导航，不重复关闭原生弹窗或让同一个B松开继续关闭设置页。录入仍等待新绑定松开后才恢复操作。
弹窗使用普通显示文字，各按钮独立排列，关闭时还原共享原生弹窗的字体、位置、导航和本地化状态。1.13.0地图手柄默认十字键左右切图例、右摇杆上下缩放，释放原有肩键缩放；键鼠默认不变，已有显式改键保留。

settings 的 section/key/type/default 必填且不可重复。type 支持 bool/int/float/double/string/shortcut 及本程序集完整枚举名。
min/max 同时提供；step 为以 min 为起点的正步长。choices 为非空数组，不与 min/max 混用。默认及推荐值应满足范围和步长。
default 同时作为初始默认值和“原始”重置预设；recommended 用于推荐预设，省略时使用 default。预设只改变当前展开组的待应用值，应用才保存，不重写已有个人配置。
settings 只列公开配置项，按数组中的先后顺序显示；使用 labelKey 定义本地化名称、descriptionKey 定义说明，不再重复填写 original、visible、order、label、description。旧声明中的这些可选字段仍兼容读取，新声明与示例统一使用精简格式。
内部状态用 menu.File.Bind(section,key,defaultValue,description) 绑定到同一 cfg，保留已有键和值，不加入 settings。scope:local 是本地，host 是房主控制；访客 host 项只读，readOnly:true 始终只读。
descriptionKey 引用的同一份本地化说明供菜单与 cfg 注释共用；绑定配置时使用当前游戏语言，缺失翻译按声明的默认语言／英文回退。cfg 支持注释语法，由 BepInEx 从 ConfigDescription 写入，无需重复维护 description。菜单切换语言立即更新显示，cfg 注释在下次配置绑定保存时更新。
nameKey、labelKey、descriptionKey、actions.nameKey 必须引用本声明中的词条；显示翻译不改变身份、实际值或联机签名。
configFile 为 BepInEx/config 下的 .cfg 文件名，不能含目录；省略时使用 pluginId.cfg。
settings/actions/localization 可以组合或单独声明。已有标准 BaseUnityPlugin.Config 可自动枚举，自定义 ConfigFile 用 MenuApi.Register 注册。
支持 ConfigDescription 范围/列表以及 RecommendedValue/OriginalValue/Step/Scope 标签，兼容 ConfigurationManagerAttributes 的常用显示元数据，不执行 IMGUI CustomDrawer。
字符串、快捷键和数值使用当前玩家的原生输入框；未点击应用不保存，空白、格式错误、越界或步长不符阻止整批应用并保留文本供修正。

本地化
localization.defaultLanguage 默认为 en；strings 为文本键到各语言字符串的字典。
支持 en/de/fr/es/ru/it/zh-CN/ja/ko，也支持游戏原生枚举名与 zh 别名；文本键区分大小写，语言别名不能重复。
LocalizationApi.CurrentLanguage 优先遵循原生 LanguageOverride，否则使用游戏语言，不读取 Windows 界面语言。
查找顺序：当前语言、defaultLanguage、en、文本键；菜单最后可回退 label/name 原文。
menu.GetText(key)、menu.FormatText(key,args)，或 LocalizationApi.GetText(pluginId,key)/FormatText(pluginId,key,args)。编号占位符可重排，字面花括号写 {{ 和 }}；参数错误抛 FormatException。
GetText 返回显示文字，普通 T17Text 用 SetNonLocalizedText，不要再次当作原版翻译标签处理。语言变化时业务自行刷新，或使用 PromptApi.Bind。
框架不向原版全局词典注入业务键，不会自动翻译未声明的物品和文本。

统一启停
Awake 读取配置并 menu.SetLifecycle(new Runtime(this))；独立 Runtime 实现 IModLifecycle.Start()/Stop()，避免 Unity 自动额外调用 MonoBehaviour.Start。
Start 安装自身补丁、事件和界面；Stop 检查业务条件并清理，成功返回 StopResult.Ok(reason)，失败返回 StopResult.Failed(reason)。Stop 须接受重复及未完整启动的状态，Start 异常时框架会尝试清理。
menu.IsEnabled、menu.SetEnabled(bool)、MenuApi.IsEnabled(pluginId)/SetEnabled(pluginId,bool) 查询/更改状态。异步收尾完成后用 NotifyChanged 刷新已打开页面。
启停立即执行；该模组未应用设置须先应用/放弃。停用阻止托管动作、输入继承和指针过滤；不删除绑定/翻译，不动态卸载程序集，也不自动切换其他依赖模组。
默认用原 cfg 的 [ModMenu]/Enabled 保存偏好；可传现有本地 ConfigEntry<bool> 给 SetLifecycle 复用并自动隐藏。业务自行保护 Update、取消长按/协程和释放事件，自己的 Harmony 只 UnpatchSelf。

复用原版输入与指针
InputApi.RegisterInputInheritance(owner,id,targetPage,sourcePage,actionNames,enabled,available)（1.12.0）统一继承原生动作：参数页面为 InputPage，返回 IDisposable；键鼠和所有所属手柄共同生效，各自沿用原配置。
例如地图业务借用游戏 Tag：InputApi.RegisterInputInheritance(this,"MapTag",InputPage.Map,InputPage.Game,new[]{"Tag"},()=>true,root=>Focused)。模组 Stop/卸载时 Dispose，业务自行管理启用谓词和实际标记逻辑。
仅激活被请求的原生动作，不启用同类别的攻击等无关操作；停用/退出目标页面时恢复原始映射和启用状态。它不会自动把鼠标位置转换为手柄光标，也不会代业务拦截原版动作。
SDK/ExampleMod.AttachMapTagInputs 给出可编译调用示例，未默认启用，调用者须拥有相应业务且保存/释放返回句柄。
KeyboardApi.RegisterInputInheritance 继续保持原来的键鼠继承范围；旧业务无需更改，只有需要手柄继承的功能改用 InputApi 入口。不要为同一个功能同时注册两份。
KeyboardApi.GetActionInput(player,actionName,ControllerType) 返回 MappedActionInput {Held,Pulse}；按钮 Pulse 仅按下帧为 1，相对轴保留变化量，禁用/解绑不响应，重复映射不叠加。
KeyboardApi.GetButtonExcept(player,actionName,excludedDevice) 在接管某类设备业务后保留其他设备路径；不会自动替换游戏业务函数。
ButtonReleaseGate 每个消费方各持一份；Read(player,action) 按原生映射只交付一次松开，或 Step(down,held,up) 接受其他来源。失焦/关闭页面时 Reset。
KeyboardApi.RegisterInputInheritance(owner,id,targetPage,sourcePage,actionNames,enabled,available) 返回 IDisposable；临时继承来源动作和改键，业务自行决定可用性，卸载时 Dispose。
KeyboardApi.RegisterPointerFilter(owner,id,priority,filter) 返回 IDisposable；T17Button 点击按优先级从高到低过滤，返回 false 表示消费，卸载时释放。
合成点击先 FilterPointerClick(button,eventData)，允许后只 Invoke 原生 onClick 一次，避免再次 OnPointerClick 重复过滤。
QoL 的随身移动、地图缩放和标记仍由 QoL 负责，不往 ModMenu 加业务开关。BetterKBM/KeyboardTweak 已退役，不再分发或作为接入依赖。

联机与扩展
host 设置经框架 settings-v1 通道同步；ConfigMirror 保留访客个人值，离房/换房/房主变化时恢复。保存本地配置不能把临时房主值写回个人设置；结构/范围不一致拒绝该组。
SettingsProvider 提供 Refresh/EffectiveValue/ReadOnly/Hint/Maximum/Validate/Confirm/Applied 等钩子，经 menu.SetProvider 注册；HandlesNetwork=true 表示业务自己同步。
MenuApi.NotifyChanged(pluginId) 通知远端/业务生效值变化。应用先整批校验；异常可恢复配置，不能撤回已删除物品等不可逆业务，业务必须自行安排收尾。
NetworkApi.Register(owner,"my-protocol-v1",OnMessage) 返回 IDisposable；回调签名 void OnMessage(int actorId,int messageKind,object payload)。每模组一个通道，卸载时释放。
GetSupport(actorId,pluginId,protocol) 返回 Pending/Supported/Unsupported；GetMods(actorId) 返回已确认清单副本，包含 Id/Version/Protocol，空数组不等于未安装。
Send(actorId,pluginId,messageKind,payload) 只发给已确认同协议客户端，返回 bool，payload 使用 Photon 支持的类型。
Generation/GetSessionToken(actorId) 用于失效业务缓存；发行版本与通信协议独立。握手只存内存/房间标准属性，定向事件不缓存；业务仍检查发送方、权限、所有权及数据合法性。
缺少框架、业务模组或不兼容协议按不支持处理，迟到合法握手仍可确认；不把自定义消息广播给原版客户端。早期物品初始化/存档兼容仍由业务自己的握手管理。

验证范围
本版本以 Release 构建、隔离输入/配置迁移检查和 SDK 示例编译验证；未启动游戏或安装 DLL，未声称 Xbox/PS/Switch 真机均已测试。

动作使用场景与手柄导航（1.14.0）
JSON actions 可声明 scopes 数组：world（场景操作）、inventoryHud（背包HUD）、inventoryPanel（随身/容器物品界面）、menu（菜单）、map（地图）。省略时沿用原有宽泛范围；空数组、未知名称或非数组会被拒绝。C# 使用 InputActionOptions.Scopes 的 InputUseScope 标志组合，默认 Any。它是在 contexts 页面之外进一步约束输入，不改变动作ID、按键档案或配置结构版本。
例如消耗品动作使用 contexts:["game"]、scopes:["inventoryHud"]；追踪物品使用 contexts:["game","self","interaction"]、scopes:["inventoryHud","inventoryPanel"]。两类设备共用场景声明。运行时 InputApi.Read 会在场景外失效，重入时不会把一直按住的键当作新按下。游戏页按当前玩家的手柄选中/鼠标最上层命中区分场景与背包HUD，随身/容器页归为物品面板；业务代码仍须检查具体物品、可用性和归属。
键鼠与手柄编辑器按声明的场景是否可能重叠判断冲突，不拿改键界面当前没有选中物品作为允许共享的理由。原生UI_Save等只用于其他页面的动作不再阻止背包改键；两个同时作用于同一背包物品的动作仍会冲突。SharedInputWith 只声明允许复用输入，实际优先级/消费仍由业务实现；不要为消除提示把所有动作声明为共享。
InputApi.ReadRightStick(player) 返回已校准、按该玩家当前手柄硬件元素解析的右摇杆 Vector2，上为正Y；没有活动且已分配的手柄时为零。支持 gamepad:RightStickHorizontal / RightStickVertical 全轴语义默认值，不使用固定Xbox按钮/轴编号；页面、死区、长按重复、锁定优先等由界面管理。
InputApi.FocusUi(player,target) 同步该玩家事件系统及原生设备切换的焦点缓存；target=null 清除焦点与恢复缓存。业务应仅移动自己的界面焦点，并在关闭、切设备、失焦或卸载时释放，不接管其他玩家/弹窗。
原生 HUD_CycleLeft / HUD_CycleRight 仅在手柄游戏页提供改键，继承/默认映射为空，显式个人改键不被覆盖。右摇杆HUD浏览、工作台跨面板导航属于QoL的界面行为，ModMenu提供设备、场景和焦点能力。ExampleMod 的 InspectSelectedItem 演示同一场景声明及轮询，ReadRightStick/FocusSelected 示例方法不会自行启动导航或装备物品。
同版本完善：手柄默认把该设备原生随身菜单按钮分配给 Hotkey_CraftingMenu（制作），Open Ingame Menu/档案默认解绑；已有明确的个人改键/解绑仍生效，若个人档案键占用原生入口则不重复给制作分配同一默认键。原生手柄图谱缺少制作动作时，仅在临时映射及编辑器补充真实制作动作ID，键鼠映射、游戏原生存档图谱及配置结构版本不变；编辑器、运行时、冲突检查共用该补充映射。带背包页面及手持位的空间导航仍由QoL实现。
设备专属动作：JSON actions 可用 controllerOnly:true，C# 使用 InputActionOptions.ControllerOnly=true。只在手柄改键页显示，键鼠改键/冲突列表不加入该动作，InputApi.Read不会读取它的键鼠绑定，KeyboardApi.GetBinding也返回未绑定；省略时继续两种设备共用。ExampleMod.InspectSelectedItem展示手柄独有的选中物品轮询，其他示例动作仍为统一输入。
gamepad:FaceNorth是顶部面键语义默认值：Xbox Y、PS三角、Switch X，按设备的硬件标识和元素名称解析，不固定按钮编号；无法识别则未绑定，允许玩家自行修改。选中物品动作的scopes不与原生CombatTargetting/Tag/ShowNamePlates等场景动作冲突，实际复用时业务须消费原生场景输入直到松开（QoL的物品追踪/tooltip提供实例）；同一选中物品上的确认、返回、丢弃等仍检查真实冲突。SharedInputWith只用于明确实现优先级的复用，框架不会自行替业务屏蔽所有原生方法。

同版本默认映射修正：游戏页隐藏的 TertiaryInteraction 与键鼠默认规则一致，继承/原生默认改为未绑定，避免残留的顶部面键先吞掉制作快捷键；显式保存的手柄键位不覆盖。附近物体互动与菜单快捷键的消费先后由业务处理，QoL在游戏页为制作/档案/日志/地图/暂停保留完整按键周期，HUD/tooltip浏览仍先消费自己的输入；框架不全局禁用场景互动。

原生轮询的场景查询：InputApi.IsScope(player,InputUseScope.World / InventoryHud / InventoryPanel / Menu / Map) 使用与声明动作scopes相同的实时判定，支持标志组合；没有有效玩家返回false。游戏页区分该玩家手柄实际选中物体与鼠标最上层命中，物品面板按随身/交互上下文判断。该接口只查询使用场景，仍须由业务检查生命周期、失焦、对话框及释放保护。绕过InputApi.Read直接读取GetButton/GetAxis时，必须自行检查此场景，否则“允许同键、不同场景”的声明无法阻止自己的原生轮询穿透。ExampleMod.ReadWorldTag提供可选查询示例，不自动接管游戏标记；QoL多标记同时遵守此查询及HUD/tooltip松开保护。

物品操作默认位置：gamepad:LeftStickPress为左摇杆按下（Xbox LS、PS L3、Switch左摇杆按下）；gamepad:FaceWest为物理左侧面键（Xbox X、PS方块、Switch Y），优先按原生元素语义/形状解析，再按设备字母布局匹配。两者适用于JSON与InputActionOptions.ControllerDefault，未知元素保持未绑定；不会覆盖显式个人改键或解绑，恢复默认/继承时采用新默认。
手柄改键从进入录入开始最长3秒；冲突只重新等待松开及选键，不延长本次截止时间。超时继续使用原有关闭和焦点恢复流程，仅允许当前手柄录入；键鼠录入时限不变。
现有组合能力：键盘录入、KeyBinding保存/轮询及原生映射已有Ctrl/Shift/Alt/Command等修饰键加一个主键的基础支持，可同时按多个修饰键。鼠标录入当前忽略修饰键，任意两个普通键和手柄组合键尚未实现。组合扩展还需统一处理主键单独动作与组合动作的优先级、录入等待、冲突及提示；不要据此声明手柄组合支持。
