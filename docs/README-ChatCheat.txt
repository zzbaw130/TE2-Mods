TE2_ChatCheat 1.5.0
ModMenu 中文显示名称为“聊天作弊”，英文为“ChatCheat”；模组 ID 与配置文件名保持不变。
启停偏好仍沿用 General/Enabled，改由插件内部绑定并交给 ModMenu 组头管理，声明文件不再包含隐藏配置行。

需要 BepInEx 5.4.21 x86 和 TE2_ModMenu 1.8.0 或更新版本。独立于 QoL。
通过ModMenu组头统一启用/停用；原General/Enabled个人值沿用为同一开关，不再重复展示设置行或由房主同步该本地启停偏好。
启动安装补丁并接回已存在聊天框的候选界面；停止移除补丁、订阅和候选界面，原生聊天照常。仍有原生物品生成请求进行中时Stop返回失败原因，等待完成或退出关卡后再停用，不半途丢弃已接受的生成回调。
安装：退出游戏后解压到游戏目录，保留 BepInEx 顶层目录。DLL、TE2_ChatCheat.modmenu.json 和拼音数据许可随包提供。

指令
  add <金额> [to 玩家名]
  add [数量] <物品名> [to 玩家名]
  add 500                    给自己加钱
  add 肥皂                   给自己添加1件物品
  add 5 Soap to Bob          给Bob添加5件肥皂
  add "Flimsy Cutters" to "小明"
add/to不区分大小写，可使用/add。金额和数量是正整数，物品数量默认1；不写to给当前输入者。玩家按完整聊天名或角色名匹配，重名拒绝。纯数字代表金额，不是物品ID。
金钱沿用原版999上限，物品按目标背包当前可用普通栏位添加；不扩容、不生成隐藏钥匙，不绕过原版物品池或背包容量检查。

联机与版本发现
本模组只有房主可以执行指令，单人游戏视为房主。房主安装ChatCheat后，可给安装或未安装ChatCheat的队友加钱/物品，均使用游戏原生IncreaseMoney、AssignItemRPC、AddItemRPC流程。队友不需要安装本模组或接收自定义消息。
客机即使安装ChatCheat也不能执行指令；房主没安装时，不会因客机安装而获得指令功能。普通聊天保留，不监听或执行其他玩家发来的聊天指令。
ModMenu.NetworkApi自动将已加载ChatCheat的ID和发行版本加入模组清单。本模组不声明业务通信协议，不自行握手，不按对方ChatCheat版本或握手状态拦截原生物品/金钱操作。房主配置的自动同步交给ModMenu现有定向配置通道，仅发给框架确认的适用端。
通过NetworkApi.Generation防止换房、房主切换或清单会话变化后的旧批量回调继续生效；目标网络对象/owner改变或失去房主权限也停止。旧请求不得移除新会话请求；不同地图的物品池不混用。
这里只保证ChatCheat自身使用原版交互方式；其他模组的扩容、标记等兼容策略由对应模组处理。

补全、历史与语言
输入add加空格显示物品候选，中文/英文/内部名/本地化键可匹配，中文支持拼音首字母，例如dyt或dytgj匹配多用途工具；候选物品名称由游戏原生本地化提供。
↑↓选择候选；物品按Tab补全并追加to、进入玩家候选，直接回车给自己或已有显式目标。玩家按Tab补全，回车发送。玩家候选只显示游戏角色名，不显示Steam名。
缓存本次运行最近5次有效add提交，空输入或无候选时↑调出历史，↑↓浏览，↓越过最新恢复草稿和光标。历史回车原样发送，编辑或Tab恢复补全。历史只在内存中保留。
自定义文案在TE2_ChatCheat.modmenu.json的localization.strings中提供中文和英文，通过ModMenu接口取词；其他语言回退英文。玩家名、add/to和历史原文不翻译。

配置、存储与卸载
使用既有BepInEx/config/TE2_ChatCheat.cfg中的General.Enabled，不改配置身份和个人值。关闭后保留原生聊天。卸载时移除插件；已获得物品和金钱按原版规则保存，不添加自定义存档字段。
1.4.1起不再自动生成或更新BepInEx/TE2_ChatCheat/items.txt，物品名称查询使用聊天候选。历史遗留的items.txt不会被读取或自动删除。不新增运行文件、自定义房间属性、事件类型、RPC格式或存档结构。
拼音数据内嵌DLL，源自MIT许可的mozillazg/pinyin-data；许可随包附带，无需外部运行库。

开发与验证
源码：D:/Escapists2Mod/src/TE2_ChatCheat，net35/C#7.3。
构建：dotnet build D:/Escapists2Mod/src/TE2_ChatCheat/TE2_ChatCheat.csproj -c Release
核心检查：dotnet run --project D:/Escapists2Mod/tests/TE2_ChatCheat/ChatCheatChecks.csproj -c Release -- "D:/SteamLibrary/steamapps/common/The Escapists 2" "D:/Escapists2Mod/src/TE2_ChatCheat/bin/Release/TE2_ChatCheat.dll" --network-core
本次构建0警告0错误，20项核心行为/实际程序集入口检查通过；没有执行SHA256或大量回归验证。未启动游戏，未实测两台电脑的混合联机。

Multiplayer compatibility (1.4.1)
Requires TE2_ModMenu 1.7.0 or later. Only the host can execute commands. Teammates with or without ChatCheat receive items and money through the base game's APIs; they do not need a custom receiver or matching ChatCheat version. A client with ChatCheat cannot enable commands on a host without it.
ModMenu advertises the loaded mod version automatically. ChatCheat declares no business protocol, adds no custom save data, and no longer exports items.txt. Session and owner changes invalidate pending allocations. Custom UI supports Chinese and English, with English fallback.
Build and 20 focused offline checks passed. Real multiplayer testing remains pending.
