TE2_ModMenu 1.5.4 —— 模组配置、联机权限和键盘映射

这是统一的模组菜单与键位配置基础插件。业务模组通过统一声明提供自己的配置和新增动作，通过API复用现有动作输入。
每个业务模组各自提供一份“名称.modmenu.json”，并放在自己的DLL旁。不是所有模组共用一个全局JSON。
例如：TE2_Qol/TE2_Qol.dll + TE2_Qol.modmenu.json；TE2_ChatCheat/TE2_ChatCheat.dll + TE2_ChatCheat.modmenu.json。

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
完整可编译模板见仓库examples/ExampleMod，只需引用TE2_ModMenu项目/DLL（Private=false）。

公共字段
schemaVersion固定1；pluginId必须匹配BepInPlugin GUID；name为组名；configFile为BepInEx/config内的.cfg文件名，不允许目录或路径穿越。
settings和actions可以同时提供，也可以只提供其中一项。只提供actions时configFile可省略，默认为pluginId.cfg。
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
