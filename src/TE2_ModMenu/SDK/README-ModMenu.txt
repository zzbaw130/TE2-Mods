TE2_ModMenu 1.10.1 —— 模组启停、配置、联机权限、键鼠／手柄映射和本地化

这是统一的模组菜单与键位配置基础插件。业务模组通过统一声明提供自己的配置和新增动作，通过API复用现有动作输入。
按键设置会根据当前玩家最近使用的设备，在同一界面自动显示键鼠或当前手柄；切换设备保留各自尚未应用的修改，点击“应用”统一保存，取消或离开时按原版确认流程放弃。
手柄列表沿用键鼠列表的精简分类、同类动作合并与排序；主要互动统一配置拾取／打开等原生动作，次要互动统一配置使用等动作，隐藏不重要的原生细项但保留其映射。更改一个分组合并项会同步修改对应原生动作，重复备用槽位清空；恢复默认仍分别使用各动作的原生值。
有原生图标的绑定直接在每行右侧显示图标并替换键名文字；多个不同绑定并排显示，未知输入回退名称。当前设备和操作说明仅作提示，不占用上下导航；切换分类或设备后重连新列表的导航并恢复当前选中位置。
手柄选择条目后可重新绑定或清空；录入前松开按键和摇杆，录入只接受该手柄，键鼠和其他手柄无效。整轴动作只接受摇杆轴；按钮动作可绑定按钮或有方向的轴（含扳机），保留原生轴方向及反转信息。12秒无输入取消录入，新按键松开后才恢复菜单操作。
手柄按当前玩家、Rewired硬件GUID和硬件标识分别保存到TE2_ModMenu.bindings.cfg的“手柄绑定”节，不修改键鼠配置或原版存档里的映射。临时连接编号变化后仍读取同一硬件档案；相同玩家的相同硬件档案共用配置，与原版保存粒度一致。
原版能够识别并提供映射的手柄均使用各自的原生映射，不限定Xbox／PS型号；经Steam Input等转换后的设备按游戏实际识别的硬件档案保存。没有专用图标时显示Rewired物理按钮／轴名称，不猜测Xbox按键图标；本功能不新增手柄驱动或原版不存在的硬件映射。
游戏／地图／小游戏／随身／交互的设置分类继续保留；恢复默认只影响当前设备、当前设置分类，读取Rewired原生默认映射。公共动作在游戏分类设置。此版本仅开放原版手柄动作，声明中的actions和KeyboardApi仍为键鼠接口；QoL新增动作及各界面的手柄操作后续另行适配。
每个业务模组各自提供一份“名称.modmenu.json”，并放在自己的DLL旁。不是所有模组共用一个全局JSON。
例如：TE2_Qol/TE2_Qol.dll + TE2_Qol.modmenu.json；TE2_ChatCheat/TE2_ChatCheat.dll + TE2_ChatCheat.modmenu.json。

配置输入（1.9.0）
模组配置页不再显示ModMenu自身的配置分组，内部配置与键位功能继续由框架维护。
string/shortcut使用游戏原生T17InputField，并绑定当前玩家的输入事件系统；无choices限制的数值也可直接输入，保留加减按钮和滑条。
折叠分组或关闭页面时清理输入状态并恢复原生按键映射，避免隐藏的输入框继续占用控制。
例如LAN的Connection/ServerAddress可以输入域名或IP，ServerPort直接输入1～65535的整数；LAN声明与业务代码无需修改。
编辑和预设只改变待应用值，点击“应用”才校验并保存。空白、格式错误、越界或不符合声明step的数值会阻止整批应用，不会静默截断或覆盖原值；无效内容保留供修正。
本次只更新独立发行包及工坊源，不替换当前游戏DLL。保留现有订阅状态，下次正常启动由AutoLoad同步。尚未游戏内实测输入交互。

统一启停（1.8.0）
1.8.1：业务通过SetEnabled完成异步收尾并NotifyChanged后，当前已打开页面同步刷新组头开关和Stop原因，不必重新打开设置页。两个Start/Stop接口保持不变。
模组配置的每个组头新增启用/停用按钮，立即执行，不需要再点应用。先应用或放弃该模组尚未提交的配置修改，再切换启停。其他模组的待应用修改保留。
接入IModLifecycle的模组由框架管理启动、停止、真实运行状态和配置中的启用偏好。DLL仍由BepInEx加载，不动态卸载程序集。ModMenu核心不可关闭，未接入的插件显示不支持启停；AutoLoad等预加载组件不在游戏内管理。
Stop返回StopResult.Ok(reason)才显示已停用并保存偏好。StopResult.Failed(reason)保持启用，向用户显示原因；异常显示错误并允许重试清理。启停幂等，切换期间禁止重入。Start抛异常后框架尝试调用Stop清理部分初始化，所以Stop须接受重复或未完整初始化的状态。
硬依赖处于停用状态时不能启动依赖它的模组；仍有启用中的模组依赖它时不能停用。不自动级联改变其他模组。
停用会阻止框架托管的动作触发、pollOnly GetBinding输入、输入继承及指针过滤；保留实际改键记录和翻译。配置页仍可查看停用模组的配置，但不能编辑或应用业务设置。
默认在模组原有cfg的[ModMenu]/Enabled保存启用偏好，不新增独立运行文件。可把自己的现有本地ConfigEntry<bool>传给SetLifecycle作为同一个偏好；该项自动隐藏，不再重复展示开关，也不作为host同步项。

最小接入方式（以下接口已实现）：
var menu=MenuApi.Load(this,"ExampleMod.modmenu.json");
menu.SetLifecycle(new Runtime());
class Runtime : IModLifecycle {
    public void Start() { /* 安装本模组的补丁、订阅事件、创建界面 */ }
    public StopResult Stop() {
        /* 先检查条件，不允许停止时return StopResult.Failed("原因")；
           允许后释放本模组的补丁、事件、协程、异步请求与临时界面。 */
        return StopResult.Ok();
    }
}
Awake只读配置并注册生命周期，不提前安装业务补丁。可用menu.IsEnabled或MenuApi.IsEnabled(pluginId)保护自身Update；menu.SetEnabled(bool)或MenuApi.SetEnabled(pluginId,bool)返回同一StopResult。
建议用独立Runtime类；若插件本身实现IModLifecycle，须显式实现void IModLifecycle.Start()，避免Unity另外自动调用同名Start造成重复启动。补丁应使用本模组持有的Harmony实例并UnpatchSelf，不能依赖未知owner的全局静态安装。使用新接口需BepInDependency(MenuApi.PluginId,"1.8.0")。
SDK/ExampleMod有可编译的Start/Stop完整示例，仓库内使用项目引用，发行包中的SDK可引用旁边的ModMenu DLL。业务恢复由模组负责，框架不会猜测如何恢复物品、玩法状态或存档。

安装与迁移
需要BepInEx5.4.21 x86。先把旧BepInEx/plugins/te2_KeyboardTweak/te2_KeyboardTweak.dll移出plugins，再安装新版，防止两份输入补丁同时执行。
上下文改绑、取消绑定、输入焦点修复由ModMenu管理。地图名称/提示/鼠标缩放、右键使用丢弃和档案快捷键补齐由独立TE2_BetterKBM提供；随身移动也由BetterKBM提供。不再安装旧KeyboardTweak。
自身配置：BepInEx/config/TE2_ModMenu.cfg；实际改键：TE2_ModMenu.bindings.cfg。
基础插件只迁移te2_keyboardbindings.cfg中的改键及“未绑定”记录；QoL首次导入旧行走值；BetterKBM首次导入原QoL/ModMenu的缩放值与旧地图名称/物品改键，后续已有值优先。旧文件保留，不再参与后续覆盖。
QoL>=1.24.0和BetterKBM>=1.0.0依赖TE2_ModMenu>=1.3.0；ChatCheat只需TE2_ModMenu>=1.1.0，保留原te2qol.cfg、TE2_ChatCheat.cfg和业务联机/存档路径。

统一声明示例（ExampleMod.modmenu.json）
{
  "schemaVersion": 1,
  "pluginId": "ExampleMod",
  "name": "示例模组",
  "configFile": "ExampleMod.cfg",
  "settings": [
    {"section":"Gameplay","key":"Rate","label":"倍率","type":"float",
     "default":1,"original":1,"recommended":1.25,"min":1,"max":3,"step":0.25,
     "scope":"host","description":"由房主统一设置。"},
    {"section":"Display","key":"ShowHints","label":"显示提示","type":"bool",
     "default":true,"original":false,"recommended":true,"scope":"local"}
  ],
  "actions": [
    {"id":"ToggleHint","name":"切换提示","page":"map","default":"F10",
     "handler":"ExampleMod.Actions.ToggleHint"}
  ]
}

插件代码
[BepInDependency(TE2_ModMenu.MenuApi.PluginId, "1.1.0")]
在Awake中：var settings=TE2_ModMenu.MenuApi.Load(this,"ExampleMod.modmenu.json");
然后settings.Get<float>("Gameplay","Rate")取得ConfigEntry<float>，业务代码直接读其Value。
配置类型、说明、范围和预设不必在C#重复声明，不必写菜单UI、按键轮询或改键存储。
动作处理器必须是本插件程序集中的public类型的public static void无参方法，例如ExampleMod.Actions.ToggleHint。
功能本身仍由业务代码实现，JSON负责声明配置与绑定，不能凭空实现游戏行为。
完整可编译模板随本包位于 SDK/ExampleMod；源码位置为 src/TE2_ModMenu/SDK/ExampleMod。示例在源码中引用 ModMenu 项目，在已发布包中引用上两级的 TE2_ModMenu.dll（Private=false）。

公共字段
schemaVersion固定1；pluginId必须匹配BepInPlugin GUID；name为组名；configFile为BepInEx/config内的.cfg文件名，不允许目录或路径穿越。
settings、actions、localization可以组合提供，也可以只提供其中一项。configFile可省略，默认为pluginId.cfg。
JSON随插件分发，用户实际值仍在.cfg中，已有值不会被默认/推荐覆盖。不要分发个人cfg。

settings字段
section/key/type/default必填；相同section/key不能重复。
type支持bool/int/float/double/string/shortcut，以及本插件程序集中的完整枚举类型名。
min/max一起提供用于数值范围；step为正步长，以min为起点。默认/原版/推荐必须符合范围和步长。
choices为非空取值数组，不能与min/max同时使用。枚举自动展示所有成员。
original：原版按钮填入的值；recommended：推荐按钮填入的值；未声明时均使用default。
default只控制首次生成的值；预设只改变待应用值，点击应用才生效。
scope：local为本地，host为房主控制；访客host项只读。离线可编辑。
label/description：行名及悬停说明；order越大越靠上；visible=false隐藏；readOnly=true始终只读。
shortcut为“主键 + 修饰键”，例如P + LeftControl，None为未绑定。游戏动作优先放actions，而非另建快捷键配置项。

actions字段
id为本模组内稳定唯一的标识，只允许字母、数字、_、-、.；改名会改变用户改键记录的身份。
name为按键设置中的简洁名称；default为初始快捷键或None。
page为动作出现的设置页面：game、map、minigame、self（档案/制作/日志合并）、interaction。
默认只在page触发；contexts可增加活动页面，并额外支持pause（暂停菜单）。
handler为“命名空间.公开类.公开静态无参方法”。只能调用声明插件自己的程序集，不执行字符串脚本。
可选onRegistered采用同样的处理器形式，注册成功后执行；可用于停用旧按键检测。
可选legacy:{configFile,section,key}仅在初次未改绑时导入旧快捷键，不写旧文件。
绑定支持修改、清空、恢复默认；不同界面可用相同按键，同一活动界面检查冲突。
失焦、输入文字、改键确认弹窗、未进入关卡时不分发；业务处理器仍需检查自己的房主权限、角色状态和游戏规则。
QoL暂停已合入其TE2_Qol.modmenu.json，在游戏界面显示“游戏暂停”，默认F9，同时可在地图/随身/交互/小游戏/暂停界面触发。QoL不再检测原始F9。
代码注册替代：TE2_ModMenu.KeyboardApi.Register(owner,id,name,KeyboardPage.Map,new KeyboardShortcut(KeyCode.F10),callback)。GetBindingLabel(pluginId,id)可查询当前键名。

localization字段（需要TE2_ModMenu>=1.6.0）
每个模组独立声明自己的额外文本，不必处理游戏语言或读取翻译JSON。例如在根对象中添加：
"localization": {
  "defaultLanguage": "en",
  "strings": {
    "Hints.Toggle": {"en":"Toggle hints", "zh-CN":"切换提示", "ja":"ヒントを切り替え"},
    "Hints.Count": {"en":"{0} hints", "zh-CN":"{0}条提示"}
  }
}

代码复用Load返回的MenuConfig：
var menu=MenuApi.Load(this,"ExampleMod.modmenu.json");
string caption=menu.GetText("Hints.Toggle");
string message=menu.FormatText("Hints.Count",3);
不持有MenuConfig时，也可调用LocalizationApi.GetText("ExampleMod","Hints.Toggle")及FormatText(pluginId,key,args)。
必须先由模组MenuApi.Load注册自己的声明；推荐在Awake加载，后续显示时取词。

支持游戏原生九种语言：en、de、fr、es、ru、it、zh-CN、ja、ko；也接受原生枚举名English/German/French/Spanish/Russian/Italian/Chinese/Japanese/Korean，中文另接受zh。语言名不区分大小写；同一词条不能用别名重复声明同一语言。
LocalizationApi.CurrentLanguage返回上述规范语言代码。优先遵循原生LanguageOverride，否则调用游戏GetLanguageIndex（Steam游戏语言选择），不读取Windows界面语言。
查找顺序：当前语言 → defaultLanguage（省略时en）→ en → 文本键。不会任意选取其他语种。菜单引用最后优先使用已有name/label/description字面值，再回退键名。
文本键区分大小写，只在所属模组内查找；不同模组可使用相同键。译文必须为字符串，可用空字符串主动隐藏文本，支持JSON的换行转义。
FormatText使用编号占位符{0}/{1}，可在译文中重新排列；数字格式使用当前游戏语言文化。花括号字面量用{{和}}；调用者须提供对应参数，格式或参数错误抛出FormatException。

菜单引用无需业务代码：根nameKey翻译模组组名；settings[].labelKey/descriptionKey翻译行名和说明；actions[].nameKey翻译动作名。
例如动作声明中添加"nameKey":"Hints.Toggle"。引用必须指向本JSON已声明的文本键，拼错会在绑定任何配置前报错。
这些可选字段覆盖界面显示，原name/label/description继续作为最终回退。没有这些字段的旧JSON保持原样。
pluginId、section、key、action id、scope、handler、默认值与choices实际值不参与翻译，改语言不会改变配置身份、联机签名或改键记录。

GetText/FormatText返回已经翻译好的显示文字；T17Text应使用SetNonLocalizedText(text)（需要原生输入标记时显式传true），不要再把结果传给SetLocalisedTextCatchAll或Localization.Get，否则原版可能显示M:缺失标签。
每次调用按当前语言解析，不缓存翻译结果；业务自己创建的界面应在显示/刷新时重新取词。ModMenu的配置和按键设置在重新打开/填充时更新文字；不自动替业务刷新已显示的文字。
该功能只提供额外文本词典，不向原版全局翻译表注入键，也不会自动翻译原版物品或未声明文本。现有模组需要逐步补充自己的翻译。
SDK/ExampleMod提供完整中英文声明和可编译调用示例。

联机与扩展接口
普通host设置由TE2_ModMenu通过Photon房间属性te2modmenu.settings.v1自动同步；运行时ConfigEntry.Value采用房主值。
ConfigMirror保留访客个人值，保存本地设置或调用ConfigFile.Save时保护个人host值；离开/换房/房主变更时恢复个人值。新房主使用自己的个人配置。
结构或取值范围不一致时拒绝该组。同步帧和签名按配置变化缓存，不逐帧扫描场景；暂停时网络继续运行。
SettingsProvider提供Refresh、EffectiveValue、ReadOnly、Hint、Maximum、Validate、Confirm、Applied等业务钩子，通过settings.SetProvider注册。
HandlesNetwork=true表示业务模组自己同步。QoL使用此模式保留容量、晚加入和存档握手，不得再用通用同步提前修改玩家容器。
NotifyChanged(pluginId)通知业务远端值变化。配置应用先整批校验，可弹确认；异常恢复配置值，但不能撤回业务代码已经删除的物品等不可逆行为。
极早的角色/物品初始化需要业务自己的网络握手，通用参数同步不替代物品RPC和存档协议。

兼容与参考
没有JSON的旧插件仍可自动枚举标准BaseUnityPlugin.Config；自定义ConfigFile可调用MenuApi.Register。
兼容ConfigDescription的范围/列表及RecommendedValue/OriginalValue/Step/Scope标签，支持ConfigurationManagerAttributes中的Browsable/ReadOnly/DispName/Description/Order，不支持IMGUI CustomDrawer。
JSON是本项目的统一协议，参考标准BepInEx ConfigurationManager元数据约定：https://github.com/BepInEx/BepInEx.ConfigurationManager
旧*.keybinds.json不再单独扫描，请把actions数组移进该模组自己的*.modmenu.json。
本次仅做编译和合并/迁移必要检查，未自动启动游戏进行实机联机测试。

1.1.1：按键设置新增推荐预设（保留游戏/小游戏和第三方动作，调整地图、随身及交互导航）；默认恢复原版出厂键位。档案页补齐快捷键关闭，使用已映射动作。QoL智能存放可通过可选委托桥屏蔽其背包右键操作，不改变未安装QoL时的行为。

1.1.2：档案快捷键在所有随身页统一处理切页/关闭。QoL1.22.1仅由ModMenu物品主操作入口分发智能存放，不再叠加自己的鼠标转移Hook。

1.1.3：保存模式诊断。原版切换入口、有效模式赋值、全局保存偏好首次加载及UI模式重置发生变化时记录前后模式、调用来源、当前选中/鼠标指向控件和单机/联机状态；切换尝试未改变模式也记录。只观察，不修改存档模式或输入。
日志标识：[save-mode]。同时写入BepInEx/LogOutput.log与BepInEx/TE2_ModMenu/save-mode.log；后者追加保存，游戏重启不会覆盖，不包含存档内容或输入文本。
1.2.0：业务与输入映射解耦
随身界面移动、地图鼠标缩放步长的配置与实现均属于QoL，ModMenu不读取这两个业务开关。原生鼠标缩放绑定仍隐藏，不新增鼠标缩放设置行。已有动作应复用，不要另建重复键位；原生没有的动作继续在业务模组自己的名称.modmenu.json的actions中声明。

新增API（需要依赖TE2_ModMenu>=1.2.0）：
1. KeyboardApi.RegisterInputInheritance(owner, id, targetPage, sourcePage, actionNames, enabled, available) -> IDisposable。
   按目标页面临时继承来源页面的指定原生动作及现有改键；enabled由业务配置决定，available(InGameRootMenu)由业务规则判断当前是否允许，可能收到null。没有业务注册时不额外激活移动等动作。配置/页面/可用性改变会更新映射，稳定状态不反复重建；插件卸载应Dispose。它不会自动清空界面选格/切页绑定。
   QoL示例：Self <- Game，动作Move_Horizontal、Move_Vertical、Walk；QoL负责暂停、文本输入、对话、角色和页面限制。框架只组合输入，不认识“随身移动”业务。
2. KeyboardApi.GetActionInput(rewiredPlayer, actionName, controllerType) -> MappedActionInput { Held, Pulse }。
   从当前有效的Rewired动作来源解析设备输入。按钮Pulse仅按下帧为1，相对轴保留变化量；已解绑/禁用映射不响应，重复映射不累计为多次操作。物理设备兼容转换属于框架，业务不得直接读取固定鼠标键或滚轮。
3. KeyboardApi.GetButtonExcept(rewiredPlayer, actionName, excludedDevice) -> bool。
   业务接管某种设备的已有动作后，可在对应原生行为入口保留其他设备，防止同一动作执行两次。读取动作本身不会自动替换游戏业务函数；业务效果与接管范围仍由所属模组负责。
   QoL缩放读取ZoomIn/ZoomOut的鼠标Pulse，再应用配置步长；原生键盘/手柄缩放、地图拖动保留。代码可跟随映射变化，但原生鼠标缩放项不向用户新增展示。
4. 自定义动作继续沿用每模组JSON actions + public static void业务处理器。配置与键位声明格式兼容现有模组，不需要把业务写进ModMenu。
1.3.0：业务键鼠行为拆到TE2_BetterKBM，核心仅负责配置、按键映射、焦点正确性及通用接口。保存模式诊断回归QoL，日志原路径不变。以下规则覆盖旧版本说明中的归属。

按键手势与鼠标事件扩展（1.3.0）
actions可声明pollOnly:true，此时无需handler，框架只管理配置/冲突，不自动调用业务。业务通过KeyboardApi.GetBinding(pluginId,id)读取公开只读KeyBinding的Key、Modifiers、Down、Held、Up和ModifiersHeld()，自行检查页面/权限/焦点。IsContext(player,KeyboardPage)用于当前页面判断。
legacyBindingIds为旧TE2_ModMenu.bindings.cfg中精确的记录ID数组。仅当新记录不存在时导入第一个已有旧值，包含0:0（未绑定）和修饰键；后来重置inherit不会再导入，旧记录保留。
sharedInputWith为允许共用同一手势的动作名列表，可用原生动作名或其他模组的完整pluginId/actionId；只放业务确实互斥或统一处理的动作，其余仍按活动页面检查冲突。
KeyboardApi.RegisterPointerFilter(owner,id,priority,filter)提供原生T17Button.OnPointerClick的统一过滤链，返回IDisposable；优先级从高到低，返回false表示已消费/屏蔽。业务卸载需Dispose，失活owner自动跳过。
合成点击先调用KeyboardApi.FilterPointerClick(button,eventData)，返回true后只Invoke原生onClick一次，不再调用OnPointerClick重复过滤。QoL智能存放通过此接口注册，BetterKBM只管理改绑手势，无需了解扩容格子布局。
BetterKBM轮询动作示例见src/TE2_BetterKBM/TE2_BetterKBM.modmenu.json。现有Rewired动作继续通过GetActionInput/GetButtonExcept读取，鼠标缩放绑定保持隐藏，不新增重复改键行。

BetterKBM1.1.0：随身移动与地图原生Tag业务都通过RegisterInputInheritance注册（Self<-Game的移动动作，Map<-Game的Tag），ModMenu不持有这些功能的配置或游戏业务。

1.3.1：地图复用随身/交互的通用输入焦点过滤，标记等非UI按键不会切到楼层按钮选中状态；UI方向/确认和手柄仍可正常切换焦点。此修复归ModMenu，具体红叉业务归BetterKBM。

1.3.2：提供ButtonReleaseGate（每个消费方各持一份）。Read(player,action)按已有映射获取按键，按住/按下边沿后只交付一次松键，防止输入更新比渲染慢时在多个渲染帧重复触发。失焦、页面关闭或无效上下文应Reset；不会修改原生映射或键位。Step(down,held,up)可适配其他输入源。

键位列表（1.4.0）
主要互动（拾取、打开）与次要互动（使用）分别合并显示，改键同时应用到组内原生动作；三级互动独立。
档案、制作、日志单独显示，默认H/C/J；关闭（工作台、交互）默认Q。地图关闭固定Esc，Q仍可用于切换图例。
Esc原生动作固定且不显示为可改项。小游戏只显示左/右两项，保留原生左右输入方向。
已有明确自定义键位保留；继承/默认档案键与关闭键采用H/Q。鼠标轴显示实际滚轮/方向名称。

1.4.1：按键设置取消推荐按钮，默认按钮仅重置当前页面（点击应用后生效），保留其他页面及其待应用修改。
游戏页隐藏确认/物品主操作与隐藏/取出（仅右键，移除H），三级互动解绑并隐藏；档案H、制作C、日志J、停止互动Q、主要互动E、次要互动空格；攻击/格挡/锁定默认仅鼠标左/右/中键。移动方向名称保持原版。其余原有键位保持。
首次升级只迁移上述指定游戏动作的旧绑定，保留地图/随身/交互/小游戏及模组动作，后续用户改键保持。
原版放下是UI_Drop，长按丢弃选中背包/手持物品；停止互动是StopInteraction，结束场景交互，原版完整菜单打开时不执行。关闭菜单使用独立UI_Close（默认Q，Esc仍固定）。

1.5.0：模组额外注册动作自动显示“模组名-动作名”，JSON使用根name，运行时注册使用插件名称，省略通用TE2_前缀；不改变动作ID和实际绑定。actions支持visible=false：隐藏设置行，保留输入/绑定/冲突及当前页预设处理。
丢弃统一使用原生UI_Drop，默认仅鼠标右键，不再提供独立背包丢弃配置。背包消耗品使用由BetterKBM独立提供，默认右键；背包左键物品操作项隐藏。
游戏键位兼容版本2只将UI_Drop旧绑定迁为新默认，保留版本1后用户对其他动作的改键；旧MenuDrop记录保留但不再消费。

1.5.1：停止互动默认Z。地图页默认键盘平移/放大/缩小及图例显隐留空，上下楼W/S，向左/右切换图例A/D，拖动左键；隐藏的原生鼠标轴（滚轮缩放、拖动位移）保留。随身/交互页自身导航默认全部未绑定，继承的游戏通用H/C/J与关闭Q保留。已有明确改键不强制重置，默认按钮仍仅处理当前页面。模组配置初始全部折叠，点击组头展开，本次会话内保留手动展开状态。

1.5.2：可编辑的通用关闭键统一保存为游戏/native/UI_Close，默认Q。运行时将该键加入当前实际启用的UI键盘类别（缺失时使用Default），原生Esc入口保留，不再依赖原Backspace所在类别是否启用。设置页编辑、恢复默认和运行时共用该记录，原非Esc关闭源的显式改键/解绑只导入一次；旧cfg记录保留。地图关闭仍固定Esc，不添加Q，不改变地图A/D。

1.5.3：通用关闭键默认E，设置行位于次要互动下方；下个战斗目标只隐藏设置行，原绑定和功能保留。已有明确自定义关闭键不覆盖，当前游戏页点击默认/应用可恢复E。地图关闭仍Esc。

1.5.4：模组设置原版/推荐只填入当前展开组，折叠组的待应用值保留；没有展开组时提示先展开。键盘关闭动作不再抢UI导航焦点，菜单中与关闭键重叠的键盘UI_Submit映射临时移除，避免E按下先点击页签、松开才关闭；其他确认键和鼠标确认保留，退出菜单后恢复原映射。修正不存在CycleLeft/Right的焦点轮询，使用原生UI_CycleLeft/Right。

1.5.5：读取业务动作旧配置时，只迁移实际存在的绑定。缺少旧配置项不再凭空生成F9覆盖动作默认值；已有自定义按键与None解绑记录保留。配套QoL1.24.3默认暂停键P。

1.5.6：原生[IN=动作]提示的鼠标按钮/轴查询恢复原版范围，即便映射未启用轮询也可供鼠标点击提示使用；仍优先鼠标，缺少鼠标绑定才回退到启用的键盘绑定。修复制造“添加”及其他交互提示错误显示Enter；不硬编码左键或改动实际操作。

通用客户端能力与定向通信（1.7.0）
NetworkApi统一维护已加载模组ID、发行版本、显式声明的通信协议，以及客户端等待确认/支持/不支持状态。发行版本与通信协议分开：不同发行版可以声明相同协议而兼容。仅安装了模组不等于支持其通信协议；纯本地模组不需要注册网络通道。
发现阶段只用Photon标准玩家属性声明框架协议和随机标识；完整模组清单通过定向Hello/Ack交换。新客户端有6秒确认窗口；缺少框架、缺少业务模组或协议不匹配均按不支持处理。迟到的合法握手仍可确认。换房、房主切换、加载模组/协议清单变化会重新确认；远端随机标识变化也重新给予确认窗口。
业务模组在Awake注册：IDisposable channel = NetworkApi.Register(this, "my-protocol-v1", OnMessage);
接收函数：void OnMessage(int actorId, int messageKind, object payload)。由业务检查房主权限、玩家所有权和数据合法性。
查询：NetworkApi.GetSupport(actorId, pluginId, protocol) -> PeerSupport.Pending / Supported / Unsupported。
读取已确认清单：NetworkApi.GetMods(actorId) -> PeerModInfo[]，包含Id、Version、Protocol；未确认返回空数组，该空数组不能直接当作未安装。
发送：NetworkApi.Send(actorId, pluginId, messageKind, payload)，仅对已确认相同业务协议的客户端发送，返回bool；参数使用Photon原生支持的类型。每个模组一个通道，messageKind由该模组分配。OnDestroy释放channel。
NetworkApi.Generation和GetSessionToken(actorId)用于使业务缓存失效，不替代业务权限检查。API返回的清单为副本。协议变更时必须更新protocol；新增联网、存档或额外文件行为仍须用户授权。
ModMenu自带的房主配置同步现通过自身settings-v1通道定向发送，只包含对方已加载模组的配置块。HandlesNetwork=true的业务模组继续自行定义状态和兼容策略，但应复用NetworkApi进行确认与发送。
握手和模组清单只存内存及当前房间的标准玩家属性，不新增运行文件或存档字段。发送事件177不缓存，使用显式TargetActors；原版客户端不会收到扩展事件。框架负责分发和协议筛选，具体玩法能否兼容原版仍由业务模组决定。

1.7.1：随身/交互界面中，UI_Submit无鼠标动作映射时，提示回退为原生鼠标左键名称；有映射时保留原生读取逻辑，对话框和游戏界面不变。

1.9.1：修复交互界面空白点击关闭的本机鼠标识别。角色归属和菜单摄像机绑定完成后重新计算按钮标志，打开界面时再次核对；关闭目标必须是摄像机绑定唯一匹配的本机鼠标玩家。继续调用原版RequestCloseContainer/RequestStopInteraction，不为工作台添加独立关闭机制，不改变HUD/教程/tooltip归属。
正式Release构建0警告0错误，10项核心归属检查通过；未启动游戏或实测客机/分屏界面。只更新发行包和工坊源，暂不手动安装。

构建与发布目录
在仓库运行 dotnet build src/TE2_ModMenu/TE2_ModMenu.csproj -c Release，成品和本SDK直接更新到 release/steam/TE2_ModMenu。
本SDK示例和说明随Steam目录发布，不再生成独立ZIP。
准备好release/TE2_ModMenu_Create.vdf与TE2_ModMenu_Update.vdf后，运行 python release/upload_steam.py TE2_ModMenu --dry-run 检查上传选择；实际上传需用户明确授权，详见docs/README-Release.md。

1.9.3 界面适配：响应原版分辨率/全屏通知及父容器尺寸变化，等待原生Canvas和宽高比布局更新后，重新测量菜单、页签、缺口、列表、说明和底部按钮。打开此前隐藏的页面时也重新布局。重建行控件保留未应用设置（包括未输入完整的数值文本）、分组展开状态、滚动位置及原选中配置项，不自动应用或保存草稿。
