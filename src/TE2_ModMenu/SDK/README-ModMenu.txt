TE2_ModMenu 2.0.0 —— 模组配置、统一输入、动态提示、配置迁移与生命周期 SDK

接入与构建
需要 BepInEx 5.4.21 x86、游戏原版程序集；目标 net35 / C# 7.3 / Unity 5.5。
业务模组依赖 [BepInDependency(MenuApi.PluginId,"2.0.0")]，自己的 DLL 和 名称.modmenu.json 放在同一目录；每个模组独立声明。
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
  {"id":"ToggleHint","nameKey":"Hints.Toggle","page":"map","activeIn":["map"],
   "default":"F10","controllerDefault":"None"},
  {"id":"PreviewAxis","nameKey":"Hints.Axis","page":"map","activeIn":["map"],"kind":"axis"}
]
// 在模组或界面的 Update 中轮询所属玩家；不注册处理回调，也不向路由器反馈业务结果。
if(InputApi.Read(player,"ExampleMod","ToggleHint").Down) ToggleHint(player);

id 在本模组内稳定唯一，只允许字母、数字、_、-、.；pluginId 必须匹配 BepInPlugin GUID。
page 只决定改键项显示在哪个分类：game / map / minigame / self / interaction；self 包含档案、制作、日志。
activeIn 为必填非空数组，明确动作生效范围，支持上述全部 page 选项及 pause。pause 仅作活动区域。page 不隐式追加到 activeIn。
例如 page:"game",activeIn:["game","self"] 表示在游戏分类设置，在游戏页和全部随身子页生效。
activeIn 区域目录（名称区分大小写；集合名匹配该集合的全部子区域）
设置分类 page 与输入区域 activeIn 是两个维度。增加区域无需增加改键分类，也不会改变既有动作 id/page 和个人绑定。
每名玩家同一时刻只有一个实际区域：先识别独占绑键、弹窗/暂停/地图等原生状态，再识别原生物品提示，最后识别当前随身/交互子页或游戏焦点。
下面列出全部推荐名称；缩进表示集合关系，末端项表示可独立选择的区域：

  game                         游戏集合（场景、背包HUD、游戏物品提示）
    game.world                 场景，未聚焦背包HUD或物品提示
    game.hud                   正常游戏的背包HUD焦点
    game.tooltip               正常游戏的物品提示焦点
  self                         随身集合（全部随身子页及随身物品提示）
    self.panel                 全部随身子页，排除物品提示焦点；兼容未细分的随身页
      self.profile             自己的档案（CharacterInformation）
      self.crafting            制作（CraftingMenu）
      self.journal             日志任务与提示（JournalFavoursMenu / JournalHintsMenu）
    self.tooltip               随身界面中的物品提示焦点
  interaction                  交互集合（NPC、容器及交互物品提示）
    interaction.panel          全部交互子页，排除物品提示焦点；兼容未细分的交互页
      interaction.npc          以下全部NPC子页，不含容器或物品提示
        interaction.npc.profile  NPC档案（CharacterInformation）
        interaction.npc.gift     送礼（GiftingMenu）
        interaction.npc.pockets  口袋/搜身（LootingMenu，包含倒地NPC）
        interaction.npc.shop     商店（ShopMenu）
        interaction.npc.quest    接取/交付任务（FavourMenu及其子类，包含Robinson）
      interaction.container    以下全部原生容器，不含NPC或物品提示
        interaction.container.desk     工作台
        interaction.container.toilet   马桶
        interaction.container.bag      物品包裹（SwagBag）
        interaction.container.cutlery  餐具容器（原生枚举拼写Cutlrey，对外统一cutlery）
    interaction.tooltip        交互界面中的物品提示焦点
  map                          地图
  minigame                     小游戏
  pause                        暂停及关卡内设置
  menu                         以下两类菜单集合
    menu.frontend              主菜单/前端菜单
    menu.dialog                原生对话框

另有跨页面集合：panel = self.panel + interaction.panel；tooltip = 三类物品提示；* = 全部普通区域。
绑键录入 BindingCapture 为框架保留独占区域，不可写入 activeIn，不属于 *；录入和结束后的松键保护期间普通动作均不会收到此次输入。
22个可命名的末端区域之外，尚未识别的随身/交互页只落入各自 panel 集合，不猜成档案或NPC；其子页今后扩充不会破坏集合声明。

选择原则与边界
- 整个分类都能用：选 game / self / interaction / map / minigame；pause 也可直接选择，但只作输入区域，不作 page 分类。
- 只在某个页面用：选 self.crafting、interaction.npc.shop、interaction.container.desk 等具体名称。
- 页面内共用的背包仍属于当前页面。例如制作页右侧/下侧背包属于 self.crafting，工作台的玩家背包属于 interaction.container.desk。
  self.panel 和 interaction.panel 表示页面范围，不能替代“选中了物品”的业务判断；空格子、页签按钮等同样处在该页。
- 物品提示拥有焦点后，当前区域变成相应 tooltip，底层 self.crafting 等不再匹配。需要在提示内继续处理就显式追加 self.tooltip 或 tooltip。
  tooltip 只按来源大类划分，不提供 self.crafting.tooltip 等未实现名称；提示业务仍自行判断物品、可用性和归属。
- menu.frontend / menu.dialog 已接入路由，显式声明后可在相应菜单轮询，不要求正在关卡中。需有对应本地 Gamer/Rewired 玩家；不会把系统玩家输入广播给全部玩家。
- 输入框正在编辑时，自定义动作统一暂停，避免打字触发快捷键；失焦、换页、切设备、修改绑定或停用时取消旧手势，松开后新按键才恢复。

示例（省略 id、默认键等不相关字段）：
  "page":"self", "activeIn":["self.crafting"]
    在随身分类设置，只在制作页处理；档案、日志和物品提示不会抢占此键。
  "page":"interaction", "activeIn":["interaction.container.desk"]
    只在工作台页面处理，包括该页面的玩家背包；不覆盖NPC口袋或马桶。
  "page":"game", "activeIn":["game.hud","panel","tooltip"]
    在背包HUD、所有随身/交互页面以及物品提示处理；业务仍检查当前目标是否可操作。
  "page":"game", "activeIn":["game","self","interaction","map","minigame","pause"]
    跨整个关卡操作区域，不覆盖主菜单和对话框。

旧名称仅作兼容别名，范围不缩窄、不重写个人绑定：
  world -> game.world；inventoryHud / game.inventoryHud -> game.hud
  self.inventory -> self.panel（历史上就是全部随身页，并非只指背包）
  interaction.inventory -> interaction.panel（历史上同时包括NPC和工作台等容器）
  game.itemTooltip / self.itemTooltip / interaction.itemTooltip -> 对应的 game.tooltip / self.tooltip / interaction.tooltip
  inventoryPanel -> panel；itemTooltip -> tooltip
新增声明与示例使用推荐名称；无需再配置 contexts / scopes / handler / pollOnly / sharedInputWith。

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
设置沿用精简分类、合并原生动作及隐藏细项；右侧图标替换键名。恢复默认作用当前玩家、当前设备的全部分类与隐藏原生项，应用前保留草稿；原版映射只处理当前玩家；键鼠模组配置沿用全局共享结构，手柄只处理当前玩家的硬件档案，其他原生玩家映射及手柄档案保留。
录入先等手柄回中，只接受当前玩家正在编辑的这一只手柄；键鼠和其他手柄不参与录入，超时取消，并等待新绑定松开后恢复导航。

kind 默认 button：按钮、扳机或有方向的轴都可以作为按键；kind:axis 接受整轴，保留连续正负值。
kind:tap 用于同一区域里由业务一次性解释短按/长按的手势。状态仍返回 Down/Held/Up，不延迟派发；框架允许业务通过 ReadNative 读取该手势的原生 UI_Drop，默认原生读者仍被屏蔽。QoL 的 HUD 短按使用、长按丢弃使用此形式；业务决定何时使用或丢弃。
JSON 不再使用 contexts、scopes、handler、pollOnly、sharedInputWith。所有声明动作均由模组轮询。onRegistered 仍为可选注册通知，不参与输入路由。
同一物理输入在一次按下到松开期间只属于一个自定义动作：修饰键更多的组合优先，随后更窄的 activeIn 优先；同优先级按完整动作ID排序，结果不受轮询先后影响。
改键编辑器继续提示同区域的自定义动作冲突。自定义动作可与原生键复用，实际触发时由框架消费原生输入；跨区域可复用。业务判定不能执行时，本次输入也不会重新分配给其他动作。
区域、焦点、设备或绑定变化会取消当前手势并等待松开，含松开所在帧，防止退出提示后继续关闭底层菜单。普通角色移动保留原生启用映射；右摇杆/UI操作按当前区域隔离。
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
    Id="ToggleHint",Name="切换提示",Page=InputPage.Map,ActiveIn=InputArea.Map,
    KeyboardDefault=new KeyboardShortcut(KeyCode.F10),ControllerDefault=null,
    Kind=InputValueKind.Button
});
用 InputApi.Read(player,"ExampleMod","ToggleHint") 轮询；不注册业务处理回调。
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
SDK 按 Release 构建、隔离输入/配置迁移检查和示例编译验证；这些检查不代替 Unity 内界面操作或 Xbox/PS/Switch 真手柄测试。

操作区域与手柄导航（2.0.0）
ModMenu 从原生页面、该玩家事件系统的选中对象及鼠标最上层命中识别区域。物品提示由原生 T17ItemTooltip / CraftingTooltip 层级识别；QoL 进入/退出提示浏览时移动正常 UI 焦点，不向框架注册“现在能处理吗”之类回调。
InputApi.IsArea(player,InputArea.SelfCrafting / NpcShop / Desk / Frontend / Dialog 等) 查询实际区域；支持标志组合。InputApi.CurrentArea 返回单个细分区域；未识别子页返回 SelfPanel / InteractionPanel，未识别原生状态返回 None，不冒充主菜单。查询不消费输入。
C# 集合使用 InputArea.Game / Self / Interaction / SelfPanels / InteractionPanels / NpcPanels / ContainerPanels / Panels / ItemTooltip / Menus。原有 SelfPanel / InteractionPanel / InventoryPanel / Menu 的数值保持不变，IsArea、ActiveIn、ReadNative、ReadRightStick 均兼容其原有集合范围；具体页判断请用 IsArea，不用 CurrentArea==SelfPanel 代表整个随身集合。
InputApi.ReadNative(player,"UI_Cancel",InputArea.ItemTooltip) 返回归属该区域、带松键保护的原生输入状态；Button / ButtonDown / ButtonUp 是相应快捷查询。ReadNative 在交付前即占用当前原生映射对应的物理输入，默认原生按钮/轴及指针不能再执行同次输入；占用保持到物理键松开当帧结束。离开原区域、弹窗或改键不会提前释放，下一次独立按键才恢复；业务无需返回执行结果。仅有HUD焦点且没有输入被接管时，保留原生HUD的UI/导航输入。普通 Rewired GetButton/GetAxis 会经过默认路由，已经被自定义动作或 ReadNative 消费的同一物理键得到空输入。普通/负方向按钮、轴的字符串和整数动作ID入口均接入。
InputApi.ReadRightStick(player,area) 读取已校准、按玩家当前手柄硬件元素解析的右摇杆 Vector2，上为正Y；无活动手柄或不在指定区域返回零。InventoryHud 消费者允许从 World 读取，以便右摇杆首次进入背包。死区、格子选择、长按重复仍属于界面业务。
InputApi.FocusUi(player,target) 同步该玩家事件系统及设备切换焦点缓存；target=null 清除焦点。业务只移动自己的界面焦点，在关闭、切设备、失焦或卸载时释放，不接管其他玩家或弹窗。
原生 HUD_CycleLeft / HUD_CycleRight 仅在手柄游戏页提供改键，默认分别为物理左肩键LB/L1和右肩键RB/R1，已有明确个人改键保留。手柄制作默认继承该设备原生随身菜单按钮，Open Ingame Menu 默认解绑；显式改键/解绑优先。原生图谱缺少制作动作时，临时映射和编辑器补充真实动作ID，不修改原版存档图谱。
controllerOnly:true 只在手柄改键页显示且只读取手柄，键鼠不参与冲突。gamepad:FaceNorth 为顶部面键（Xbox Y / PS三角 / Switch X），按硬件语义解析，不固定按钮编号。
旧 C# KeyboardApi.Register / InputActionOptions.Contexts、Scopes、SharedInputWith 和回调签名保留二进制接入兼容；新代码使用 ActiveIn 与轮询。使用 ActiveIn 时，声明范围直接决定区域，Page 仅作设置分类。既有 RegisterInputInheritance 是原生映射继承功能，不参与自定义输入可处理性或执行结果反馈。

物品操作默认位置：gamepad:LeftStickPress为左摇杆按下（Xbox LS、PS L3、Switch左摇杆按下）；gamepad:FaceWest为物理左侧面键（Xbox X、PS方块、Switch Y），优先按原生元素语义/形状解析，再按设备字母布局匹配。两者适用于JSON与InputActionOptions.ControllerDefault，未知元素保持未绑定；不会覆盖显式个人改键或解绑，恢复默认/继承时采用新默认。
手柄改键从进入录入开始最长3秒；冲突只重新等待松开及选键，不延长本次截止时间。超时继续使用原有关闭和焦点恢复流程，仅允许当前手柄录入；键鼠录入时限不变。
现有组合能力：键盘支持Ctrl/Shift/Alt/Command等修饰键加一个主键，同时满足时优先选择修饰键更多的动作。鼠标录入当前忽略修饰键，任意两个普通键和手柄组合键尚未实现。

绑键录入隔离：InputArea.BindingCapture 是框架最高优先级的独占区域，覆盖主菜单与关卡设置。普通动作仍按 activeIn 匹配，既有整页或 * 均不包含此保留区，不需要各模组逐项添加录入配置；它不作为业务 JSON 的 activeIn 选项。原生及系统UI玩家的映射按钮、正负方向、轴和指针点击也统一服从该区域。录入器继续直接读取物理键鼠/指定手柄；录入结束、冲突或超时后，输入需回到中立，并消费首次中立当帧的松键/点击事件，下一帧才恢复底层界面操作，避免RB等松开时切换设置页。

按键保存隔离：普通改键、解绑和退出设置时，只保存TE2_ModMenu.bindings.cfg，不允许T17UserDataStore.SaveControllerMap写回原版映射或其KnownActionIds。原版其他全局设置和游戏存档照常保存；原有读/写入口的临时映射恢复保护保留。
只有用户点击按键页“默认”再“应用”，才允许当前玩家/当前设备的出厂原生映射写回GlobalSave；枚举全部原生类别和布局，不受菜单可见性限制，退役的现存映射清空，包含原生隐藏动作。模组的同设备全部页面/隐藏绑定同时回到inherit，未访问过但已存储的手柄键也覆盖；其他玩家的原生映射或其他手柄档案保留，键鼠模组配置继续全局共享。取消或离开时丢弃默认草稿。原版与模组的默认可以不同：原版保存原始出厂映射，运行时副本再应用模组默认和输入策略。
手柄录入按物理按钮及相对静止值检测中立；支持LT/RT静止在0、-1或端点的设备。成功录入后只追踪本次输入到释放，不再用“任意手柄元素仍有输入”锁住整个UI；消费释放当帧后恢复导航。

扳机录入会话：在打开改键选择弹窗时记录中立值，重新绑定与录入锁使用同一份记录；发生冲突时只重新等待松开，不重新创建中立值。避免将仍按下的LT/RT或其返回中立的反向边沿当成新的默认位置/按键，成功录入后首次释放即可退出独占区。

输入回归修复（2.0.0持续完善）：模拟轴按0.5进入、0.35退出，缓慢跨阈值可正常产生按下/保持/松开；阈值前的连续值仍交给范围内优先级最高的动作。手柄静止位置在进入绑键前由框架记录，录入和冲突重试复用同一快照；没有历史样本且原生轮询已活跃时先等待回到中立，松开不能被录成反向扳机。样本只在内存中按设备保留，断开/框架退出时清理，不写校准或个人改键文件。

QoL通过nativeInputs声明背包HUD的左摇杆优先移动人物：ModMenu按声明从原生UI横纵导航的物理来源中排除当前启用的Move_Horizontal/Move_Vertical手柄轴，同时保留其人物移动。只排除重合轴，原生确认/返回、十字键和键盘导航仍可正常回退；右摇杆与LB/RB按已有区域接口浏览物品。普通面板、暂停和地图导航不套用此限制。这属于原生物理输入路由，actions.activeIn只约束自定义动作；删除game.hud不会关闭原生UI模块的左摇杆导航。无配置/映射写入，也不要求业务注册可用性或反馈执行结果。


原生输入声明 nativeInputs（2.0.0）
原生输入放在与 actions/settings 同级的 nativeInputs 中。actions 注册可改键的自定义动作；nativeInputs 引用ModMenu已知的原生输入路由，只声明作用范围，不创建新动作、按键行、默认键或第二份键位存储。
例如QoL只调整左摇杆原生UI导航，不让它在game.hud中移动物品焦点：
  "nativeInputs": [
    {"id":"ui.navigate.leftStick", "activeIn":["game.world","self.panel","interaction.panel","map","minigame","pause","menu"]}
  ]
其他来源不受此条目影响：人物移动、右摇杆浏览、肩键、十字键和键盘仍使用各自规则。
每项严格只有 id 和 activeIn。id 区分大小写，必须在下列框架目录中；同一模组不能重复id。activeIn 必填数组，沿用前面的区域名称和旧别名；[]明确禁用此路由，不表示继承。缺省整个条目表示不调整它。bindingCapture不可声明，*不包含绑键独占区。
不要填写page/default/controllerDefault/name/nameKey/handler等字段。原生分类、原生改键存储ID、已有明确改键/解绑保持不变，物理来源从当前玩家实际原生映射及设备语义解析，不固定手柄按钮或轴编号。

框架路由目录（可用InputApi.GetNativeInputIds()读取，返回独立、排序的数组）
以下来源路由默认在全部普通区域可被读取；实际交付还受接收者、原生启用映射、模态状态及调用者范围约束：
  player.move.leftStick          人物移动的手柄移动轴
  player.move.keyboard           人物移动的键鼠输入
  player.move.controller         其他手柄移动输入，例如Walk按钮
  ui.navigate.leftStick          原生UI横纵导航中的移动摇杆轴
  ui.navigate.rightStick         原生UI横纵导航中的右摇杆轴
  ui.navigate.dpad               可识别的十字键/帽开关
  ui.navigate.keyboard           原生UI横纵导航的键盘来源
  ui.navigate.mouse              原生UI横纵导航的鼠标按钮来源
  ui.navigate.controller         其他或无法识别语义的手柄导航来源
  ui.confirm                     UI_Submit
  ui.cancel                      UI_Cancel/UI_Close/Cancel/Close
  ui.secondary                   UI_Drop/UI_PutIntoHidden
  ui.other                       其他UI及页签导航输入
  player.interact                PrimaryInteraction/Pickup/Open/Use等场景交互
  player.combat                  Attack/Block
  player.target.toggle           CombatTargetting锁定切换
  player.target.axes             CombatTarget_*目标方向轴
  player.tag                     Tag
  player.names                   ShowNamePlates
  player.shortcut.keyboard       键鼠打开档案/制作/日志/地图/暂停
  player.shortcut.controller     手柄打开上述界面
  hud.cycle                      HUD_CycleLeft/HUD_CycleRight
  ui.browse.rightStick           InputApi.ReadRightStick两个重载的右摇杆浏览通道
  native.other                   未单独分类的原生动作
ui.navigate.*区分UIHorizontal/UIVertical以及UI_Horizontal/UI_Vertical中的物理来源；ui.browse.rightStick是业务读取右摇杆的接口。两者不是同一条读取通道，应按目标选择。

原生自动接收者与输入优先规则也使用同一张表。普通模组通常无需调整这些条目：
  native.dispatch.other              默认：场景、HUD、随身/交互面板、前端
  native.dispatch.gameplay           默认：场景、前端
  native.dispatch.ui                 默认：全部普通区域，排除三类物品提示焦点
  native.dispatch.movement           默认：全部普通区域，排除暂停/对话框（仍需原版启用相应映射）
  native.dispatch.shortcut.keyboard  默认：全部普通区域，排除暂停/对话框
  native.dispatch.pause              默认：全部普通区域，排除物品提示
  native.dispatch.map                默认：地图，为原生地图动作增加自动接收权限
  native.dispatch.minigame           默认：小游戏，为小游戏动作增加自动接收权限
  native.reserve.shortcuts          默认：场景，手柄菜单快捷键优先于同次场景动作
来源范围回答“哪个输入可用”，接收者回答“原版流程可否自动处理”；ReadNative显式读取仍需符合来源范围和调用者区域，不会通过修改调用参数越过声明。允许输入不等于强制执行业务，也不会启用原版尚未启用的ControllerMap。

启停、合并与松键
ModMenu加载声明后自动安装规则，模组只需继续MenuApi.Load和既有轮询，无额外注册、逐帧可用性回调或执行结果反馈。未附加生命周期的模组在加载期间视为启用。规则随模组生命周期Running状态生效；停用/启动失败时撤销，恢复其他启用模组的声明或框架默认范围。
同一路由有多个启用模组声明时取交集，与加载顺序无关。显式声明替代该条目的缺省范围，多个声明相互约束；交集为空时禁用该路由，并记录诊断警告。不会以执行失败为由把同次输入再交给另一个动作。
InputApi.GetNativeInputAreas(id)查询当前合并后的范围；查询不消费输入，不生成CFG或绑定项。
原生字符串/整数按钮、正负按钮、GetAxis/GetAxisRaw、ReadNative、ReadRightStick及KeyboardApi.GetActionInput/GetButtonExcept等旧映射读取接口都服从这套规则；被排除的来源在合成原生轴之前移除，其他合法来源仍正常交付。来源与框架原生接收者共同决定可用性，按键消费和释放保护仍由ModMenu完成。
范围变更、失焦或切页取消旧手势，重新允许后不能把仍按住的输入作为新操作。框架保留声明化入口：HUD肩键、目标锁定和右摇杆允许从场景进入HUD（相关activeIn也须包含game.world，仅game.hud表示进入后才允许）；右摇杆从场景进入HUD时保持同次连续浏览，其他跨区按既有保护处理。
无area参数的ReadRightStick也经过同一路由，要求对应本地Gamer及有效输入状态，不再绕过范围/录入/失焦保护直接读取硬件。仅用于判断物品、可否使用或放入容器等条件仍留在业务代码中。
目前声明只在加载时解析；手改JSON下次启动生效，不覆盖既有个人CFG、按键或存档。直接读取底层硬件或程序直接调用打开菜单等业务入口不等于原生按键路由，需通过相应适配接口接入。
