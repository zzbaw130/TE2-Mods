# The Escapists 2 模组开发交接

最新执行状态：2026-12-08 输入重复采样与分配优化已验证并安装，HUD保持轮询独立管理焦点；ModMenu 2.0.0、QoL 1.46.0，详见文末最新记录。前文旧状态表仅保留历史，不代表当前安装版本。

更新：2026-12-08（Asia/Shanghai）。当前发布规则以第3、24节及AGENTS.md为准；第10—23节保留历史经过，其中旧打包、Nexus、模板补齐及旧命令均已废止。本文件按当前状态重新整理，替代早期互相覆盖的历史章节。Codex 后续项目根目录直接使用 `D:\Escapists2Mod`。

## 1. 工作区与输出规则

先读 `AGENTS.md`、本文件和 `git status --short`。仓库已有大量未提交的功能改动，不重置、不擅自提交或覆盖；磁盘中的正式源码是当前开发基线。Git 历史不包含所有未提交文件，做修改时仍须保留当前内容。

| 位置 | 用途 |
| --- | --- |
| `src/TE2_ModMenu` | 通用菜单、Input、NetworkApi、生命周期 SDK |
| `src/TE2_Qol` | QoL 和已合并的键鼠业务 |
| `src/TE2_ChatCheat` | 独立聊天作弊插件 |
| `src/TE2_Lan` | 自定义联机客户端、合并的连接诊断、共享 Photon 后端 |
| `src/TE2_LanServer` | 同源后端的独立服务器入口 |
| `src/TE2_AutoLoad` | 工坊 mock 预加载同步前置 |
| `release/` | steam构建目录、Steam上传脚本、每模组Create/Update VDF；另保留既有整合ZIP（不自动更新） |
| `work/<模组名>/` | 每个模组唯一工作根目录，测试/打包使用固定子目录并重用 |
| `cache/decompiled/Assembly-CSharp/Assembly-CSharp` | 只读原版 C# 反编译缓存，可重建，不入 Git |
| `cache/assets/` | 只读原版资源提取和少量库存/布局审计 JSON，可重建，不入 Git |
| `cache/BepInEx_x86_5.4.21.0.zip` | AutoLoad构建使用的固定官方环境依赖，缺失时下载，不入Git |
| `cache/The Escapists 2.zip` | 原游戏目录中的游戏归档，移出保留，不是模组发行包 |
| `docs/` | README-QoL/ModMenu/ChatCheat/Lan/AutoLoad/LanServer 使用与 SDK 说明 |
| `src/Directory.Build.targets` | Release构建自动更新Steam目录 |
| `src/TE2_ModMenu/SDK`、`tests/` | 菜单SDK示例/文档和检查源码 |
| `src/TE2_LanServer/Deployment` | Docker、Compose和空.env模板；固定SDK读GameDir，可覆盖PhotonAssemblyPath |
| `tools/dnSpy/dnSpy.Console.exe`、`tools/unity-assets/` | 本机dnSpy不入Git；两个资源解析CJS为源码，应入Git |

游戏位置是 `D:\SteamLibrary\steamapps\common\The Escapists 2`。除明确安装行为外，只读这里的 `TheEscapists2_Data/Managed`、资源与 BepInEx/core，任何开发输出不得写入游戏。
游戏根目录本轮整理后只保留 `BepInEx`、`TheEscapists2_Data`、`TheEscapists2.exe`、`steam_api.dll`、`winhttp.dll`、`doorstop_config.ini` ；环境附带的changelog如存在也可保留。

旧发布目录已整体迁到 release；游戏旧工作目录、仓库旧备份/暂存/工作目录、退役插件缓存和测试已移入系统回收站。没有新建备份。反编译和可复用资源迁到 cache；无需恢复旧临时目录。
不再创建带日期、GUID、版本号的工作目录，也不把临时源码副本当正式源码。release生成目录、work/cache、dnSpy及bin/obj均忽略；release/upload_steam.py和tools/unity-assets两个CJS应由Git管理。

## 2. 当前版本与运行状态

| 项目 | 当前发行版本 | 说明 |
| --- | --- | --- |
| TE2_ModMenu | 1.14.1 | 首次进入配置列表缩窄修复已安装，Steam发布基线为2026-12-06的1.14.0 |
| TE2_Qol | 1.42.0 | 界面复用测试版已安装，Steam发布基线为2026-12-06的1.37.0 |
| TE2_ChatCheat | 1.5.0 | 聊天 add 指令和统一 Start/Stop |
| TE2_Lan | 1.3.2 | 中文入口“自定义”，一个目标地址/端口 |
| TE2_LanServer | 1.0.4 | 独立 Photon 后端，固定 SDK 4.1.1.9 |
| TE2_AutoLoad | 0.2.2 | 跳过工坊中的自身前置包；发布包包含BepInEx环境，本机已装前置未替换 |

BetterKBM 整体并入 QoL；KeyboardTweak 不再有独立插件；Network 连接诊断并入 TE2_Lan。它们的独立源码/说明/测试已删除，不恢复这些项目。ModMenu 的 Input 与 NetworkApi、LAN 的 Diagnostics/Upstream 仍是活动代码。

本轮只改输出组织、AutoLoad 默认来源和发布说明位置，没有更改游戏玩法/联机协议，也没有手动安装任何新 DLL或执行真实 AutoLoad 同步。已有 BepInEx 插件、配置、存档和安装记录保留；本机运行 DLL 可能落后于 release（例如 QoL 已有待启动更新）。后续不能用开发 bin 的同名版本推断已发布/已安装内容。
LAN 客户端 1.3.2 发布时使用的后端与当前开发共享核心有差异：独立服务器 1.0.4 的兼容修复已进入共享源码，但客户端发行 ZIP未重编。未来发布包含这些修复的客户端时需另升客户端版本。

## 3. 构建与发行（当前唯一流程）

游戏插件使用net35/C#7.3、Unity5.5、BepInEx5.4.21 x86，现代测试及独立服务器使用net10.0；游戏引用保持Private=false。

```powershell
dotnet build src/TE2_Qol/TE2_Qol.csproj -c Release
python release/upload_steam.py TE2_Qol --dry-run
```

Release构建由src/Directory.Build.targets自动更新release/steam/<项目名>，只重建该项目的稳定目录，不打ZIP、不安装游戏DLL。ModMenu作为项目依赖也会更新自己的Steam目录。SDK随ModMenu目录提供。
AutoLoad构建从cache/BepInEx_x86_5.4.21.0.zip展开固定官方环境并合入自身DLL，缺缓存时下载，已有缓存离线复用；不从实际游戏复制个人配置或插件。环境只位于TE2_AutoLoad目录内。首次手动安装后才能同步普通工坊订阅。
独立服务端构建输出release/steam/TE2_LanServer的app与Docker模板，不作为游戏工坊包上传。GameDir默认读本机原版Photon4.1.1.9，可用PhotonAssemblyPath覆盖。

release/steam下六个项目目录及workshop.mock.xml维持原样；不保留nexusmod目录或独立ZIP生成。TE2-All-in-One.zip是此前已有产物，本轮保留但不刷新，不能当作最新构建。唯一脚本upload_steam.py现仅为Steam上传服务，不打包、不生成VDF或补齐字段，使用Python标准库。
用户必须提供两份VDF，每份有publishedfileid；缺失即报错。Create的ID为0选Create，非0选Update并仅同步ID。Update其余字段完全由用户维护；首次SteamCMD写回的新ID在失败后也保留并同步。详见第22节及docs/README-Release.md。
无参数进入交互菜单，列出现有Create VDF对应模组，编号支持逗号/空格多选并去重，逐项显示Create/Update与ID后默认仅预览，明确选择2才上传；0取消。也可提供多个模组名与--dry-run供离线检查。批量只启动一个SteamCMD、登录一次后顺序提交；旧pack/init-steam/steam/nexus子命令均移除。账号名优先脚本开头的STEAM_USERNAME全局变量，其次同名环境变量，均为空才询问；SteamCMD缺失可交互输入路径，直接共用Python终端，不另开窗口。--dry-run不登录、不启动SteamCMD；实际上传只在明确授权后执行。VDF与脚本需入Git，生成目录与ZIP忽略；不写入凭据、不恢复BAT或额外发布脚本。

## 4. AutoLoad来源与运行文件（当前规则）

AutoLoad0.2.2新安装默认General.Source=Steam，MockWorkshopManifest默认空，不再把D盘源码路径写入DLL。真实Steam不是XML，通过游戏既有CSteamworks读取订阅、安装目录/更新时间和下载状态，再转换为内存快照。包内存在BepInEx/patchers/TE2_AutoLoad.dll的自身前置包整包跳过，不登记托管、不更新自身或环境，不阻断其他订阅。
开发时在BepInEx/config/TE2_AutoLoad.cfg设置Source=Mock和MockWorkshopManifest=D:/Escapists2Mod/release/steam/workshop.mock.xml；回正式来源只改Source=Steam。旧cfg只有明确的mock路径而没有Source时，升级后保持Mock，避免改变原工作方式。设置仅在下次启动生效。
临时环境变量TE2_AUTOLOAD_SOURCE及TE2_AUTOLOAD_MOCK_MANIFEST可覆盖cfg但不保存，要求游戏进程继承该环境；已运行Steam客户端不会自动继承后来PowerShell设置的变量，日常切换优先改cfg。
两个来源使用同一installed.xml/originals，内部ID区分来源/本地清单身份，防止同公开ID或相同更新戳导致错误跳过。源码包移动会强制更新，未完成下载保留旧内容；跨来源切换若目标仍有未就绪项则整次推迟。来源不可用/损坏/Steam离线不会被解读成取消订阅，也不自动回退其他来源。
mock仍是完整快照而非叠加覆盖，仅列普通模组，订阅选择由开发者维护，不固定条目数量；删除item也表示取消订阅。既有原文件恢复机制不删、不扩展运行文件，不写自定义存档/业务网络协议。Windows早期Steam适配器不加载游戏/Unity程序集，借用已存在会话，或临时初始化并仅关闭自己创建的会话；不创建appid文件、不重启进程、不发起下载。真实客户端启动链尚未实测，不能把ABI和替身检查写成实机通过。

## 5. 核心代码与兼容边界

- ModMenu：MenuApi/Manifest/ModSettings/ModMenuPage、Input/KeyboardApi/BindingRuntime、NetworkApi、ModLifecycle。业务模块之间不互相引用，通用框架不内置 QoL 玩法。
- 声明放 DLL旁的 `*.modmenu.json`，调用 `MenuApi.Load`；settings声明类型/默认/原版/推荐/scope，本地化和 actions 同文件维护。详见 src/TE2_ModMenu/SDK/README-ModMenu.txt 和其 ExampleMod 子目录。
- 映射与业务解耦：KeyboardApi 提供上下文、绑定、ButtonReleaseGate、输入继承、指针过滤等。pollOnly 业务自行处理按住/松开；过滤消费不能造成两次点击/物品转移。
- NetworkApi统一清单、Hello/Ack 能力确认和定向发送，业务自行校验版本/载荷/权威；发行版本与业务协议版本独立。纯本地功能不声明业务协议。
- QoL：SessionSettings/MultiplayerSession/PlayerContainerCapacity 管容量与存档恢复，InventoryPaging/DeskLayout 管布局；ItemTooltipDetails 等管多级提示；DeskContentIndex/NpcInventoryIndex 管库存追踪；InputFeatures 接管键鼠业务；MultiTagStore 使用 `m_QolSerializedTags`。
- QoL 不读取旧 KBM 配置/按键或提供旧名称接口；保留既有 te2qol.cfg，玩家自行重新编辑 QoL 键位。容量必须在物品反序列化前恢复/同步，不能先按原版容量截断再补救。混合原版端使用原版合法容量/消息，扩展端确认能力后才发送扩展载荷。
- 房主控制容量、搜索速率、削土豆时间、移动倍率和共享设置，访客文件不被覆盖。在线 QoL 停止/恢复通过协调收尾和宿主参数广播，不能强关网络或遗留暂停；访客不能擅自改变房主玩法。暂停入房保留现有状态，退出/主机切换清理。
- Start/Stop由ModLifecycle统一注册，业务 Stop 清理自己的补丁、输入、缓存和网络能力；不要用通用强制卸载替代业务清理。QoL不再有 SaveModeDiagnostics 或额外物品快照备份。
- ChatCheat：仅房主原生聊天 add [数量] 物品名 [to 玩家名] 或 add 金额；走原版物品/金钱流程，反馈本地，目标重名/离线拒绝。数据许可随包保存。
- LAN：Plugin.InOnlineRoom 必须同时检查非 offlineMode、inRoom、room 非空、原生 connectionState==Connected。原 Photon 的 offline room 也可能返回 Joined，不能只看 inRoom 锁设置。中文“自定义”/英文 Custom，GUID、TE2_Lan.cfg、ServerAddress/ServerPort不变。
- Network诊断由LAN管理；源码仍可识别运行中遗留旧Network以停用其诊断，这是既有运行兼容处理，不代表还维护独立Network项目。

## 6. 原版行为、UI 与性能

先用 rg 搜 cache/decompiled，按需反编译指定类型，不反复全量导出。示例：

```powershell
& .\tools\dnSpy\dnSpy.Console.exe --no-color -t MainMap 'D:\SteamLibrary\steamapps\common\The Escapists 2\TheEscapists2_Data\Managed\Assembly-CSharp.dll' |
    Set-Content .\work\TE2_Qol\MainMap.native.cs
```

临时输出父目录按需创建。UnityFS/序列化资源解析工具在 tools/unity-assets，提取缓存统一放 cache/assets。不要提交游戏 DLL、资源、dnSpy、个人环境配置或存档。
补丁对照真实方法签名/参数和调用链；本机 Harmony 对只有方法级标注的补丁需 `CreateClassProcessor(type,true)`，检查实际注册数量，不能只看加载日志。
UI 使用真实 RectTransform、原生格子/边框/间距，处理 Canvas、分屏和屏幕边界，不用随意固定像素补齐。克隆时先在隐藏父节点准备再启用；复用提示时正确恢复池化布局。
制作材料子提示锚定所选材料格；多级提示依据物品/上下文/源矩形保持绑定，同物品原生重复刷新不得销毁子链。QoL 1.33.2 游戏内效果仍待用户复测。
Rewired临时映射在保存前恢复；MouseMap显式保留类型、轴、layout和独立ID。焦点判断实际生效动作，不用任意键抢鼠标焦点；不要硬编码业务按键。
追踪只读，不扫描玩家容器；库存变更订阅事件，拓扑缓存按初始化/销毁维护，低频轮转兜底。禁止每帧全场景搜索、反射查字段、数组创建、UI重建和重复文本刷新。没有实机 profiling 不宣称彻底解决掉帧。

## 7. 独立服务器基线

独立入口编译复用 `src/TE2_Lan/Upstream`，不维护第二套后端。发布包包含固定 Photon3Unity3D 4.1.1.9、net10 成品和 Docker runtime模板；不需要Unity/游戏bootstrap。默认编译依赖读GameDir中的Photon4.1.1.9，未复制依赖到源码根目录；部署模板在src/TE2_LanServer/Deployment，成品自动写release/steam/TE2_LanServer。
原版自定义类型编号67、70、80、81、82、85、86、87在独立进程注册不透明载荷，原样转发标量/数组/嵌套内容，不新增网络类型编号。不可缺注册或将未知custom默默降成byte[]。
1.0.4已修复重复身份成功却actor0、未知载荷静默丢弃、AppId/AppVersion隔离、认证/阶段门槛、64peer满额淘汰旧连接和默认逐包日志问题。成功Join必须正actor，同UserId不同token重复身份返回原生拒绝；未知载荷主动断开，拒绝第65个新endpoint且保留现有房间，Verbose才逐包输出。
配置 `.env` 的 TE2_ADDRESS/TE2_PORT，同一端口用于广告和UDP映射，容器监听5055；Compose安装/更新步骤见 docs/README-LanServer.md。更新保留个人.env、重新build会清空房间。
Photon常用原生UDP流程已覆盖，不宣称完整实现所有非默认RoomOptions/AuthOnce/WSS。此前独立进程真实UDP的自定义类型/缓存/分片/身份/认证等针对检查通过；本机未验证Linux/Docker、公网双机或游戏世界语义。

## 8. 本轮验证与后续工作

本轮针对ModMenu、AutoLoad和独立服务器三种输出形态完成Release构建，均0警告/0错误；迁移后的SDK示例也编译成功；Python实际生成7个独立ZIP和TE2-All-in-One.zip，SDK/模板/运行文件/许可/旧插件排除/四个订阅与release顶层结构核对通过；AutoLoad的5项外置mock路径/隔离安装检查通过。只检查相关入口与包结构，不跑旧协议大量回归，不做SHA，不启动或关闭游戏、安装DLL或同步真实目录。
ModMenu SDK源码和文档移入src/TE2_ModMenu/SDK；服务器源码和模板保留，根server重复成品删掉；工具CJS移到tools/unity-assets后根scripts删除；根examples和工坊上传示例删除。已删旧ZIP和旧整合展开目录，清理使用回收站，不新建备份。
测试路径共用tests/Shared/TestPaths.cs；tests/Directory.Build.props统一RepoRoot与GameDir，TE2_GAME_DIR可同时覆盖编译和运行期游戏位置。固定work/<mod>/<suite>，跨模组输出使用work/CrossMod。测试根目录结构与命令见tests/README.md。
Windows当前python命令是未配置的WindowsApps别名；本轮验证使用Codex内置Python。用户运行唯一脚本时需可用的Python3.8+解释器，无第三方包。源码根目录无需保留任何Python运行时或包装脚本。
后续直接把D:\Escapists2Mod作为Codex项目；按功能归属修改并升级版本，dotnet build -c Release生成Steam目录，发行以release/steam目录为准；现行上传流程见第23节。
## 9. 测试归并与失效检查清理（2026-12-03）

当前tests顶层只有六个模组目录、CrossMod、Shared以及Directory.Build.props/README.md。CrossMod/Release保留独立的Python离线发布检查，另有10个.NET项目。跨模组Lifecycle位于CrossMod/Lifecycle；ModMenu分Menu/Input宿主，QoL保留Sources/Pause/Native，LAN分Client/Transport；AutoLoad/ChatCheat/LanServer各自一个项目。共10个csproj、3个原生PowerShell检查，不要求所有不同替身塞入同一程序集。
全部项目源文件/HintPath/ProjectReference改用RepoRoot/GameDir。Shared/TestPaths按新位置正确定位仓库，Input不再接受任意外部临时目录而固定work/TE2_ModMenu/input。源策略fixture和提取出处保留；Native脚本的默认生产DLL路径已修正并复核通过。
删除QolManifestChecks一次性新旧设置比较、NetworkTargetResolverChecks旧探针、5个实际执行已失败的旧脚本（group-fold/hud-display/inventory-discard/map/multiplayer），以及已不能编译且断言旧房间属性/ACK/RPC扩展的MultiplayerChecks。Pause仅保留仍有效的13项PauseState权威/修订/载荷测试，删掉旧场景替身和已失效GamePause/KeyboardActions模拟；没有为凑通过而改生产协议或恢复旧代码。
ChatCheat测试替身补齐当前IModLifecycle/StopResult、启动场景扫描及SetLifecycle；原生IL检查从Awake安装补丁改到显式生命周期Start，最低依赖检查接受ModMenu>=1.8.0，菜单引用/解析改为源码正式构建DLL。其他业务测试不改玩法断言。
验证：10个保留测试项目Release编译通过，使用BuildProjectReferences=false，不触发生产构建/Steam输出刷新。选择性入口AutoLoad5、Pause13、ChatCheat20、菜单文本28、按键123项，以及3个保留Native脚本通过。未运行其余完整业务/Photon UDP套件，未启动/关闭游戏、安装/同步、更新ZIP或SHA校验。测试改动无需升级模组版本或重新打发行包。
测试被删部分的覆盖不视为自动迁移到其他套件；后续涉及QoL完整暂停/容量联机行为时仍需按当前NetworkApi和协调生命周期设计针对验证，不重新启用旧替身。详细目录、保留/删除理由及运行参数均在tests/README.md。

## 10. Steam/Nexus上传入口（2026-12-03，未实际上传）

用户授权在release/upload_steam.py整合上传，但本轮明确禁止实际上传。沿用用户最新文件名nexusmod和TE2-All-in-One.zip，没有恢复旧空格目录/旧整合包名，也没有添加第二个发布入口或凭据配置文件。
默认无参数或pack只打包；steam <包名> --item-id <ID>和nexus <包名> --file-id <ID> --version <版本>显式发布一个包；两者都会先打包。--dry-run不读必需凭据、不执行SteamCMD或HTTP；Steam会生成可审查的work/<包名>/upload/workshop.vdf。详细参数/示例/接口来源见docs/README-Release.md。
SteamCMD读取STEAM_USERNAME与可选STEAMCMD环境变量，密码/验证码由SteamCMD自行交互/缓存，不传密码参数、不生成密码文件；子进程环境移除Nexus Key和密码/验证码变量。AppID默认641990。已有条目不默认改可见性；创建必须显式item-id=0及preview，默认private；成功后的publishedfileid留在VDF，后续使用实际ID更新，不重复0。Steam只上传Steam目录，不把独立LanServer/整合ZIP当游戏目录。
Nexus使用官方v3 multipart -> PUT分片 -> complete -> finalise -> available -> /mod-files/{id}/versions流程，串行分片且只在available后创建版本。API Key仅取NEXUSMODS_API_KEY，不写入文件/参数/日志，不发到预签名存储请求，不跟随带Key的重定向。HTTP异常不打印响应正文/签名URL；处理失败/超时不创建版本，不自动重试发布。归档旧版需显式--archive-existing。当前仅更新已有Nexus文件，需先在网站创建页面与首个文件，不创建模组页面或修改页面版本/更新日志。
新增tests/CrossMod/Release/test_release.py，以固定work/CrossMod/release-checks模拟包目录；所有外部进程和HTTP均mock。9项离线检查通过：默认仅打包、两平台dry-run（含整合包）、Steam凭据/可见性/VDF转义/失败退出、无效参数发布前拒绝、Nexus分片字节与处理顺序/失败不发布、Key不发送到存储/不跟随重定向/不在错误中暴露。未调用真实SteamCMD、未发送真实上传HTTP、未读取或保存真实密钥，未修改游戏或订阅；真实账号授权/工坊接收及平台端行为仍未验证。
本轮只用隔离模拟数据打包，现有真实发行ZIP没有因此重建；无生产DLL构建或版本变动。后续只有用户明确要求真正发布，才使用其实际条目ID和运行期凭据执行上传子命令。

## 11. QoL商人恢复与轮换重试（2026-12-03，1.33.3）

用户授权修复前轮只读审查发现的几种商人缺失可能。新增VendorRecovery及补丁，挂QoL生命周期，不改ModMenu/LAN或其他模组。关卡进入IN_LEVEL且商人加载Finished_OK后，房主按原版槽位数和m_MaxVendors低频检查缺额，调用原版私有AssignRandomCharacter，因此候选NPC、任务排除、商品池、持续时间及原生RPC保持原流程；失败候选搜索15秒后可重试，没有强制选人。活跃、等待恢复、原生待分配、被交互锁定/待刷新/仍有计时器的槽位不会被强行覆盖。异步分配暂时保留名额，避免小于槽位数的商人上限被异步消息突破；房主暂停或协调停用时不补齐。

Vendor.Deserialize及RPC_AssignCharacter遇到暂未创建的Character时，把原快照/参数保存在内存，关卡完成加载后每5秒本机重试，最多等待60秒；长时间加载不消耗这段宽限。新的恢复/分配/取消覆盖或撤销旧等待；EndLevel、切换VendorManager实例和停用均清理。等待超时后客机不自行造商人，房主可以按原版规则补齐仍为空的槽位。DeserializeBinary原版在角色不存在时仍无条件GetCharacter().ProcessPins，本轮用严格单调用位点transpiler替换为空安全包装，避免延迟恢复期间空引用阻断加载。没有吞掉其他原版恢复验证。

只使用原版分配RPC、原版商人快照，不新增网络消息/协议、存档字段、配置项或额外运行文件。正常保存仍会按原版格式记录修复后的商人身份；这不是额外自定义存储。原版无商人槽位的运输/教程关卡保持空，太空监狱受自身1槽限制。

核心验证：正式net35 Release构建0警告0错误；新增tests/TE2_Qol/Vendors直接编译生产恢复控制器，21项边界替身检查通过，覆盖空存档/缺额补齐、已有商人保留、零槽、小上限异步名额、原生候选拒绝后重试、客机不分配、快照和RPC迟到恢复、新消息取消旧数据、长加载/过期、暂停与退出清理。Cecil核对当前原版DLL的全部反射字段/方法及DeserializeBinary内唯一ProcessPins调用位点，成品BepInPlugin1.33.3。未跑hash或无关大量回归；没有启动游戏，不能把替身检查写成实际Steam联机复现通过。

更新release/steam/TE2_Qol工坊源及release/nexusmod/TE2_Qol.zip，沿用当前发布脚本的包内容规则（ZIP仅DLL和modmenu声明，README保留于Steam源）；原固定文件名ZIP被最新版覆盖，没有新增旧版副本。仅QoL包更新，未重打其他模组ZIP或整合包，未运行实际Steam/Nexus上传、未安装到游戏、未同步AutoLoad或改订阅。测试项目总数现为11，测试目录说明已更新。

## 12. Steam持久化VDF（2026-12-03，覆盖第10节的Steam参数流程）

用户要求以持久化VDF管理每个模组，避免每次填写ID/标题/介绍。已实际创建release/TE2_AutoLoad.vdf、TE2_ChatCheat.vdf、TE2_Lan.vdf、TE2_ModMenu.vdf、TE2_Qol.vdf五份。BepInEx是环境，LanServer是独立后端，不作为游戏插件建立工坊VDF。VDF是公开发布元数据，.gitignore已允许入Git，不存凭据。
新增init-steam子命令只初始化缺少的VDF，不打包、不登录、不上传；默认pack也会补齐新模组缺少的VDF。已有文件逐字节保留，不自动覆盖编辑、注释或SteamCMD写回的publishedfileid。新模板AppID641990、itemID0、private2，预览/描述/本次说明留空，contentfolder为对应Steam目录的绝对路径。
Steam命令现在只需python release/upload_steam.py steam TE2_Qol --dry-run（真实发布去掉dry-run，并提供运行期STEAM_USERNAME/SteamCMD）；不再接受item-id/app-id/title/description/preview/visibility/changenote参数，字段统一在VDF维护。上传直接将release/<模组名>.vdf交给SteamCMD，所以首次成功后的ID写回原文件并在后续发布复用。临时工作目录仍在work/<模组名>/upload，不再生成一份临时workshop.vdf。
读取支持UTF-8/BOM、注释、标准转义和扁平键值，验证重复字段/ID/目标目录/预览，验证失败不重写文件或启动工具。首次上传前用户需填真实封面绝对路径和标题。没有从mock假ID推断真实工坊ID；本轮五份仍为0，没有发布过。
字段语义以Valve文档为准：VDF包含title/description并提交成功时更新同一条目对应字段；不提供某键就不更新它。changenote是本次变更，历史由Steam保留，不累计拼接；脚本也不擅自清空用户编辑。标准SteamCMD VDF没有独立语义化version字段，模组版本继续由DLL/BepInPlugin维护，可以在当次changenote写明版本，不添加无效version字段。
离线发布检查更新为12项，全部通过，新增验证重复pack/dry-run不覆盖VDF、中文/转义/注释、SteamCMD写回ID复用以及错误/重复元数据拒绝。HTTP/SteamCMD仍全模拟；只执行真实init-steam创建元数据，没有重建真实ZIP、运行真实上传或改游戏/订阅；Nexus实现及其他会话新增的QoL1.33.3商人修复保持原样。最新用法见docs/README-Release.md。

## 13. AutoLoad Steam/Mock可切换来源（2026-12-04，0.2.0）

本轮只维护AutoLoad。新增SourceOptions、WorkshopSources/内存快照和NativeSteamCatalog；Patcher配置/环境选择来源，不含正式源码目录默认值。Steam数据直接读原版native SDK，不把目录残留/ACF猜测当用户订阅，也不创建所谓Steam XML。Mock沿用原有XML和路径规则。
Native桥接核对本机Assembly-CSharp-firstpass中CSteamworks的Init/Shutdown/GetHSteamUser_、用户登录/AppID、UGC枚举/状态/安装目录入口与Cdecl/I1/pointer ABI；Windows游戏原有steam_api.dll和Plugins/CSteamworks.dll作为依赖，不增加原生运行文件。预加载阶段自己的临时会话在读取后关闭，原版SteamManager后续自行初始化；借用会话不关闭。实际早期SDK可用性仍需用户实机验证。
同步引擎保留公开Run(mockPath)入口，并接收已验证快照；共用原installed.xml/原文件恢复映射。mock安装ID包含清单完整位置，Steam安装ID使用真实ID，避免切换被旧更新戳跳过；换来源有未完成下载则不删除旧来源的文件。同源待更新按原逻辑延迟该包。Steam完全可用且确认空订阅时才按完整快照清理托管文件。
核心验证：正式net35和AutoLoadChecks编译均0警告0错误；40项配置/环境不持久化/旧cfg/来源切换/下载状态/原文件恢复/失败保护/真实SDK声明检查，5项当前mock隔离安装和21项原同步引擎检查通过。未初始化真实Steam会话、未启动游戏/同步真实目录/修改实际cfg或订阅、未运行上传；无SHA或无关大量回归。
交付仅AutoLoad0.2.0的Steam展开目录与nexusmod独立ZIP，不重打其他包或整合包，不替换游戏patchers DLL。本机当前cfg和旧前置仍保持原状；需要用户明确安装新版后Source切换才会在游戏启动时生效。操作说明见docs/README-AutoLoad.txt。

## 14. AutoLoad仅同步两个运行目录（2026-12-04，0.2.1）

修复原逻辑只检查包里存在BepInEx或TheEscapists2_Data、却遍历整个包的问题。现在仅从包根的这两个目录递归收集文件；根JSON、预览图、说明及其他目录不进入复制清单。Steam和Mock共用此规则；目录内运行JSON、图片及其他资源不按扩展名过滤，原core/patchers/config/AutoLoad数据等保护保持有效。

旧installed.xml若记录过这两个目录之外的文件，在对应包就绪时强制重新规划，即使更新戳未变也会按旧托管记录清理；有originals记录的恢复原文件，不删除未托管的同名文件。不扫描清理整个游戏目录、不删除空目录；待下载、来源失败等保留旧安装规则不变，未改记录格式或新增运行文件。

正式net35及测试项目构建0警告/0错误。25项核心检查、40项来源检查、5项release路径检查通过，新增覆盖根元数据/预览图/其他目录忽略、运行JSON/图片保留、旧记录同更新戳迁移和原文件恢复；原部分复制失败恢复检查移入允许目录，保留原语义。所有同步仅写work/TE2_AutoLoad/checks，未调用真实Steam会话、启动游戏、同步真实目录或修改真实cfg/订阅。

交付AutoLoad0.2.1的release/steam/TE2_AutoLoad和release/nexusmod/TE2_AutoLoad.zip，ZIP仅包含对应最新patchers DLL，已核对版本0.2.1.0与展开目录内容一致；文档随Steam源更新。没有重打其他包或整合包、运行上传或安装到游戏；安装新版后规则才会用于真实游戏启动。

## 15. Mock仅列普通模组，直接删条目即取消订阅（2026-12-04）

从release/steam/workshop.mock.xml移除原来subscribed=false的BepInEx环境条目；四个普通模组的ID、订阅、更新时间均保留。BepInEx与AutoLoad是预先安装的环境/前置，不属于mock订阅或卸载对象；包内部的BepInEx运行目录仍按0.2.1规则正常复制。

生产同步引擎原已按完整快照差集卸载，无需更改DLL或升级0.2.1版本。用户直接删item或设subscribed=false均在下次启动时卸载该项托管文件并恢复原文件，不必改updated；保留其他条目、源包和未托管文件。全部删空时须保留schema=1/complete=true的有效根元素，不能删除文件或破坏XML，否则为失败保护而保留旧安装。

SourceChecks新增6项，46项来源/配置/切换检查通过，覆盖两模组安装、删除其中一个且另一项待下载、原文件恢复、源包与剩余模组保留、删空和再次空同步、前置环境及AutoLoad保留。release-paths删除固定四个订阅断言，允许零个并拒绝环境/前置/服务端条目，当前清单5项检查通过。测试构建0警告/0错误，仅写work/TE2_AutoLoad/checks，未同步游戏或调用真实Steam。

AGENTS、使用和测试说明同步；Steam源AutoLoad说明更新，DLL版本继续0.2.1，不重打ZIP/整合包，不安装、不上传，不更改真实cfg或Steam订阅。

## 16. BepInEx环境并入AutoLoad发行物（2026-12-04）

用户要求取消独立环境发布包。src/Directory.Build.targets在AutoLoad Release构建时下载/复用cache/BepInEx_x86_5.4.21.0.zip，并解压到重新生成的release/steam/TE2_AutoLoad；随后复制AutoLoad DLL和说明。使用已验证官方v5.4.21 Windows x86发行资产，不新增源码二进制副本，缓存已确认被Git忽略。删除旧目录后再次构建通过且未重复下载，证明不依赖旧发布环境或把合包环境清空后丢失。

原release/steam/BepInEx的21个文件逐字节核对与新合包一致后，将该旧目录移入系统回收站。打包脚本预先要求AutoLoad含winhttp.dll、doorstop_config.ini、core/BepInEx.dll、core/BepInEx.Preloader.dll和patchers/TE2_AutoLoad.dll；缺失时在写ZIP前失败。仍有旧steam/BepInEx目录也明确拒绝，避免重新生成独立环境包。后续正常打包自动清除不再对应项目的旧nexusmod/BepInEx.zip；不修改任何持久化VDF。

已运行唯一Python入口重建六个独立ZIP和TE2-All-in-One.zip：AutoLoad21文件、ChatCheat3、LAN3、LanServer9、ModMenu6、QoL2；整合包31文件。独立AutoLoad包保留原始根布局，包含完整环境和前置DLL；全部AutoLoad ZIP文件与Steam展开目录、整合包中的同路径内容一致。ModMenu独立SDK保留、整合包SDK和服务端排除，无个人config、日志或installed记录。

14项离线发布检查通过，新增不完整AutoLoad合包/旧环境目录发布前拒绝，并覆盖独立包及整合包环境完整和旧ZIP清理；全部HTTP/SteamCMD模拟。AutoLoad Release首次下载及再次缓存构建均0警告/0错误，5项真实mock隔离路径检查通过。只改构建、打包和说明，AutoLoad DLL版本保持0.2.1；未改游戏玩法或其他模组版本，未安装、同步实际游戏、启动游戏或执行真实上传。

AGENTS、根README、AutoLoad/Release及测试说明已更新。玩家首次手动解压TE2_AutoLoad.zip内容到游戏根目录即可同时安装BepInEx和AutoLoad；工坊订阅不能引导尚未安装环境的游戏。Mock仍只列四个当前普通模组，不加入环境/AutoLoad/服务端，用户可自行删条目取消订阅。

## 17. 跳过工坊中的AutoLoad自身前置包（2026-12-04，0.2.2）

用户确认发布流程时发现：手动安装AutoLoad后，其工坊订阅仍会返回自身合包；0.2.1将其视为普通模组，core/patchers触发保护，整次同步停止。本轮修复SyncEngine，在读取旧记录、下载/来源切换检查和文件收集之前，按源包内BepInEx/patchers/TE2_AutoLoad.dll存在识别自身前置，记录Ignored日志并整包排除。不依赖真实工坊ID、数字目录名、标题或版本，不读取VDF或增加标记文件；不执行包内DLL。

自身包不进入installed.xml，不复制或更新环境/加载器，包内即使还有普通插件也整包忽略。自身需要更新/正在下载且本地仍有识别文件时同样忽略，不能阻止准备好的普通模组或Steam/Mock切换。尚未下载到任何可识别内容的项目仍按原有未就绪保护处理，不猜测其身份。普通模组的core、其他patchers、config和状态文件保护保留；取消普通订阅仍删除托管文件并恢复原文件，只保留自身订阅也视为没有普通订阅。取消自身订阅不删除手动前置，前置更新继续由用户手动安装。

tests/TE2_AutoLoad/BootstrapChecks.cs归入原AutoLoadChecks项目，作为SourceChecks的partial实现随--sources运行。新增15项：将真实release AutoLoad完整合包复制到固定work/TE2_AutoLoad/checks/下数字工坊目录，验证与ModMenu/QoL/LAN共同订阅、整包忽略、日志/记录、版本变化、待下载跨来源切换、普通更新/卸载/原文件恢复、只订阅自身/取消自身、plugins目录同名DLL不误判、普通包core/patchers/config仍拒绝，以及Mock共享过滤。

正式net35和测试构建均0警告/0错误；61项来源检查、25项同步核心检查、5项当前mock路径检查通过。没有初始化真实Steam会话、启动游戏、改真实配置/订阅或同步游戏目录，真实Steam早期初始化和平台端完整流程仍未实机验证，不把隔离检查写成实际工坊联机通过。

交付release/steam/TE2_AutoLoad、release/nexusmod/TE2_AutoLoad.zip及TE2-All-in-One.zip，DLL版本0.2.2.0。运行唯一Python打包入口同时刷新六个现有独立ZIP，AutoLoad21文件/整合包31文件，核对全部AutoLoad文件在Steam源、独立ZIP、整合包中内容一致，环境完整且不夹带个人cfg、日志或installed状态；所有持久化VDF逐字节保持原样。保留前轮ModMenu档案X/日志V及1.9.1版本，最新菜单DLL也已进入独立ZIP/整合包；其他模组不重编、不改版本。本轮不上传、不安装到游戏，AGENTS、AutoLoad/发布/测试说明和本文件已同步。

## 18. 工坊预览图、标题和多行描述准备（2026-12-04，未上传）

使用内置imagegen分别生成五张统一像素风预览图，目视核对主题与文字后，仅以JPEG质量90编码保存，保留1254×1254尺寸；每模组只在src/<项目名>/preview.jpg维护一份最终素材，应纳入Git。原始PNG保留Codex默认生成目录，源码不另存重复原稿；完整提示词与素材规则见docs/README-Previews.md。AutoLoad/ModMenu/QoL/LAN/ChatCheat分别表现插件加载、设置面板、库存制作信息、双人联网、聊天物品金钱。独立LanServer不是工坊游戏模组，不新增封面或VDF。

src/Directory.Build.targets在原StageSteamMod中增加复制preview.jpg到各模组发布根目录。验证AutoLoad完整Release构建0警告/0错误，仍为0.2.2，根图片随重建自动输出；其他四个现有Steam目录补齐同源图片，不重新编译业务DLL，保留当前版本与ModMenu档案X/日志V。图片大小依次为AutoLoad296234、ModMenu262655、QoL293942、LAN248124、ChatCheat235606字节，均小于1 MiB。

按用户授权编辑五份持久化VDF的title、previewfile及原本为空的description草稿：标题为TE2 - AutoLoad、TE2 - ModMenu、TE2 - QoL、TE2 - LAN、TE2 - ChatCheat；previewfile均指向release/steam/<项目名>/preview.jpg。description采用中文功能/安装/依赖说明、真实换行及Steam BBCode。publishedfileid仍0、visibility仍2，appid/contentfolder/changenote及账号密钥规则不变，没有生成假远端ID或上传。

upload_steam.py的新VDF模板采用TE2 - <名称>并在已有preview.jpg时填入绝对路径，但仍只创建缺失文件，不覆盖既有VDF。files仅过滤包根preview.jpg/jpeg/png，运行目录中的图片保留；Nexus ZIP和整合包不夹带工坊封面，AutoLoad原有目录白名单也不会将根封面复制到游戏。唯一打包入口刷新六份独立ZIP及整合包，运行文件数量仍21/3/3/9/6/2和31，五份VDF在重复pack/本地准备后逐字节不变。

换行核查参考Steamworks SteamCMD字段映射、Valve公开KeyValues读取实现及Steam官方格式帮助。vdf_text对description/changenote保留引号内真实LF，其他字段保留原转义策略；本地读取仍兼容旧转义。Valve公开实现的反斜杠转义是可选模式，不能把本地解析反斜杠n成功当作当前SteamCMD已实测支持；推荐真实换行，BBCode承担标题/粗体/列表/代码格式。依据公开实现做兼容性准备，当前SteamCMD实际解析和最终网页渲染没有通过上传验证。

15项CrossMod离线发布检查通过（新增真实多行BBCode和VDF不重写，扩展标题/封面默认值、根预览过滤及运行图片保留），所有HTTP/SteamCMD均模拟；5项当前mock隔离路径检查通过。五份真实VDF本地准备验证了标题、有效预览路径、图源与发布字节一致、尺寸预算、多行文本、私密/未发布状态及ZIP过滤。未执行真实SteamCMD、登录或上传、调用真实Steam SDK、安装/同步游戏、改变用户mock订阅或升级模组版本。AGENTS、根README、发布/素材/测试说明及本文件均已更新。

## QoL事件驱动的商人恢复（2026-12-04，1.33.4）

按用户明确要求，仅修改QoL，更新发行包/工坊源而不安装。VendorRecovery不再每5秒扫描所有槽位；加载进入IN_LEVEL、商人更新/轮换/取消、候选NPC注册、商人读档、委托释放/取消、交互解锁及换房主的原版入口只设置dirty，LateUpdate合并处理。完成加载后房主按原版候选规则补齐缺额；满额且无等待恢复时，Tick只判断状态位立即返回，不再周期读商人池。

有实际缺额才向原版RoutineManager注册一个相对当前游戏时刻的5游戏分钟CallbackInGameTimer；回调只唤醒dirty，不在原版计时器遍历中增删恢复计时器。仍缺额继续安排，补齐立即取消，离房/停用Reset也移除。没有使用现实时间替代游戏时钟。候选搜索失败不再空占15秒名额；只在原版RequestAssignCharacter实际请求分配时才短暂保留异步名额。客户端迟到快照/RPC的短期重试单独保留，仅Waiting非空时运行，不要求房主定期扫描。

核心验证：正式net35 Release构建0警告0错误；直接编译生产控制器的28项相关边界检查通过，新增现实时间不触发兜底、游戏时钟推进5分钟才触发、任务/候选事件即时补齐、满额无计时器/保持空闲、Reset清理游戏计时器。Cecil核对成品BepInPlugin1.33.4及15个实际原版Harmony入口均存在，含私有关卡状态setter、两个委托释放入口。没有跑hash或无关大规模回归，未启动游戏，实际Steam联机未实测。

更新release/steam/TE2_Qol及release/nexusmod/TE2_Qol.zip；保留已有preview.jpg工坊封面，依当前发行规则排除ZIP中的封面/README，ZIP仅DLL和声明。旧固定名称QoL ZIP被新版覆盖，无额外版本副本。其他模组ZIP、整合包、工坊上传VDF/真实上传、游戏plugins、AutoLoad订阅和个人配置/存档均未修改。本轮未新增协议、存档字段或运行文件。

## 19. 统一双语描述规范与首次私密发布准备（2026-12-04）

五份持久化工坊VDF已统一为同一描述结构，后续新增游戏模组也遵守：英文Description、Features、Installation and Uninstallation三个h1标题；英文结束后空三行（四个真实换行符），再写中文说明、特性、安装与卸载。两种语言信息对应，文字简洁但覆盖实际游玩改善，仅保留用户需要的功能、依赖、启用方式和卸载步骤，不向玩家罗列SDK、协议、缓存或内部实现。该要求已加入AGENTS.md。

AutoLoad说明启动时安装/更新普通订阅和移除取消订阅、环境自带及首次手动安装；ModMenu说明游戏内设置与分页面改键；QoL说明库存/制作/追踪/地图/操作/联机共享等改善，并保留扩容存档先在游戏内停用、整理物品后保存再卸载的要求；LAN说明指定服务器、自定义地区、原版房间界面与连接失败提示；ChatCheat说明物品金钱指令、候选补全/历史/目标玩家及仅房主需安装。未宣称未实测的性能或平台兼容效果。

当前五份VDF均通过UTF-8解析、六个标题顺序及三空行分隔检查，标题/封面/内容目录有效；其他发布字段保留。AutoLoad发布源仍0.2.2.0，环境、根加载器、patchers DLL及296234字节封面齐全。本次用户另明确授权仅将AutoLoad上传到私密（visibility=2）；其他四个游戏模组和Nexus没有上传授权，不因文档同步而发布。

上传前publishedfileid仍0，真实Steam初始化和平台中文/换行/BBCode渲染仍未实机验证。SteamCMD不在PATH，已从用户Downloads/steamcmd.zip将唯一steamcmd.exe解压到Git忽略的tools/steamcmd；执行前核对Authenticode有效且签名者为Valve。上传仍需SteamCMD本机账号认证；账号仅运行时使用，不写VDF或源码，密码/Steam Guard交给SteamCMD本人交互，不在聊天或Git中保存。最终上传结果和真实条目ID须以后续实际日志/VDF写回为准，不能仅凭退出码宣称成功。

已使用唯一Python发布入口完成仅AutoLoad的首次私密上传（可见交互窗口），从本机Steam自动登录设置取得账号名，仅设置该进程运行时环境；没有向仓库写账号或凭据。SteamCMD首次运行更新自身后，用户本人完成所需认证。其他四份模组未上传；正常发布入口的前置pack刷新本地ZIP/整合包，不表示上传了这些包。

### AutoLoad首次私密上传结果

SteamCMD的console_log.txt明确Create new workshop item后Success；workshop_log.txt确认工坊条目3850215322创建OK、内容上传完成、Upload finished为OK。持久化release/TE2_AutoLoad.vdf已由SteamCMD写回publishedfileid=3850215322，visibility仍为2，标题TE2 - AutoLoad。条目链接：https://steamcommunity.com/sharedfiles/filedetails/?id=3850215322 。后续上传必须复用该ID，不恢复0或重复创建；本次不公开，不上传其他模组/Nexus。

对SteamCMD写回后的VDF重新严格UTF-8解析，核对英文/中文六个标题精确一致、英文后空三行、中文155字符及真实换行完整；SteamCMD重排了VDF缩进并移除了原注释，属于工具正常写回，不再恢复旧文本覆盖真实ID。匿名GetPublishedFileDetails查询结果9，不能通过该匿名接口确认私密条目的详情和页面渲染；不据此重复创建。作者登录网页后的中文/空行/BBCode实际视觉效果仍待确认，真实SteamSDK启动/同步游戏仍未实测。

发布完成后上传进程及SteamCMD均退出；没有安装/同步游戏、改个人配置或订阅。其他四份VDF仍publishedfileid=0、visibility=2，双语草稿和预览图已准备，后续新增模组遵守同一描述与素材规范。凭据由SteamCMD自己管理于Git忽略的工具目录，禁止读取/提交缓存认证信息；此处不记录账号、密码或验证码。

## 20. 已发布VDF自动注释标题和描述（2026-12-04）

用户要求避免内容更新覆盖Steam网页手动编辑。VDF支持//行注释，upload_steam.py新增protect_steam_metadata：init-steam、默认/显式pack及上传准备（含dry-run）发现publishedfileid非0时，按解析后的字段位置为title/description完整值逐行加//。真实多行描述的英文/中文、空行、引号和其他文字保留为本地参考，解析后不再包含这两个活动字段；不是把值清空或生成第二份元数据文件。

ID为0/省略的首次发布草稿保持原样，即便标题/封面还未填完也允许初始化和打包，真正上传准备仍要求填完整。首次SteamCMD执行前标题/描述正常提交；返回真实ID后立即保护。工具可能删除VDF注释，因此上传前只在内存保留原文，工具结束（包括先写回ID后失败）后合并其实际ID、恢复原注释并保护元数据；不产生备份，不回填0。若其他有效字段意外变化，候选验证失败而保留SteamCMD当前文件，不静默覆盖。

修改按活动字段token位置进行，处理BOM、CRLF、中文、真实多行、转义引号及同一行多个字段；不误伤说明正文中的//、花括号或相似字段文字。先验证候选临时文件与预期有效字段完全一致，再原子替换；无变化不写文件，重复执行不叠加注释。visibility、previewfile、changenote仍为原值并继续有效，本次不自动注释；后续标题/描述以Steam网页为准，手动取消注释会在下一次执行时被重新保护，不能将ID改0绕过。

21项CrossMod发布离线检查通过，所有HTTP/SteamCMD均模拟。新增覆盖已发布双语全文注释与草稿不变、BOM/CRLF和空行保留、同一行/不带引号字段、重复运行、首次写回ID、失败保留ID、工具删注释后的恢复及不完整未发布模板。旧重复打包断言调整为第一次保护后字节稳定；首次发布多行描述仍按完整文本提交，不恢复旧的强制覆盖行为。

真实执行仅init-steam，无打包/登录/联网/上传：现有AutoLoad VDF中的title/description已完整注释，真实ID3850215322、私密visibility=2及其他有效字段保持不变；另外四份ID0草稿逐字节不变，第二次初始化全部字节不变。没有重编模组、升级版本、安装/同步游戏或再次修改工坊。AGENTS、根README、发布和测试说明已同步，后续项目遵守此发布后保护规则。

## 21. Create/Update双VDF简化流程（2026-12-04，取代第20节）

用户要求取消自动注释与恢复文案，以两份可自行维护的VDF管理。五个旧<模组名>.vdf均已迁移为<模组名>_Create.vdf，并生成对应_Update.vdf，共十份，均由现有.gitignore例外允许入Git。四个未发布Create完整保留原内容；AutoLoad旧注释已一次性还原为完整可编辑标题和双语描述，真实ID3850215322、原私密设置和封面路径保留。旧单VDF文件不再存在，不在脚本内保留旧布局兼容或迁移分支。

Create包含完整首次信息，并是ID的唯一依据：publishedfileid为0或省略时提交Create，非0时提交Update。脚本只将Create的真实ID同步到Update，不再自动注释、删改或恢复title/description等文案。Update默认仅appid、publishedfileid、contentfolder、changenote；用户可自由增加标题、描述、预览或可见性，明确控制每次提交字段。不把Create的可选字段复制到Update，省略字段便不会覆盖Steam网页编辑。Create即使保留旧封面路径也不妨碍已发布后的内容更新，因为只验证当前选中的Update的内容路径/可选封面。

SteamCMD直接接收选中的持久化VDF。首次执行后工具写回Create中的真实ID，脚本再同步到Update；即使工具失败但已写回ID，也保留并同步，后续选Update而不重复创建。后续执行仅提交Update，不改Create；不生成临时上传VDF、不在内存备份原文、不恢复被SteamCMD清掉的注释。init-steam与默认pack只创建缺失模板，不覆盖已有任何字段，ID同步发生在Steam上传准备和工具结束后。不要删除Create或把其真实ID重置0。

原protect_steam_metadata及相应恢复/注释代码已移除，发布脚本从396行缩为363行，Nexus既有功能及安全检查保留；用户维护的Update字段与BOM/CRLF格式除必要ID值外保持原样。脚本仍只负责打包/显式上传，不构建或安装。

20项离线发布检查通过，全部HTTP/SteamCMD模拟：两份模板/0与非0自动选择、首次ID写回和再次选择Update、失败后保留ID、纯内容更新不提交Create页面字段、Update可选字段自由提交且仅改ID、缺少Update ID自动补齐、Create旧封面缺失、双语多行/重复运行、包结构及Nexus既有流程。删除失效的自动注释/恢复测试，没有为保持旧断言恢复复杂逻辑。

真实本地仅执行init-steam及五个模组的参数准备检查；AutoLoad选择TE2_AutoLoad_Update.vdf且ID3850215322不变，其他四个仍选择ID0的Create。未运行真实SteamCMD或再次上传、公开条目、重编/升级业务模组、重打真实ZIP或安装/同步游戏。AGENTS、根README、发布/素材/测试文档均按此新流程更新；后续新增模组也使用Create/Update两份文件，沿用英文先、三空行后中文和三个固定标题的用户文案规范。

## 22. 仅保留Steam上传（2026-12-04，取代历史发布脚本流程）

用户要求移除Nexus全部代码与目录，并进一步明确脚本不负责打包、不自动创建或补齐VDF，默认由用户提供。release/upload_steam.py从原363行缩为83行，只保留参数、读取ID、Create/Update选择、必要ID同步及SteamCMD调用；没有API客户端、分片/重试、ZIP遍历、模板生成或包扫描。
release/nexusmod连同六份旧ZIP已移入系统回收站，没有新建备份。原TE2-All-in-One.zip按既有产物保留且本轮未更新；不应视作最新构建。六个Steam构建目录、ModMenu SDK和服务端模板保留。业务DLL未重编、版本未改，游戏目录未写入。

新入口：python release/upload_steam.py TE2_AutoLoad --dry-run；实际上传去掉--dry-run并提供STEAM_USERNAME及工具路径。必须提供release/<模组名>_Create.vdf与_Update.vdf，且各有一个有效publishedfileid；即使首次上传也预先检查两份文件。缺失文件/ID直接报错，不生成模板、不插入缺失字段。Create ID=0选Create，非0选Update，只替换已有Update ID，其余内容保持原样；参数或其他发布字段正确性由用户及SteamCMD负责。
所有十份现有VDF保留：AutoLoad两份继续为真实ID3850215322，其他四组仍为0；双语说明、标题和封面不改。首次上传即使传输失败但已写回ID也在finally中同步，防止重复创建。密码/Guard不传入参数或子进程环境，由SteamCMD交互或缓存处理。

10项离线检查通过：Create/Update选择、首次写回及失败保留、缺失/无效VDF和ID拒绝、用户可选更新字段/双语真实换行/BOM/CRLF保留、重复准备字节不变、无参数/非法模组名报错及凭据隔离。所有SteamCMD调用均模拟。已对真实五模组分别执行dry-run：AutoLoad选Update且ID3850215322，其他四个选ID0的Create；十份VDF及既有整合ZIP逐字节不变，nexusmod未重建。没有执行真实上传或安装游戏文件。AGENTS、根README、发布/AutoLoad/素材/测试说明及ModMenu SDK说明已同步，两份随包说明也已复制到Steam目录，未重编DLL。

## 23. 交互式Steam上传入口（2026-12-04，取代第22节的入口方式）

唯一脚本改名为release/upload_steam.py，旧文件已移走，不留兼容副本；.gitignore例外、离线测试导入、根README、AGENTS、发布说明及ModMenu SDK说明统一使用新文件名。历史章节中的文件名也已统一，旧子命令/打包流程仍仅作历史记录。
直接运行python release/upload_steam.py，按现有TE2_*_Create.vdf列出模组，按编号选择后显示首次创建/更新、所用VDF和ID；操作默认1仅预览，明确选2才上传，0取消。错误编号/操作可重试，回车或0可退出模组选择，Ctrl+C/EOF正常取消。保留可选模组名和--dry-run；指定模组的dry-run完全不询问上传或账号。
选择上传后账号名优先STEAM_USERNAME，缺失才询问，不落盘；工具优先--steamcmd/STEAMCMD、本仓tools/steamcmd/steamcmd.exe、PATH，找不到才询问完整路径。SteamCMD使用subprocess.run继承Python所在终端的stdin/stdout/stderr，不另开窗口；登录、密码/Steam Guard输入及日志都在原终端完成，Python不捕获或记录密码、验证码，子进程环境继续排除对应变量。
Create/Update选择、用户提供VDF且缺失即报错、仅同步已有Update ID及失败后保留真实ID等规则不变；没有恢复打包、模板生成或字段补齐。所有业务DLL、版本与实际游戏安装保持原样。
17项离线检查通过，全部SteamCMD调用模拟，新增交互菜单、预览默认值、取消、无效输入重试、缺失VDF、账号与含空格工具路径提示、dry-run跳过上传提示及标准流继承检查。真实五模组dry-run和菜单预览只做本地验证；未实际上传、运行真实SteamCMD或安装到游戏。同终端交互登录尚未用真实账号重新验证。

## 24. 用户名配置与单进程批量上传（2026-12-04）

release/upload_steam.py最开头新增STEAM_USERNAME=""，用户可填账号名，优先级为全局变量、同名环境变量、交互输入；仓库保持空值，没有代填实际账号或保存任何密码/验证码。只询问账号名的行为和SteamCMD原终端交互保持不变。
菜单编号支持英文/中文逗号、空格混合多选，如1,2,4或1 2 4；整组非法编号拒绝并重试，重复模组按首次选择顺序去重。命令行也支持多个模组名，如python release/upload_steam.py TE2_AutoLoad TE2_Qol --dry-run。逐项检查已有Create/Update及ID后，默认仅预览，明确选择2才上传。
实际上传仅调用一次subprocess.run，命令由一次+login、每个选中VDF对应的+workshop_build_item、一次+quit组成，不生成额外脚本或临时VDF。单模组仍用work/<模组名>/upload；多模组共用固定work/CrossMod/steam-upload。进程结束或失败后遍历全部选中Create/Update同步已写回ID，保留部分成功结果，不自动重试；不将SteamCMD退出码视为各项均成功，提示用户逐项查看结果。
23项完全模拟SteamCMD的离线检查通过，新增全局用户名覆盖环境变量且不询问、多分隔符/去重/选择顺序、单进程单次登录、多个CLI参数dry-run无提示、混合非法编号重试、任一VDF缺失时整体不上传和失败后多份ID分别保留。文档、AGENTS与本交接已同步。本轮不运行真实SteamCMD、不实际上传或安装到游戏，现有十份VDF及业务DLL不改。

## 25. LAN 随包附带独立服务端、Compose 单文件配置（2026-12-04）

用户要求不要.env，只用compose.yaml，默认TE2_ADVERTISE_ADDRESS=127.0.0.1、TE2_ADVERTISE_PORT=5055、TE2_VERBOSE=false；并将TE2_LanServer作为TE2_Lan子目录随工坊订阅包发布。本轮仅准备本地发行内容，未运行SteamCMD或上传，不安装游戏、不启动/关闭游戏。

Deployment/compose.yaml原先已直接填地址/端口，但TE2_VERBOSE误写5055，本轮改为false；没有恢复.env或变量替换。StageSteamServer移除.env.example复制，明确排除Deployment/.env*，输出改为release/steam/TE2_Lan/TE2_LanServer，包含9文件（app四文件、compose、Dockerfile、.dockerignore、NOTICE、README）。StageSteamMod后通过StageBundledLanServer自动Restore/Build独立项目，避免LAN清理自身输出时丢失服务端；单独构建Server也更新同一嵌套目录并刷新LAN的mock更新时间，不再生成新的同级服务器目录。保留原来4项订阅状态、其他模组和AutoLoad同步规则；根TE2_LanServer不会被AutoLoad当作BepInEx插件安装。

LAN发行版本升1.3.3（程序集/Plugin/README/归属说明同步），现包含此前Server1.0.4已修复的共享核心；独立服务端程序版本仍1.0.4，运行协议不变，本次没有额外服务器业务修改。docs/README-LanServer.md改为编辑compose后docker compose up -d，端口变化需同步修改ports左侧宿主端口，容器右侧5055/udp不变；更新保留compose个人配置后--build。README-Release、根README与AGENTS相关发行路径同步。只更新LAN Update VDF的本次changenote，保留其真实publishedfileid3850262314和contentfolder，未更改Create或其他VDF。

验证仅做相关Release构建与包结构/入口检查：LAN构建自动构建并合入Server成功，0警告0错误；核对LAN DLL1.3.3.0、Server DLL1.0.4.0、完整LAN包14文件/Server9文件、必要Photon依赖和许可说明存在，新LAN包无.env且compose无变量替换，三个默认值准确；嵌套Server --check-config用127.0.0.1/5055/false通过。修改Server独立构建mock更新时间后再构建Server，0警告0错误，确认LAN插件仍存在、嵌套9文件和无.env。未运行网络/上传无关回归、SHA或Linux/Docker实际运行。

清理旧release/steam/TE2_LanServer同级生成目录（其中仍有旧.env）的完整命令被自动审批blocked by policy拒绝，命令未执行；没有重试删除、使用替代工具或绕过限制。新LAN发布目录已符合要求，旧同级目录仅作历史残留、不在LAN VDF上传范围，最终已向用户说明旧目录尚保留。后续不要据此恢复同级Server输出或.env生成。

## 源码Git远端与提交规则（2026-12-04）

用户授权将D:\Escapists2Mod当前源码提交并推送到git@github.com:zzbaw130/TE2-Mods.git，使用main分支和已有本地历史，不重建仓库、不强推。首次检查远端为空。源码、文档、必要测试、五份preview.jpg、上传脚本及十份公开VDF纳入Git；生成发行目录、ZIP、cache/work、工具二进制和构建缓存按既有规则忽略，历史中未发现DLL/EXE/ZIP或私钥路径。
提交前23项上传脚本离线检查通过；没有运行真实SteamCMD、实机业务验证或安装游戏。上传脚本工作区已有用户填写的Steam账号名，仅在Git暂存内容中改为空默认值，工作区原配置保留，所以提交后该文件预计仍显示一处本地修改；不能把它误认为漏提交的上传功能，也不要将真实账号配置提交。后续优先环境变量或按同样规则只提交空默认值。推送结果与提交号以Git远端和当次最终回复为准。

## 26. 恢复游戏内对外端点配置（2026-12-04，LAN1.3.4，仅本地构建不上传）

用户明确要求将对外地址/端口加回游戏内ModMenu，默认自动，使用樱花FRP时由主机手填，从而无需另运行独立服务端；本轮明确先不上传Steam。只修改LAN配置包装、双语声明/说明、对应测试和LAN Update的本次changenote，不修改共享Photon核心、独立服务器程序/协议或ModMenu业务，不执行SteamCMD、Git推送、游戏安装或启动/关闭游戏。

Plugin重新绑定Connection/AdvertiseAddress（string默认空）与AdvertisePort（int默认0，0..65535），沿用历史相同键和既有TE2_Lan.cfg，不迁移或清理个人配置。两项都通过现有配置事件合并重启、离房只读/校验、重连确认与Start/Stop清理；新增地址校验允许空/全空白自动、否则仅IPv4/裸域名，拒绝协议前缀/路径/带端口/IPv6，端口须0..65535。LanRuntime保留三参数Enable供现有入口兼容，并新增五参数重载，真实插件使用新重载调用已有PhotonLiteServer.Start(port,log,verbose,advertisedHost,advertisedPort)。手动地址去首尾空白；对外端点只用于本机内嵌服务端回传，不改变本机游戏的初次连接目标或监听端口。

自动判断并不探测公网/FRP：地址为空时，既有核心优先使用收到玩家数据包的本机目的网卡地址，取不到则按到玩家的路由选本机地址；对外端口0使用本机监听Port，不发现公网映射。普通局域网/Radmin可保留默认；FRP主机连接127.0.0.1:5055，对外填节点域名/远程25055，frpc UDP远程25055映射本地5055；客机连接该节点域名:25055，对外空/0。原版进房重连会让主机也使用回传的公网入口，因此主机必须能访问穿透地址。双语字段标签/描述明确这些语义，文档补齐示例，清除手动设置即可恢复自动。

版本升LAN1.3.4（DLL/Plugin/README/归属说明同步），独立Server保持1.0.4。正常Release构建0警告0错误并由现有targets自动更新release/steam/TE2_Lan及其TE2_LanServer子目录；核对实际发行DLL1.3.4.0、声明7项/两个新字段默认空和0、完整服务端部署仍存在且LAN包无.env。不生成ZIP、不安装游戏、不操作远端或原有被拒清理目录。

必要验证：新增tests/TE2_Lan/Client --advertise，编译实际生产Plugin/LanRuntime/声明适配，21项定向检查通过：默认自动、重复Start订阅、官方无服务端启用、五参数转交、FRP首尾空白规范化/端口区分/一次合并重启/初次连接不被覆盖、重连确认、非法地址与端口、在线只读/错误离线解锁、清空恢复自动、切官方恢复设置与协议、Stop取消订阅、双语声明和真实发行DLL调用已有五参数Start的Cecil入口检查。测试构建0警告0错误。旧manifest数量/room-lock四字段断言同步，但未声称重跑完整旧客户端/UDP/业务大规模回归；没有SHA或游戏内/真实FRP双机实测。tests/README添加选择性入口。

此前官方地区连接失败排查仍未定因：本机最新可读游戏日志停在12/4 06:40，加载LAN1.3.2且AutoLoad提示Steam未登录，没有对应截图的官方连接尝试；用户确认重开后直接官方也失败。独立work/TE2_Lan/official-probe用原版Photon SDK/资源内AppId完成global UDP/TCP与cn UDP地区查询和认证，以及asia/cn MasterServer连接/加密/认证，均返回0，未创建/加入房间，未使用Steam认证或输出Token。只能证明本机当时基本官方连通性正常，不能声称原游戏或Steam平台链路已修复。曾请求用户在本机复现后通知读取新日志，尚无该确认；本轮对外配置功能没有冒充解决此问题。

## ModMenu配置内容边界修复与changelog规则（2026-12-04，1.9.2）

用户明确仅修配置列表及说明区域超出底板，按初始分辨率处理，不修途中切分辨率、页签、行内控件、tooltip或其他疑点。本轮仅修改ModMenu及发布规则/说明。ModMenuPage在创建时完成一次Canvas布局，读取原生T17ScrollView.m_ViewPort（普通ScrollRect及原生父容器作为兼容回退）的可视边界，与页面及原生行范围交集计算列表和说明共同左右边界，避免直接复制未裁剪原生行宽。纵向保留原生应用按钮/行高间距并约束于页面内，说明区和列表互不重叠。两区域均转换为父页面归一化anchorMin/anchorMax并清零offset，而非固定像素位置；配置行、底部按钮、页签和其他模组UI行为不改。

版本升1.9.2（Plugin及日志、SDK说明同步）。正式net35 Release构建0警告0错误；仅执行ModMenuChecks --layout-core的24项相关检查，覆盖1280/1920/2560/3840宽度、两种父pivot、越宽模板裁剪、说明对齐/不重叠及归一化锚点边界。Cecil读取实际Steam发行DLL确认BepInPlugin1.9.2，Configure有两处AnchorContent调用；核对声明、完整SDK、封面均保留。未启动游戏或进行真实2560x1440实机复测，不把离线几何检查当作截图故障实测消失。

发行按当前规则仅更新release/steam/TE2_ModMenu（构建自动生成），不恢复已废止的Nexus/独立ZIP产物，不更新既有整合ZIP或其他模组发行目录。暂不安装，不运行AutoLoad同步，不执行SteamCMD上传。ModMenu Update VDF保留真实ID3850261406及路径，changenote写入最新版本1.9.2和双语修复说明；此前该字段为空，没有其他待合并说明。

用户新增发布规则已写入AGENTS.md并同步docs/README-Release.md：每次生成/更新模组发行内容都必须维护changelog，沿用对应Update VDF的changenote，不另建重复发布元数据。仅保留最新待上传版本标题，累计自上次确认成功上传以来的全部改动；多次修改升版本但未上传时更新标题并保留/合并旧改动，构建、预览或上传失败不清空；确认上传成功后的下一轮才重新累计。首次使用Create时同步其changenote。版本在正文及DLL维护，不添加标准VDF不支持的version字段；本轮不改上传脚本，不改其他模组的待上传记录。

## ModMenu动态分辨率适配（2026-12-04，1.9.3）

用户提供游戏内修改分辨率后的截图：页签缺口横条和底部按钮与底板错位，要求重新考虑游戏中分辨率缩放。继承暂不安装/只做核心验证偏好。本轮仅ModMenu。原版QualityManager.SetResolution/SetFullScreen发Pre/PostScreenChangeEvent；Screen.SetResolution是异步的，ResolutionOptionItem另通知CameraManager刷新；T17AspectRatioFitter.Update根据Screen宽高比在1.8阈值切换HeightControlsWidth/WidthControlsHeight，再由Unity Canvas/RectTransform布局完成。不能在调用SetResolution后立刻假定最终几何已稳定。

新增ModMenuLayoutWatcher附在各原生T17TabPanel，订阅/退出解绑PostScreenChangeEvent，接收OnRectTransformDimensionsChange和OnEnable通知，以LateUpdate等待原生Update/宽高比拟合后ForceUpdateCanvases并统一重排。比较缓存的Screen宽高只用于捕捉异步分辨率落地；无变化不扫描/重建UI。回调合并，刷新期间抑制自触发布局反馈；菜单隐藏期间变化在重新启用后处理。

ModTab重新读取原生页签位置，更新新增齿轮页签并重建缺口分隔图形；ModMenuPage重新复制当前原生页面Rect布局、重取原生滑条行/可视区域/底部按钮边界，刷新行模板、列表、说明和三个底部按钮。底部按钮也采用相对页面锚点并限制在当前页面内。重建可见配置行复用旧ModSetting对象，保留未应用数值/文本/不完整输入，不Commit/Save；分组展开沿用原集合，恢复滚动比例和原选中配置项。重新Show也先刷新几何，避免隐藏页面保留旧布局。没有修改QoL/LAN等业务、联机协议或存档格式。

版本升1.9.3，Plugin日志/SDK说明一致。正式net35 Release构建0警告0错误；仅ModMenuChecks --layout-core的37项相关检查通过：原布局裁剪/锚点、16:9到5:4/16:10/超宽再返回的按钮重算与边界/说明不重叠，以及真实ModSetting未应用文本、不完整数字草稿和原始配置值保留。Cecil读取Steam成品确认1.9.3、观察器回调、原生事件订阅/解绑和重建入口；保留SDK/声明/封面。未启动/关闭游戏，实际连续分辨率切换与截图问题仍待实机复测。

更新release/steam/TE2_ModMenu；按累计规则Update VDF只保留最新1.9.3标题，保留1.9.2内容边界修复说明并追加动态重排双语说明。保留真实ID3850261406、Create/VDF其他元数据及所有其他模组待上传记录；未运行SteamCMD、AutoLoad同步，不安装，不生成废止ZIP或刷新整合包。

## 版本Git回退规则与QoL分辨率响应（2026-12-04，1.33.5）

用户明确要求每次版本变动都记录Git。已将规则写入AGENTS：先记录当前基线，版本修改/核心验证/说明完成后提交该版本源码与changelog，生成物/个人配置/凭据不入Git，不自动推送。开始时有此前LAN及ModMenu等未提交工作，先独立保存回退基线adec5c4（ModMenu1.9.3、QoL1.33.4及当时其他源码状态），然后才修改QoL。仓库未配置提交身份，使用既有提交的作者身份作为本次git -c参数，不更改全局Git配置。基线索引中的Steam账号清空，保留工作区本机填写值；此工作区差异不属于QoL变更，不在后续QoL提交中再次暂存。

新增QolLayoutRefresh/QolLayoutWatcher及纯状态LayoutRefreshGate，QoL Start/Stop绑定/解绑原生QualityManager.PostScreenChangeEvent；Screen实际宽高变化兜住异步SetResolution，父Rect变更和OnEnable/原生BaseMenuBehaviour.Show触发失效。启用时仅一次枚举现存菜单/HUD，后续窗口通过Show和HUD初始化入口注册；无变化时仅比较屏幕尺寸，不搜索场景或重建UI。隐藏页保留失效，首次显示在当帧LateUpdate等待Canvas布局稳定后处理；活动观察器和原生事件在停用/销毁时清理。

刷新统一排序：原生InGameRootMenu先复制隐藏工作台页/口袋预览和新增页签几何，HUD及扩容背包后更新，工作台跟随背包，再处理其他窗口，最后制作提示、物品多级提示，避免父锚点尚未更新时先排子提示导致首次打开落后。只调用视觉布局入口；HUD恢复原生几何基准后平铺，不重填物品；背包强制Reflow但不Populate/转移；工作台按当前root重排；NPC页面按名称匹配原生层级复制Rect/Grid并重定位额外页签；制作绿色底跟随当前原生图标。

追踪日志重排说明Viewport/列表并保存滚动位置，说明内容相同但宽高改变也重新测量文本高度。制作tooltip和物品tooltip在布局版本变化时恢复原生基准、重新读取框体/页脚/材料/子控件边界并重排；物品提示保存产品/材料链接路径（含索引）及各层滚动，尽可能恢复同一提示链。制作材料子提示先临时保留，材料框排完后再重新定位。待刷新时避免使用旧指针几何提前裁掉提示链；只有同源同内容的原生重复提示可暂缓几何重绑，真实换物品仍按原流程。地图名称沿用当前图标/地图边界并在刷新时补一次定位，暂停提示原已按Screen比例绘制。未新增配置、运行文件、存档字段或网络协议，未重新执行存取/交易/制作。

版本升QoL1.33.5，正式net35 Release构建0警告0错误。新增tests/TE2_Qol/Resize直接引用正式生产DLL，28项核心检查通过：隐藏多次失效/首次显示/同屏幕父布局/正常帧空闲状态，16:9到5:4、超宽再返回的背包/工作台边界，Cecil确认父窗口→制作→物品提示顺序、原生事件订阅/解绑、HUD不重填和视觉适配入口；无Unity运行时实例化，不能解释为已实机复现通过。核对实际Steam成品BepInPlugin1.33.5和两个原生入口、声明/说明/封面均在。不跑hash或无关大回归；未启动游戏或进行真实分辨率切换实测。

仅更新release/steam/TE2_Qol及对应Update VDF（真实ID3850262117保留），本来changenote为空，现列最新1.33.5双语说明。其他模组发行内容与待上传记录不改，不运行SteamCMD、不安装、不同步AutoLoad，不恢复旧ZIP流程。完成后仅暂存本轮QoL源码/测试/说明与HANDOFF并作独立版本提交，不推送远端。

## QoL有效布局复用优化（2026-12-04，1.33.6）

用户要求仅首次打开或布局失效时重排，普通再次打开直接复用。修改前1.33.5基线已在Git提交3df7284，本轮不混入release/upload_steam.py本机账号差异。版本升1.33.6，仅修改QoL刷新调度/相关测试/说明。

LayoutRefreshGate记录窗口及父容器的本地Rect，尺寸比较带0.01 UI单位容差；首次采样保留初始dirty，后续只有实际矩形变化才失效。OnEnable不再Invalidate，只注册活动观察器并校验缓存；原生Show钩子也只CheckGeometry，不再无条件Changed。重复打开且布局版本/尺寸不变不会Wake，不强制Canvas，不分配刷新列表或重新布局。同尺寸的重复尺寸通知和微小浮点抖动被过滤，窗口平移/动画的世界矩阵不作为无条件失效依据，避免每次打开触发布局。

全局真实几何变化geometryPending与局部待处理pending分离：只有分辨率/全屏通知、屏幕实际宽高或实际父/窗口矩形变化才推进窗口Version。首次局部窗口唤醒不会推进其他窗口版本；有工作时先完成Canvas，再检查实际几何、过滤掉有效窗口后排序派发。TooltipVersion独立，仅真实全局变化或实际有窗口重排后更新，普通再次打开不带动提示链重建。隐藏期间保留dirty/旧版本，首次显示处理。布局异常不记为成功缓存，保留dirty供后续打开/事件重试，不主动安排每帧重试。

核心验证：正式net35 Release构建0警告0错误；仅tests/TE2_Qol/Resize的39项定向检查通过，新增首次采样、连续普通重开复用、隐藏父尺寸变化、相同回调/浮点抖动过滤及实际成品OnEnable/Show无无条件失效、派发前过滤入口。原有几何往返、依赖顺序、事件清理和HUD不重填检查保留。Cecil读取实际Steam成品确认BepInPlugin1.33.6、两个提示实现都使用独立TooltipVersion；声明/README/封面均在。未做hash或无关大回归，未启动游戏，真实FPS/GC和分辨率切换仍未实机测量。

更新release/steam/TE2_Qol及对应Update VDF，保留真实ID3850262117；changenote仅保留最新1.33.6标题，同时保留此前未上传的1.33.5界面适配说明并追加本次低开销复用说明。未改其他模组发行物，未安装/同步AutoLoad/上传或推送远端。完成后作为QoL1.33.6独立本地Git提交。


## QoL低分辨率工作台与背包布局（2026-12-04，1.33.7）

用户提供1024×768截图，要求左侧保持原生格子、右侧根据剩余横向空间缩放；右侧不能显示完整原生格子时不强制对齐隐藏隔间。修改前1.33.6已有Git基线22dcb6a，仅保留release/upload_steam.py个人账号差异，未将其加入本次提交。

只读对照原版T17GridLayoutGroup.SetCellsAlongAxis：固定列/行网格按容器尺寸计算m_CurrentSizeFactor，m_NewCellSize与m_NewSpacing使用同一个系数。实际问题来自DeskPageLayout.AlignCombined无条件采用右侧bagCell，并把左侧剩余宽度均摊为水平间距，造成左侧格子过小且过分分散；右侧本身也只缩格子、没有同比缩spacing。

BackpackLayout现在按可用宽高同时限制统一缩放系数，单元格和间距同比变化，InventoryPaging实际Grid使用计算后的Gap；TryGrid在目标坐标系读取真实横/纵间距。背包底板仅在候选对齐区域可显示完整原生大小单元格时对齐左侧底部，否则使用独立可用区域。DeskPageLayout对齐保留左侧原生格子和水平间距；右侧被缩小、左侧自身受限或对齐会压缩左侧时直接回退独立布局，不再为底部对齐缩格子。原生12/6容量且不能对齐时直接Restore原生Rect/Grid，完整保留原版左侧；6/12等自定义容量在原左侧边界内独立排列。不改容量/物品、输入、协议或存档，不改变已有布局失效/复用调度。

版本1.33.7。正式net35 Release构建0警告0错误；只运行tests/TE2_Qol/Resize --storage-layout的14项定向几何检查，覆盖窄右侧同比缩放/六列占宽、宽/窄/高度不足的底板条件对齐、6/12和12/6工作台独立布局、空间充足对齐及不得为对齐缩小左侧。未运行无关回归/hash，未启动游戏，截图效果及真实分辨率切换仍需实机复测。

构建自动更新release/steam/TE2_Qol，Update VDF保留真实ID3850262117，仅保留最新1.33.7标题，累计此前未上传的1.33.5/1.33.6说明并追加本次双语修复。更新使用说明与测试入口；未改其他模组发行物，未安装/AutoLoad同步/上传/推送远端。作为独立QoL1.33.7本地Git提交。


## QoL双面板等宽等间距布局（2026-12-05，1.33.8）

用户明确要求采用space=(ws-2*wp)/3，空间足够时左右面板等宽、两侧及中间三处间距相同；放不下保持原生左侧尺寸、右侧剩余空间缩放。只核心验证，更新QoL发行/工坊源、累计changelog并Git记录，暂不安装。修改前版本1.33.7已有Git基线b9cf8cd；release/upload_steam.py个人账号差异保留，不暂存。

原生资源确认Player1/SafeZone锚点0.05至0.95，MenuPanel锚在SafeZone左边中点；CanvasScaler参考1920×1080，matchWidthOrHeight=1按高度缩放。原MenuPanel设计宽828，所以1280×800时约613像素，两个全屏可放、原90%安全区不足，原来QoL仅取left.xMax到safe.xMax造成右侧变窄。

BackpackLayout.TryPair使用当前玩家SafeZone父可视区域和左侧BackingGraphic实际宽度，计算三等间距；为避免面板贴边/相碰，三处间距至少保留一个原生grid spacing。NativeInventoryPanels仅平移MenuPanel的anchoredPosition.x，保留y、原生尺寸、格子/页签内部布局；从当前边缘增量校正，0.01容差避免重复写位置，不扫描场景、不新建UI。右侧面板直接采用相同wp和公式右起点，横向可利用原安全区之外的屏幕边缘空余，不修改SafeZone本身、地图或HUD。纵向仍使用原安全边距及警戒星限制，保持原有条件对齐。放不下时恢复初始原生MenuPanel横向位置，再按旧剩余空间计算右侧并同比缩放格子/间距。恢复原生背包/容量重新绑定时ResetAll也还原菜单位置。分辨率响应继续走现有失效调度，普通有效窗口不因此重建。

版本升1.33.8。正式net35 Release构建0警告0错误，tests/TE2_Qol/Resize --storage-layout的28项定向检查通过：1280×720/1280×800/1024×768/超宽及返回、三处等间距、最小间距不足回退、带偏移玩家视区、格子同比缩放和条件对齐；Cecil确认实际定位入口使用公式及平移、不改尺寸/缩放/锚点，ResetAll调用原位置恢复。仅离线几何/IL验证，没有Unity运行时实例化，未启动游戏、未声称截图或真实切换实测通过。未运行hash或无关回归。

构建自动更新release/steam/TE2_Qol（DLL、声明、README及封面）；Update VDF保留真实ID3850262117，只保留最新1.33.8版本标题，保留此前1.33.5至1.33.7未上传改动说明并追加等宽等间距双语说明。使用说明和测试入口同步。不改其他模组发行物、不安装、不执行AutoLoad、Steam上传或Git推送；本轮源码/说明/核心测试作为QoL1.33.8独立Git提交。


## QoL双面板留白比例及原生工作台格子外观（2026-12-05，1.33.9）

用户截图反馈双面板中间太窄、右侧等宽但格子视觉小于左侧，要求剩余宽度按2:1:1分配并尽量复用原版左侧逻辑。已明确按中间2份、左右各1份实施，整体保持居中。修改前1.33.8基线9429869，仅release/upload_steam.py个人账号差异，不暂存。继续只做核心验证、更新QoL发行及工坊源、累计changelog并Git记录，暂不安装/上传。

BackpackLayout.TryPair外边距改为(ws-2*wp)/4，中间2倍；仍读实际玩家视区和原生左侧宽度，不足原生grid spacing时走原有窄屏回退。原生资源确认工作台InventoryItem格子122、spacing6，HUD背包InventoryItem_HUD原生138；两种模板的Content及Smoke等内部锚点/offset不同（工作台Content sizeDelta+14，HUD -10），原代码右侧虽使用工作台Grid cell/spacing和面板宽度，实物仍是HUD模板，导致视觉边框/图标尺寸不一致。

新增DeskSlotAppearance，仅一次采集工作台格子的根边框sprite、Image类型/比例、按钮状态sprite及物品变体sprite数组，以及Content、DurabilityText、Smoke的原生RectState。右侧普通格和独立手持格首次采用该皮肤和内部锚点；不替换InventoryItem组件，不复制工作台物品/tooltip配置/回调，不改背包物品索引、绑定和点击。每格缓存自己的原HUD外观，ResetAll先恢复原sprite/按钮变体/内部Rect再恢复背包；按钮override清空后让恢复的spriteState按当前状态重设，避免固定覆盖图冻结物品变体。只在新格子第一次使用时复制，不在每帧重建/复制；原布局失效与同比缩放机制继续保留，高度或窄屏不足时仍允许右侧缩小。不改存档/协议或生成新的运行文件。

版本1.33.9，正式net35 Release构建0警告0错误；tests/TE2_Qol/Resize --storage-layout的31项定向检查通过，更新1280×720/1280×800/1024×768/超宽往返及偏移视区的留白比例，保留窄屏回退/格子同比缩放/条件对齐，Cecil检查实际皮肤应用及原外观恢复入口、皮肤不调用物品绑定。未进行Unity运行时/截图视觉实测，未启动游戏，不跑hash或无关回归。

release/steam/TE2_Qol随构建更新，Update VDF保留真实ID3850262117；最新标题1.33.9，累计保留此前未上传分辨率、复用、窄屏及双面板功能，将已被替代的三等间距说明合并为最终2:1:1规则，并追加原生工作台格子皮肤双语说明。README/测试入口同步。不改其他模组发行物，不安装/AutoLoad同步/上传/Git推送。本版本形成独立本地Git提交。


## QoL同一布局bug继续修复，保持1.33.9（2026-12-05）

用户更正留白比例为左2、中间1、右2；要求自定义工作台保持原生标签/格子之间协调留白，并修复背包切12格后底板仍过高。用户明确本轮不要改版本号，优先于通用升级版本规则，保持SessionFrame.Version及包版本1.33.9，只累计当前changelog并形成独立Git修复提交。修改前基线0ded549，release/upload_steam.py个人账号差异保留，不暂存。

TryPair现在以(ws-2*wp)/5作为中间间距，左右外边距均2倍，保持整体居中及原窄屏回退。原生工作台使用各分区的RectTransform锚点分别分配标签与网格间、分区间空间；自定义DeskPageLayout原来把这些全部当作6/8 UI单位的grid.spacing，导致标签贴近单元格。DeskLayout.Capture现在在任何自定义修改之前，从原生Drawer/Hidden的Backer和ItemList矩形读取两种留白，标签留白取两分区均值、分区留白单独保存，除以原root.height归一化；Apply随当前root.height还原。Calculate分离格子行间距、标签下留白、分区留白，按可用高度排列。AlignCombined也必须先满足这些原生留白；剩余空间按原留白比例分配，不能为对齐把标签挤紧，不够就回退独立布局。

右侧底板问题在于BackpackLayout.Calculate把Frame始终设为整个可用area，而只有Viewport按当前行数收紧；当两行候选无法对齐或沿用较大的可用区域时，12格下面仍留整块空白，并非一定漏了容量事件。现在在计算实际Rows、Cell和Gap后的Viewport下缘加原生内边距生成Frame底边。原Reflow在LastCapacity变化时会重算并Place背景，因此18→12立即按两行收紧，12→18恢复三行；复用原生尺寸变化通知使NativePanelGraphic重新绘制，不新增持续重建或每帧强制Canvas操作。纵向上限/地图警戒星避让、原生格子外观、输入、容量数值和物品数据不改。

正式net35 Release构建0警告0错误；仅tests/TE2_Qol/Resize --storage-layout的37项定向几何/IL检查通过，更新2:1:2比例并新增原生标签/分区留白、不挤压留白的对齐回退、18/12/18底板高度及边距。未跑hash或无关回归，未启动游戏，实际截图显示/容量切换仍需实机复测。

构建更新release/steam/TE2_Qol，DLL及README版本仍1.33.9；Update VDF保留最新1.33.9标题和真实ID3850262117，旧比例修正为最终2:1:2，保留其他全部待上传改动，追加原生留白及容量底板双语修复说明。未修改其他模组发行物，不安装/AutoLoad同步/上传/推送。源码、核心测试和文档作为独立同版本修复提交。


## changelog精简规则（2026-12-05，版本不变）

用户要求changelog只用“版本号：简要改动”的简短中文，不要英文及详细实现。已更新AGENTS.md及docs/README-Release.md；累计未上传改动仍保留，但按玩家感知归并同类事项，只列最新版本号，不改变description双语规则。当前QoL Update VDF的changenote精简为“1.33.9：优化不同分辨率下背包、工作台及提示窗口的显示，提升界面刷新效率，修复背包容量调整后的底板显示异常。”，保留工坊ID/路径/版本及其他元数据；其他模组changelog未主动修改。本轮仅发布文案和规则，不构建/安装/上传、不改版本。个人上传账号差异保留不暂存；独立Git文案提交。


## ModMenu 按设备自动切换的手柄改键（2026-12-05，1.10.0）

按用户要求仅改ModMenu，QoL各界面和新增动作的手柄操作以后逐项适配，不安装到游戏。修改前基线1d20a83，仅release/upload_steam.py有个人账号差异，保留不暂存。

OptionsControlsMenu无论是否有鼠标均使用原有DesktopPanel滚动列表。BindingEditor按当前玩家最近活动的Rewired控制器，在键鼠和对应Joystick之间自动切换；界面分类沿用游戏／地图／小游戏／随身／交互，切换保留各设备待应用修改，输入触发设备切换的当帧不继续触发列表动作。只登记活动编辑器，不在每帧扫描场景。键鼠仍使用原有分组及配置；手柄保留原版单独动作，不套用键鼠的禁用、合并、Esc默认值。

ControllerBindingStore使用同一个TE2_ModMenu.bindings.cfg中的独立“手柄绑定”节，键由玩家name/id、硬件GUID/硬件标识、上下文、原版category/layout/action/pole/slot组成，编码字符串避免配置分隔符；连接临时id不入持久化身份。相同玩家、相同硬件档案共享配置，与原版保存粒度一致；不同模型／玩家独立。枚举当前玩家实际JoystickMap，不按Xbox/PS/Switch白名单限制，也不新增原版缺失的硬件驱动或映射；Steam Input虚拟设备按游戏实际识别的档案保存。原版能提供映射的型号均可编辑，未知硬件无专用图标时显示原生物理输入名称。

手柄条目先选重新绑定／清空／取消；录入锁定该Joystick引用，先等待原按键和轴归中，只轮询其Rewired物理元素；按钮动作支持按钮和有方向的轴，整轴只录入轴并保留反转。录入期间屏蔽原生UI处理及BaseMenuBehaviour原始取消轮询，键鼠和其他手柄不能被录入；键鼠编辑也排除Unity的全部Joystick KeyCode。12秒无输入取消，断开安全退出，录入后等待输入松开并跨帧才解锁，避免确认／返回穿透。绑定标签直接按硬件GUID和实际element/range请求TextIconManager.GetIconData，不使用未知手柄的动作默认图标假定绑定；较长名称按实际内容重算行高。

运行时复用BindingRuntime临时映射、上下文切换和原版存取挂起／恢复机制，NativeMapFactory扩展JoystickMap并完整复制轴；原版GlobalSave不写入自定义临时映射。手柄连接／断开事件只增加修订，下次Tick刷新，不每帧重建。原始映射恢复及编辑器Originals都校验Joystick实例，临时id被另一种设备复用时不恢复旧硬件映射。默认从Rewired原生factory读取，factory缺失时保留现有原始元素；非法或不可用元素不破坏原始输入。

正式net35 Release构建0警告0错误；tests/TE2_ModMenu/Input增补ControllerChecks，当前195项分组／输入／运行时检查通过，包括原有123项。新增检查直接编译生产绑定数据／录入／运行时逻辑，使用可控Rewired替身验证档案隔离、重新初始化、上下文、备用槽位、原生默认／无效元素、临时映射的保存挂起／恢复、热插拔编号复用、按钮／轴录入及松开保护；Cecil核对实际DLL的原版入口、捕获补丁、物理图标调用、原版Confirm自动Hide后重新Show及键鼠设备过滤，补充原生弹窗被隐藏或池化复用时的录入清理。原版多个layout分别展示并保存，不混合改写。它们不代替Unity运行时或真实硬件测试，未启动游戏，未实测Xbox/PS/Switch设备或界面外观。

版本1.10.0，仅构建更新release/steam/TE2_ModMenu，保留SDK、声明及封面；README、测试说明和本交接同步。Update VDF保留真实ID3850261406，changenote按简短中文合并此前1.9.3未上传的边界／分辨率布局修复及本次手柄改键，不改其他VDF／模组版本或发行物。不安装、不启动／关闭游戏、不执行AutoLoad同步、上传或推送；源码和文档形成ModMenu1.10.0独立本地Git提交。


## ModMenu 手柄图标、分类导航及精简分组修复（2026-12-05，1.10.1）

用户实机截图反馈1.10.0的ABXY图标位于行左侧且右侧仍有字母，手柄切换游戏／地图等分类后上下导航失效，手柄选项仍显示原版细项而未按键鼠方式精简。本次基线1c49299，仅保留release/upload_steam.py个人差异，不纳入提交；沿用暂不安装到游戏的要求。

图标原来挂在覆盖整行的ControlMapInput文本区域左锚点，并用空格和原键名混排。ControllerBindingValue现在锚定该区域右边缘，有原生glyph的部分不再绘制键名，多个不同绑定分别摆放；仅未知输入或未绑定使用文字，变更绑定时清理旧图标，不用空格挤位置。

焦点问题来自Populate销毁原生旧行后，仅在DeviceTick检测到设备变化时重新选择；分类切换没有恢复焦点。现有Populate在清理前记录并释放选中行，每次重建后都通过BindingListNavigation重连可操作行的上下链接，恢复相同索引的新控件及原生ScrollToEntry；首尾保留原生控制方式／底部按钮出口。设备信息和帮助行不可操作，也不再成为导航落点。此流程同时覆盖键鼠和手柄列表，未增加每帧重建。

ControllerBindingRows从UI中抽出实际生产分组逻辑，手柄可见性复用BindingPolicy，主要／次要互动及快捷入口等复用BindingGroups.Canonical/Caption与排序；单独保留手柄关闭项和页导航的必要入口，不套用键鼠KeyCode、默认值或禁用映射。隐藏项目仍保留原生动作和配置参与冲突检查。一次分组改键覆盖对应的所有category/layout原生动作别名，同一动作在同一map/pole中的重复槽位清空；native/inherit保持各目标各自的原生默认值。档案、硬件、layout及键鼠／手柄隔离机制不变。

正式net35 Release构建0警告0错误；输入套件当前223项通过。新增最小组件树宿主直接执行生产glyph显示、上下导航和行分组逻辑，验证右锚点／清除重复键名、多图标与未知回退、游戏→地图→小游戏分类更换后的新焦点及首尾链接、合并动作／隐藏细项／分组改键与默认恢复；Cecil确认正式DLL的每次Populate调用导航恢复、实际编辑器使用上述被测分组及glyph实现。替身不代替Unity视觉／真实手柄测试，本轮未启动游戏、未声称用户截图问题已实机复测。

版本1.10.1，仅更新release/steam/TE2_ModMenu、SDK说明及本交接／测试说明；Update VDF保留3850261406，将本次修复并入原有未上传改动的简短中文changenote。不改QoL或其他模组、不安装／AutoLoad同步／上传／推送，保留个人上传脚本工作区差异；形成独立本地Git提交。

## ModMenu 1.11.0 / QoL 1.34.0：统一输入、提示及配置迁移（2026-12-05）

用户授权实现前述统一键鼠/手柄扩展、界面提示复用和自动配置迁移，并要求补齐SDK样例/开发说明。修改前基线430ddde（ModMenu1.10.1/QoL1.33.9）；已有release/upload_steam.py个人账号差异保持原状，不读内容、不纳入本次提交。继续不安装游戏、不启动/关闭游戏、不执行AutoLoad同步、不上传/推送。

ModMenu新增InputApi/InputActionOptions/InputActionEvent/InputActionState：一次声明对应独立键鼠及逐玩家/逐硬件手柄绑定，原生精简设置列表追加模组动作；支持带玩家回调、Down/Held/Up/连续轴轮询、上下文/启停/焦点/文本/对话框/录入过滤、进入页面及改绑时的按住抑制。GetUiTarget统一提供鼠标最上层命中或该手柄玩家的当前选中对象，业务仍须验证组件与所有权。多处读取按帧缓存，捕获/可用性在同一帧改变也使缓存失效；轴采用0.5/0.35阈值且保留连续正负值。控制器默认可引用原生动作名，按实际设备现有映射解析，省略则未绑定；不使用这版Rewired不存在的现代GamepadTemplate接口，不硬编码ABXY/厂商编号。旧KeyboardApi的声明/回调兼容并有手柄设置行，但GetBinding仍只读键鼠，直接轮询旧接口的业务需改用InputApi.Read。

PromptApi.Bind采用本地化模板中的[ACTION=id]与原生[IN=action]；Action/Native/SetText/GetBindingLabel/Refresh支持动态内容。扩展原生逐标记的KBM及Icon渲染方法，重用TextIconManager与T17Text图标插入、位置和清理，避免预先渲染模组图标导致混排编号错序；保留原生强制手柄图标、键鼠前后缀等行为，缺图标/未绑定回退文字。语言变化刷新绑定模板，设备引用变化也刷新提示（包含两种手柄间切换）；改键/启停刷新已登记的所有玩家提示，绕过原生全局刷新标志仅由第一个分屏输入模块消费的限制。仅枚举原生已登记提示，不逐帧扫描场景。

新增ConfigMigrations独立能力：ConfigMigrationPlan/Context支持版本链、Move/Remove/Transform/TryGet/Contains/Set；JSON通过configVersion/migrations声明move/remove，MenuApi.Load在Bind前迁移。结构版本独立于DLL及schemaVersion，完整步骤支持跨版升级；新键优先且包括显式默认值/false，未知/延迟绑定/未连接手柄记录保留。内存转换和声明类型/范围校验后，同目录固定临时文件原子替换，失败不推进版本、不写回默认值，不积累备份；高版本cfg拒绝降级覆盖，不允许迁移使已绑定业务对象失效。内部[_ModMenu]/ConfigVersion不可作业务设置声明。BepInEx后续保存会重建其注释，非原排版保真。C#复杂转换需自行校验范围/单位，单cfg一个计划；步骤仅做配置，不改存档/网络/安装文件。

绑定文件一次性移除旧游戏默认预设标记并归并制作/档案/日志、MiniGames、交互/Desk分类；不再因启动套用新默认而覆盖显式改键。QoL停止声明/绑定容量/制作页显示行数、调试/界面间距、调试/格子最大边长，JSON迁移精准清理这三项，其他设置与容量不变；删除已无调用的InputSettingMigration旧帮助类。用户要求的“配置身份稳定、普通更新不改用户设置、结构确需变化才迁移”已写入AGENTS.md。

QoL依赖提升至ModMenu1.11.0。地图Legend08与Legend08_PC、KeyTitle两分支使用同一翻译模板及原生/模组动作标记；名称/地标切换不再受hasMouse过滤。消耗品、追踪和暂停支持统一手柄动作，手柄追踪/使用核对所属选中InventoryItem；键鼠保留指针和点击释放语义。新增手柄动作默认未绑定，玩家自行选空闲输入；未把地图拖拽、提示文字命中、所有QoL界面焦点/滚动自动改成手柄操作，后续仍逐项适配。

SDK完整重写为当前接入说明，删除过时BetterKBM依赖和“只支持原生手柄动作”等描述；ExampleMod提供玩家回调、连续轴轮询、同一中英文提示模板、JSON升级及独立C#复杂转换示例。保留既有示例Gameplay/Rate、Display/ShowHints与ToggleHint身份；不在生命周期重启时重复注册动作。说明包含多玩家所有权、旧接口接入边界、冲突共用、设备默认、错误/降级处理及完整迁移链要求。

正式ModMenu/QoL和源码/发行SDK样例Release编译0警告0错误；输入254、真实BepInEx迁移/SDK及原生标记契约43、菜单声明/事务122、文本输入28、地图模板15，共462项相关离线检查通过。包含未知项保留、原子写入失败/转换失败/重复/跨版/降级、QoL三项清理、样例清理及现有设置优先；替身不等于Unity视觉或Xbox/PS/Switch真机验证。最终重建移除发行SDK编译产生的bin/obj，核对包内版本/依赖及源码SDK一致，无个人cfg/日志/迁移临时文件。

仅更新release/steam/TE2_ModMenu与TE2_Qol及其简短中文累计changelog，原有工坊ID不变；相关源码/测试/SDK/文档形成本地Git提交，个人上传脚本差异保留。

## ModMenu 1.12.0 / QoL 1.35.0：地图手柄操作与通用设置导航（2026-12-05）

用户要求先推进QoL地图手柄操作，并把移动合并/锁定左摇杆、改键弹窗乱码重叠、模组配置的手柄导航/调值、鼠标切手柄保留选中及首个输入放在ModMenu统一解决。基线8a20ec9，仅release/upload_steam.py个人差异，继续保留不读内容、不暂存。游戏目录只读；本轮不安装、启动/关闭游戏、AutoLoad同步、上传或推送。

ModMenu的ControllerMovement从该硬件原生角色移动工厂映射解析左右/上下轴及反转，不写死轴编号；角色移动和地图平移各合为“移动”只读行，使用原生图标或左摇杆文字。运行映射忽略这四个动作的旧覆盖、去除重复方向备用槽，只在需要时创建临时副本；原生档案/存档与其他设备改键不变。无工厂轴可解析时保留已有原生映射，不猜轴编号。改键冲突使用实际固定移动轴，不能把左摇杆偷偷重复分配给其他动作。

BindingDialogView使用SetNonLocalizedText并重算标记，避免把中文按钮作为翻译标签产生M:…Chinese或留下旧图标；确认/清空/取消按原生按钮总区域分列，修复Decline/Cancel原本共用位置的重叠，同时处理不同父节点的坐标转换。捕获、冲突与键鼠改键弹窗同样处理；共享弹窗关闭时恢复原生Rect、字体、本地化状态及导航，不污染后续弹窗。

通用MenuFocusMemory/Target/Pointer记录鼠标指向及手柄选中，提供不挡鼠标的整行高亮和左右Move处理。ModMenu配置组头上下直接选模组，A展开/折叠；启停按钮通过组头左右到达，不占纵向列表。展开后配置行有独立导航代理，数值/choices按步长调整草稿，开关左关右开、长按不反复翻转；A进入原生文本框或切换开关，鼠标滑条/加减/输入继续保留。输入框不会因手柄上下路过就自动进入文字编辑，仍按应用才保存、遵守只读和联机权限。

按键列表按动作身份及方向恢复设备切换后的行，缺失动作保留相邻位置。切换时先更新原生m_LastMouseHoveredObject/m_LastControllerSelected并UpdateActiveConfig，再让原生Process处理第一下方向/确认，不再吞整帧或回到顶部；原动作在新设备不存在或已固定时，该次确认不误开相邻无关条目的改键。捕获期间仍保持输入锁及松开保护。ModMenu页面初次进入也完成该焦点交接。此为设置界面的通用能力，业务模组使用settings声明即可获得，不需另写手柄设置页。

InputApi新增RegisterInputInheritance，原生动作可同时继承键鼠和手柄的当前配置；仅克隆激活请求的动作，保持同类别攻击等无关动作关闭，退出上下文/释放句柄恢复原始映射和启用状态。旧KeyboardApi同名接口仍只作用键鼠，避免本次顺带改变其他QoL界面的控制器行为。SDK开发说明与ExampleMod.AttachMapTagInputs提供可编译示例、启停释放句柄要求及原版动作接管边界；样例不会默认启用地图业务。

QoL地图Tag注册改用上述统一入口，复用现有游戏Tag改键，不新增第二套标记配置。MapCursor按设备使用自己的鼠标位置或本机地图RawImage中心的实际Canvas投影；中心命中/移除自己的标记、地块反算、楼层/边界和联机权限沿用既有路径。短按添加/取消、长按一秒清空，设备/页面/玩家切换取消旧手势；中心悬停可显示自己的标记名称。新增ToggleFocusedNpcName逻辑动作（默认键鼠/手柄均未绑定），统一InputApi.Read读取，手柄切换中心NPC、键鼠绑定后切换指针NPC；原鼠标中键、总显隐、地标开关、滚轮和拖动不变。共用提示模板增加当前NPC与长按清空说明。其他QoL界面的手柄焦点/滚动未扩展，未增加配置结构版本或重设已有键鼠设置。

正式ModMenu/QoL Release及源码/发行SDK样例编译0警告0错误。相关离线检查：Input275（执行真实焦点组件、动作匹配、原生左摇杆/反转/旧覆盖隔离、统一继承和恢复），控制器配置/弹窗35（不重叠布局、草稿步进、开关方向和原生契约），文本28，迁移/SDK43，菜单声明/事务122，地图提示/标记手势/原生入口31，共534项通过。仅以替身/几何及实际DLL入口验证，不等于Unity视觉或Xbox/PS/Switch真机验证；原版UI首帧导航、弹窗最终排版、地图中心标记/分屏仍需游戏实测。

版本ModMenu1.12.0、QoL1.35.0，QoL及示例依赖相应提高；只更新这两个Steam输出及简短中文累计changelog，保留工坊ID。最终重新stage去除发行SDK示例编译产生的bin/obj，核对DLL版本/依赖、源码SDK一致和无个人配置/日志/临时文件；形成本地Git提交，保留个人上传脚本工作区差异。

## 本机安装测试版本（2026-12-05）

用户明确授权将最新版ModMenu和QoL安装到游戏供手柄导航、改键弹窗和地图操作测试，暂不上传。已从当前release/steam包更新游戏BepInEx/plugins/TE2_ModMenu与TE2_Qol，共10个文件（包含对应声明、说明和ModMenu SDK）；逐文件确认与发行源一致，实际游戏DLL元数据为ModMenu1.12.0、QoL1.35.0，替换前分别为1.11.0、1.34.0。安装时未检测到游戏进程，未启动或关闭游戏；现有TE2_ModMenu.cfg、TE2_ModMenu.bindings.cfg、te2qol.cfg三个配置字节保持不变，未修改存档、加载器或其他模组。未执行Steam上传、AutoLoad同步或源码推送，changelog仍为待上传累计内容；实机测试结果等待用户反馈。此安装授权覆盖前一节暂不安装的约束，后续开发构建仍不默认安装。

## ModMenu 1.13.0 / QoL 1.36.0：弹窗返回恢复及地图默认手柄方案（2026-12-05）

用户在已安装1.12.0/1.35.0测试后反馈：改键选择弹窗返回后无光标、手柄失效；要求移除可见返回按钮，B直接返回。另指定地图十字键左右切图例、右摇杆上下按滚轮逻辑缩放、解除原生肩键缩放，LB/RB分别切NPC名称/地标；单个NPC动作改名“选定NPC名称显影”，默认鼠标中键/右摇杆按下。本次基线d7a298d，仅保留release/upload_steam.py个人账号差异，不读取/暂存。检测到游戏仍在运行，本轮不安装、不启动/关闭游戏、不上传/AutoLoad同步/推送；游戏已安装版本仍以上一节记录为准。

返回失效的实际路径：T17DialogBox.Cancel/Decline先Hide并恢复原选中对象，再调用我们的Close；原Close再次Hide，第二次SetSelectedGameobjectToPrepopup使用已清空的对象导致焦点和状态丢失。新增BindingDialogLifetime只对活动弹窗Hide一次，已关闭/排队弹窗仅ReleaseMe；选择弹窗只显示重新绑定和清空，显式轮询所属玩家UI_Cancel松开返回，短暂屏蔽同一次B传播到底层。记录发起行并在原生UI处理前恢复焦点/鼠标与手柄缓存，即使取消保护期间也先恢复高亮；普通B返回不等待其他摇杆回中，实际录入仍保留原捕获松开保护。排队Show完成后再默认选重新绑定，避免原生默认选中清空；检测弹窗外部隐藏、断连和超时，防止残留Open。Confirm开始录入前重新获取已由原生Hide释放的池对象，让管理器继续拥有新捕获会话。

ControllerDefaults提供gamepad:语义默认值（肩键、右摇杆按下/上/下、十字键左右），JSON和C#入口校验同一名称；按实际Rewired元素名称及Xbox/PS/Switch常见别名解析，不硬编码按钮编号。右摇杆上下沿用原生移动垂直轴反转约定，十字键兼容按钮或水平轴；无法识别的设备保留未绑定供改键，不猜其他厂商编号。原生地图CycleFilter2/1与ZoomIn/Out的inherit/native默认分别使用十字键左右、右摇杆上下，清除原生备用缩放槽，编辑器/运行/冲突和原生图标查询一致；缩放行即使原来是整轴扳机也允许按钮或单方向轴录入。显式j1自定义/解绑优先，键鼠和其他分类不变，配置结构版本不变；已有改键可在当前设备地图页点默认/应用采用方案。

QoL地图缩放把鼠标和手柄都送入MapZoomMath相同的缩放步长/上下限。摇杆有0.5/0.35阈值、入页回中保护、首次推动一步、0.3秒首次重复等待及0.14秒后续重复；无同帧累计、不按低帧率追补大跳，失焦/弹窗/停用地图重置。读取校准后的当前有效映射，不读取固定物理轴；接管手柄缩放后禁止原生持按路径重复缩放，键盘原生缩放、鼠标滚轮和拖动保留。

ToggleNpcNames默认gamepad:LeftShoulder，ToggleLandmarks默认gamepad:RightShoulder；ToggleFocusedNpcName保持原ID，只改显示名为用户要求的“选定NPC名称显影”，默认Mouse2/gamepad:RightStickPress。单个NPC逻辑只从InputApi读取，删除原始GetMouseButtonDown/Up(2)的第二份检测，鼠标仍按释放且未拖动切换目标，手柄按下操作地图中心目标；改绑/解绑后的旧中键不会继续额外触发。地图模板沿用动态动作标记，翻译和键名/原生图标一起更新。SDK说明补齐语义默认值、显式改键优先与弹窗返回行为，ExampleMod演示右摇杆按下语义默认值，依赖提升至1.13.0。

正式ModMenu/QoL和源码/发行SDK示例Release构建0警告0错误；输入324、控制器配置/弹窗40、迁移/SDK45、文本28、菜单声明/事务122、地图43，共602项相关离线检查通过。新增实际关闭适配器的Cancel/Decline单次Hide、排队释放、B抑制恢复；不同编号的Xbox/PS/Switch语义解析、原生上下方向、肩键备用槽清理、显式覆盖/解绑保留、扳机来源录入约束，以及校准轴/重复输入源；摇杆缩放回中/死区/重复/反向/步长和单一NPC输入路径。替身和IL/几何检查不代替Unity手柄实测，本次游戏仍为旧运行会话，未声称现场复测通过。

版本ModMenu1.13.0、QoL1.36.0，SDK/QoL依赖和两个累计简短中文changelog同步，仅更新两个release/steam包。最终重建去掉发行SDK编译产生的bin/obj，核对包版本、依赖、SDK源码一致及无个人配置/日志/临时文件；源码、测试和说明形成本地Git提交，个人上传脚本差异保留。


## QoL 1.36.1：地图底栏自适应与原版连续缩放（2026-12-05）

用户要求地图提示放不下时自适应缩字，右摇杆恢复原版连续缩放；本次不调整缩放速度或尺度，只说明加快连续缩放需改什么。基线4f60789，保留release/upload_steam.py个人差异，不读内容、不暂存；ModMenu保持1.13.0，依赖不变。仅构建发行包，未安装、启动/关闭游戏、AutoLoad同步、上传或推送。

新增MapLegendFit/MapLegendLayout，仅处理Legend08与Legend08_PC。原生CheckMarkup(string)完成后按已解析的键名、翻译和inline quad测量实际宽高，限制到提示栏矩形与屏幕/所属Canvas相机可视范围；能放下保留原字号，溢出选择最大可用字号，同时按比例调整quad size和ImageData.Size，保留图标宽高比。测量按内容/原生字号/区域缓存，原生每次重解析前恢复图标基准，避免连续缩小；复用图标状态，不逐帧分配整套记录。改键/设备/翻译变化和分辨率/父区域变化重新适配；共用提示栏切到其他菜单前、隐藏/清理时恢复原生样式与图标，不把地图字号带到其他页面。不新增配置或迁移。

删除MapZoomRepeat/MapZoomState。鼠标滚轮仍在地图命中范围内使用MapZoomMath及原“地图/鼠标缩放量”；MapControls.NativeButton只排除Mouse，手柄与键盘重新交回MainMap.Update的原生Held连续缩放及声音/上下限。未写m_mapZoomSpeed、m_MinMapZoom、m_MaxMapZoom或修改UV换算。原版每帧缩放变化为m_mapZoomSpeed乘UpdateManager.deltaTime（原有暂停地图补丁仍使用未缩放时间），要加快连续缩放应调m_mapZoomSpeed；源码初始2f可被场景/预制体覆盖，不能断言运行值，倍率增加不改变缩放范围。

QoL正式Release构建0警告0错误；Sources --input-prompts 39项、Resize --map-footer 19项，共58项相关离线检查通过，覆盖文本/图标同比例适配及恢复、长键名与高度约束、原生解析/共享页清理、鼠标步进与控制器原生连续路径。更新说明、测试入口、累计中文changelog及版本1.36.1；发行DLL实际BepInPlugin1.36.1、ModMenu依赖1.13.0，检查两个发行目录无bin/obj/个人cfg/log/tmp。未进行Unity手柄实测；游戏已安装版本仍以上述一次性安装记录为准。


## QoL 1.36.1 同功能修复：直接原生持按与位图字体测量（2026-12-05）

用户反馈右摇杆连续缩放仍有间隔跳动，底栏手柄偶尔能缩字、键鼠一直不缩；要求同一功能的修复不再递增版本并写入规则。本次基线f6860f1，保留release/upload_steam.py个人差异，不读取内容/暂存；QoL继续1.36.1，ModMenu保持1.13.0。AGENTS.md明确新增功能/独立改动才升级，同一功能测试反馈后的连续修复/调试/完善保留版本，仍累计changelog并单独本地提交。

只读核对实际游戏DLL及BepInEx日志，游戏当前仍是QoL1.36.0、ModMenu1.13.0；日志的MapControlPatches仍为旧入口，没有MapLegendPatches，确实未运行上一轮仅构建的1.36.1。旧DLL仍有MapZoomRepeat步进，能解释实测间隔跳动及没有新底栏适配。此次不安装、启动/关闭游戏、AutoLoad同步、上传或推送；不要误报为已加载新版本或手柄实测通过。

MapControls.NativeButton在当前输入为手柄时直接返回原版Rewired.Player.GetButton，不再额外经GetCurrentInputSources筛选；原生MainMap.Update仍负责deltaTime连续缩放/声音/边界，未修改速度或尺度。键鼠继续将滚轮步进和键盘持按分开处理。

底栏上一实现的另一个实际缺陷：测量候选字号只写TextGenerationSettings.fontSize，没有先写Text.fontSize；核对实际UnityEngine.dll的TextGenerator.ValidatedSettings后确认非动态字体忽略该覆盖并清零，UnityEngine.UI.Text.pixelsPerUnit反而依赖组件字号。MapLegendLayout.Fit改为先应用组件字号再取度量，GetGenerationSettings生成匹配的像素比例/字体设置，不再强写非动态字体不支持的字号覆盖；文字和quad仍同比例适配。缓存额外观察Font、原始pixelsPerUnit、richText；尺寸变化也先回到原生字号/图标基准，避免按已经缩小的字号误算。实际Unity字体/手柄画面仍待使用新包验证。

正式QoL Release构建0警告0错误；Sources --input-prompts 40项、Resize --map-footer 24项，共64项相关离线检查通过，新增模拟位图生成器忽略参数字号/依赖组件pixelsPerUnit的窄屏适配、宽屏恢复、长键鼠提示，以及控制器原生持按直接返回的路径检查。SDK/ModMenu未改，本次发行仍1.36.1，依赖1.13.0，文档/累计中文changelog更新。不引入新配置、迁移或速度倍率。


## 安装 ModMenu 1.13.0 / 修复后 QoL 1.36.1 供测试（2026-12-05）

用户明确要求安装最新版ModMenu与修复后的QoL1.36.1，再测试右摇杆连续缩放及键鼠/手柄底栏适配，暂不上传。已从当前release/steam的两个插件目录复制全部10个文件（含声明、QoL说明、ModMenu SDK）到游戏BepInEx/plugins各自目录；发行DLL事先逐字节确认与最新Release构建一致，安装后全部文件与发行源逐字节一致，Cecil核对实际游戏BepInPlugin为ModMenu1.13.0、QoL1.36.1，包含a757f18的同功能修复。未安装预览图、加载器或其他模组，未清理目录。

安装前未检测到TheEscapists2进程，未启动/关闭游戏。安装前后BepInEx/config下全部7个现有文件的路径及字节保持一致；未修改存档、个人配置或上传脚本。未执行Steam上传、AutoLoad同步、推送；累计changelog仍待上传。此次只核对安装与版本，不重复运行业务回归或声称手柄实测通过，实机效果等待用户反馈。后续普通构建仍不自动安装。


## QoL 1.36.1 同功能修复：主菜单空白的已销毁文本钩子回归（2026-12-05）

用户安装后启动游戏，截图主菜单内容空白。基线9fc99c2，只保留release/upload_steam.py个人差异，不读取或暂存；同功能修复保持QoL1.36.1、ModMenu1.13.0，不上传/推送。BepInEx日志证实加载新1.36.1并成功注册补丁；实际异常在TheEscapists2_Data/output_log.txt：NullReferenceException -> UnityEngine.Component.GetComponentFastPath -> MapLegendPatches.Before -> T17Text.CheckMarkup -> SetGamerForEventSystem -> RootMenu.Show -> FrontEndFlow.Update，每帧重复，导致菜单初始化中断。这是本轮新增底栏补丁引入的回归，与配置或手柄映射无关。

原生CheckMarkup(string)本来先执行Unity的this==null检查，允许已销毁组件的托管引用直接返回；Harmony prefix在原生检查之前执行。新增补丁漏掉同样检查，在非地图文本分支先GetComponent，访问了销毁的Unity对象；postfix在原生提前返回后也仍会执行。将MapLegendPatches拆为独立生产源文件，prefix及postfix均先使用Unity重载的==null检查，再读取标签/查组件；不跳过原生方法，保留地图适配和共享页面恢复逻辑。

正式Release构建0警告0错误；Sources --input-prompts 51项、Resize --map-footer 24项，共75项相关离线检查通过。新增Sources直接编译生产钩子，替换Unity对象生命期边界，执行托管null、非null引用但Unity对象已销毁、日志对应的前端标签原生提前返回、已销毁地图标签、有效主菜单正常执行、有效键鼠/手柄地图适配、共享标签恢复、prefix后销毁而postfix跳过等11项回归。未把替身验证写作Unity启动/地图实测通过。

检测到游戏进程仍在运行，已请求用户正常退出后安装修复包；未代为结束或启动游戏。文档和累计简短中文changelog同步更新，未改配置身份、速度或尺度。安装状态以后续记录为准。


## 安装主菜单修复后的 QoL 1.36.1（2026-12-05）

用户明确告知游戏已退出并要求安装修复后的QoL1.36.1，暂不上传。确认无TheEscapists2进程；从当前release/steam包安装QoL的DLL、声明、说明共3个文件，仅覆盖游戏BepInEx/plugins/TE2_Qol。安装前核对发行DLL与最新Release构建逐字节一致，Cecil确认MapLegendPatches.Before/After的首个方法调用均为UnityEngine.Object.op_Equality，包含3340899的已销毁文本保护；安装后3个文件逐字节与发行源一致，实际游戏BepInPlugin为1.36.1。ModMenu1.13.0未改动。

安装前后BepInEx/config全部7个现有文件路径/字节一致。未启动/关闭游戏、修改存档、上传、AutoLoad同步或推送；本轮只做安装与成品核对，不把安装成功写成启动或手柄实测通过，等用户重启游戏反馈。


## ModMenu 1.13.0：混合模式手柄 A 加入第二名玩家的调查（2026-12-05）

用户反馈已经选择键鼠+手柄，进入关卡按A仍加入第二名本地玩家，询问哪里改动。基线e070135；保持ModMenu1.13.0和QoL1.36.1，不上传/推送；release/upload_steam.py个人差异保留不读取/暂存。用户补充手柄在启动前已连接，按键开始界面用键鼠进入。当前游戏已经退出，BepInEx日志确认Player 1的HUD曾被创建，但不包含Rewired玩家/设备归属证据。

只读核对GlobalSave：按原版加密算法在内存中解密，仅读取Settings:ControlOption，值为0（KeyboardAndPad），没有写回存档或输出其他设置；读取XInput得当前仅slot0连接，不能据此断言没有虚拟设备。源码确认原版PCControlOptionItem.OnApply -> SetPCKeyboardMode控制归属，混合模式把一个手柄移给hasMouse玩家；GlobalStart.CheckForDropInPlayer -> Platform.CheckForAPress读取Start -> T17NetworkManager.RequestSplitscreenPlayer触发本地加入。不能仅凭现有日志确定是设备归属、错误类别映射还是其他输入来源。

git blame确认相关历史改动：1c49299（ModMenu1.10.0）在ControllerControlsPatches.UnifiedPanel统一ShowPCPanel到ShowDesktopPanel；手柄临时映射与类别缓存位于BindingRuntime。近期QoL地图缩放/底栏修复没有调用SetPCKeyboardMode、AddController或RequestSplitscreenPlayer；但尚未证明ModMenu映射缓存就是此次根因，也不应把“未直接修改加入方法”当作排除间接影响的证据。

新增只读InputOwnershipPatches，注册在KeyboardRuntime：模式切换prefix/postfix及Platform.CheckForAPress返回非null时记录[input ownership]，包含当前模式、primary/local的Rewired ID、各玩家手柄ID和硬件名、激活Start类别（标记临时/原生）以及Start实际输入源。不改设备所有权、配置、动作映射或原生加入返回值，不吞按键/禁止本地合作；不逐帧构造日志，捕获诊断自身异常避免打断原版。SDK说明和累计中文changelog同步；正式ModMenu Release构建0警告0错误。本轮是诊断，尚未确认/修复误加入的根因；需要下一次启动后复现并读取新日志。安装结果见后续记录。


本轮调查后在游戏无进程时更新了同版本ModMenu1.13.0诊断包，全部7个插件/声明/SDK文件逐字节核对发行源，发行DLL与最新Release一致，实际游戏DLL含InputOwnershipPatches且BepInPlugin仍1.13.0。安装前后全部7个配置文件路径与字节一致，QoL和存档未修改，未启动/关闭游戏、上传或推送。向用户说明此为只读诊断，不是已确认的误加入修复；需下一次复现读取[input ownership]日志，尚不能认定具体提交导致该症状。


## ModMenu 1.13.0：移除临时手柄归属诊断并重装（2026-12-05）

用户自行确认原版也会发生手柄A加入第二名本地玩家，取消针对此问题的模组修改，并要求去掉临时诊断、保持版本号、重装且暂不上传。上一轮复现调查仅只读：日志明确Rewired看到两个XInput逻辑设备，primary0占设备0，Start来自player1的设备1；Steam自身日志也登记两个控制器槽位，不能据此断言两只实体手柄或归因模组。未实现接管首次活动手柄、禁止加入或更改设备分配等方案，按用户指示停止调查。

本轮基线58e5d80，只有release/upload_steam.py个人差异，保留不读取/暂存。删除InputOwnershipPatches.cs及KeyboardRuntime注册，移除SDK临时排查段落和累计changelog中的诊断说明；ModMenu保持1.13.0，不改配置、输入映射、原生本地加入或QoL。正式Release构建0警告0错误；核对源码/发行SDK无诊断引用，发行DLL无InputOwnershipPatches和[input ownership]日志字串，版本1.13.0。仅移除可逆只读诊断，无需重复无关业务回归。

确认游戏无进程后，从发行包更新游戏BepInEx/plugins/TE2_ModMenu全部7个文件，逐文件与发行源一致，发行DLL与最新构建一致，实际安装BepInPlugin1.13.0且无诊断类型。安装前后BepInEx/config全部7个文件路径及字节一致；QoL未动，未启动/关闭游戏、删历史日志、修改存档、上传、AutoLoad同步或推送。历史日志可能仍含旧诊断记录，新构建不再产生此类日志；没有声称实机启动通过。

## ModMenu 1.14.0 / QoL 1.37.0：手柄背包操作与输入使用场景（2026-12-05）

用户在阅读原版实现后明确要求开始修改两个模组。基线74e3358；仅保留release/upload_steam.py个人差异，不读取/暂存。此次是新功能，按AGENTS.md升级ModMenu1.14.0、QoL1.37.0及QoL/SDK样例的最低依赖1.14.0；同一功能后续测试修复继续保持版本。未安装、启动/关闭游戏、AutoLoad同步、上传或推送；游戏仍是此前安装的ModMenu1.13.0、QoL1.36.1。

ModMenu：新增InputUseScope和actions.scopes声明（world/inventoryHud/inventoryPanel/menu/map），默认Any保持旧接入；contexts与scopes共同限制运行时输入。键鼠及手柄的两轮冲突扫描都按可能同时生效的场景判断，不依赖编辑界面瞬时焦点；原生角色定制UI_Save不再误报背包X冲突，两个背包动作仍冲突，SharedInputWith仍须业务处理优先级。新增InputApi.ReadRightStick，按当前所属且已连接手柄的硬件元素解析校准后的完整右摇杆轴、保留原生方向约定；无设备返回零。InputApi.FocusUi同步所属事件系统及设备切换焦点缓存，null强制清除请求/实际选中。HUD_CycleLeft/Right仅手柄游戏配置可见，继承/默认值为空，显式已保存改键保留；键鼠不新增对应条目。SDK样例/开发说明补充场景声明、轮询、右摇杆和焦点接口，不自动启动示例导航。

QoL：StorageNavigation在布局失效后按实际可见格子的共同坐标计算工作台与背包的边缘连接；6格下方使用下/上，扩容右侧使用右/左，匹配最近行列，排除右侧手持格、清除旧原生跨面板方向。隐藏/销毁还原导航；现有QolRuntimeCleanup销毁本程序集行为组件，停用时也恢复。保留本地格子上下左右且横向不跨行，容量/窗口变化后重建。

HudControllerBrowser在所属玩家输入/UI处理前执行，手柄HUD不再运行原生约两秒超时自动装备。未聚焦时左推最后有效物品，右/下推首个物品，上推最下有效行的第一个物品；聚焦后右摇杆按格子移动并跳过空位，左摇杆继续行走。锁定状态右摇杆让给原生目标切换，离开锁定/菜单后先回中再激活。确认调用原生装备流程并保持浏览；返回短按松开退出，长按按原生丢弃阈值丢弃选中物品，完成长按后松开不退出、不重复丢弃。独立改绑的UI_Drop仍支持长按，短按不退出；按住途中退出/丢掉最后物品时屏蔽该次B直到释放，避免继续丢弃手持物。确认和浏览消费UI提交及原生场景互动/使用/丢弃路径，避免A同时互动；键鼠原版HUD更新与数字快捷键路径保持。消费与追踪动作分别声明背包HUD和背包HUD/物品面板场景，动作ID/配置键/迁移版本均不改。

正式Release构建0警告0错误；Input344、迁移/SDK50、手柄设置UI40、QoL物品控制43、地图输入/提示51、工作台布局37、地图底栏24，共589项相关离线检查通过。物品控制检查包含纯手势/空间计算及实际DLL的原生入口/消费顺序核对，非Unity或真实手柄模拟。源SDK和发行SDK示例均编译通过，最终生产构建重新同步发行包并排除示例bin/obj。说明与累计中文changelog同步；不声称实机手柄、分屏或联机已验证。

## QoL 1.37.0 同功能完善：操作后退出、工作台右摇杆与确认智能存储（2026-12-05）

用户要求HUD右摇杆浏览后，A装备或长按B丢弃也退出；工作台右摇杆直接选择背包且仅在背包内移动，左摇杆仍可跨面板；A须继承鼠标左键的智能存放。基线cda2a30；保持ModMenu1.14.0/QoL1.37.0，不新增配置或迁移，不改个人release/upload_steam.py、不安装/上传/推送或启动关闭游戏。本轮仅修改QoL，复用现有ModMenu右摇杆及焦点API。

原因：原版T17Button.OnPointerClick和OnSubmit均最终进入Unity Button.onClick，但旧智能存储仅注册在ModMenu的鼠标指针过滤器，手柄提交绕过此入口。现将物品校验、普通/违禁品分流、实际隐藏区来源和RPC汇总到DeskLeftClick.Activate；鼠标过滤和新增的原生OnSubmit补丁共用它，成功或拒绝业务后消费本次提交，不再触发第二次原生onClick，不模拟鼠标。提交尊重原生所属事件系统、可交互性及开关/隐藏区权限，保留物品/任务归属和请求中保护；手柄存取后保留格子焦点，鼠标原有点击去焦点行为不变。关闭智能存储或非适用窗口沿用原版。

HUD确认原生装备后Exit，长按丢弃处理后Exit；退出清除焦点并要求摇杆回中再进入。确认新增直到松开帧结束的输入保护，丢弃/返回同样保留松开帧，阻止一次操作重复丢手持物或触发场景互动。工作台StorageNavigation在所属事件系统Process前读取右摇杆，使用同一四向入口/跳空格逻辑和背包实际每行6格，排除手持格、旧扩容隐藏槽及工作台；当前位置在背包则沿行列移动，其他位置则按方向进入。未改左摇杆原生导航及跨面板链接，暂停/弹窗/失焦/隐藏重置输入；不扫描场景或每帧重建布局。

正式Release构建0警告0错误；Resize --inventory-controller 58、--storage-layout 37，共95项相关纯计算/生产DLL入口检查通过；覆盖角落入口、边界、长短按、智能存储目的地与权限、共用激活入口/避免合成第二次点击、HUD退出及工作台导航调度。发行源码/说明已同步，版本号保持，未进行Unity/真实手柄/联机实测。

## ModMenu 1.14.0 / QoL 1.37.0 同功能完善：各页面背包导航、手持位与材料追踪（2026-12-05）

用户反馈制作材料格中键追踪失效，要求手柄默认随身入口由档案改制作，将制作/档案/日志及所有带背包的交互页面统一接入工作台导航，并允许右摇杆选手持位。基线cbcb023；保持两个版本及既有动作ID/配置结构，无迁移或覆盖个人改键；个人release/upload_steam.py仅保留未读未暂存。不安装、启动关闭游戏、同步AutoLoad、上传或推送。只读查看现有游戏日志确认材料提示组件有初始化，未声称日志足以证明实际鼠标命中。

追踪修复：TryResolve原先只识别ItemTooltipCard、CraftIngredientNames、InventoryItem，材料展开的ItemTooltipDetails背景/鼠标过渡桥成为顶层射线命中后没有对应分支，导致追踪落空。现在在顶层详情上读取其TrackingItem，并校验TrackingGamer；仍优先具体材料卡片，不穿透浮层、不影响中键按下/松开及拖动保护，也不改变制作/存取行为。

导航：StorageNavigation由DeskMenu提升为GameMenuBehaviour，Show/Hide和制作配方重填共同失效，QolLayoutRefresh覆盖所有游戏子页；只绑定InGameRootMenu下的页面，使用GameMenuInformation所属玩家/背包和当前活动页。6格非自定义工作台保留完整原生下方链接；扩容时制作以实际配方格、工作台以可见分区格、其他页面以物品格或可交互控件的空间边缘连接右侧背包，排除滚动条/浮层/背包自身及隐藏控件。隐藏、卸载恢复导航，配方筛选、页签、容量/分辨率更新后重建。右摇杆共用四向入口和按行列导航，不跨入左侧；左摇杆/十字键保留跨面板。仍只在失效时重建，不做每帧场景扫描。

手持位：纯导航数学增加独立Hand=-1与Outside=-2，避免把未聚焦误当手持。HUD各行最左有效物品向左进入原生独立手持格，向右回背包；面板第一行向上进入手持，向下回背包，空背包也可选手持。HUD选择/长按使用统一Slot入口，避免负下标；保留确认/长按丢弃后退出及松开保护。扩容面板的左摇杆第一行也连接手持位，6格保持原生左摇杆链接。

手柄默认入口：ModMenu ControllerMenuDefaults按该玩家/硬件的原生工厂随身按钮给Hotkey_CraftingMenu设默认，Open Ingame Menu及其档案别名默认解绑；已有个人制作或档案绑定/解绑保留，显式档案占用入口时不自动重复绑定制作。缺少原生制作映射的设备仅在临时地图补充真实制作action ID，编辑器、运行时和两轮冲突检查统一使用补充元素；原生图谱、键鼠默认、玩家/设备归属均不改，新增记录仍用既有手柄档案/页面/原生动作身份。SDK文档说明默认及保留规则。

Release构建0警告0错误；Input352、QoL物品控制67、布局刷新39、存储布局37，共495项相关离线检查通过；另verify-expanded-tracking.ps1四组原生接口/只读边界检查通过。覆盖制作入口显示/运行一致、缺失映射补充不改原图、个人设置/解绑保留和冲突参与；HUD/面板手持往返、空背包、首入角落、通用页面失效入口和顶层详情追踪分支。更新两份累计中文changelog、使用/SDK说明及测试入口，最终发行包与构建/说明一致且无个人配置或缓存。未进行Unity、真实手柄、分屏或联机实测。

## ModMenu 1.14.0 / QoL 1.37.0 同功能完善：界面术语、手持位与手柄tooltip（2026-12-06）

用户明确约定右侧背包面板（设置>6）、下侧背包面板（6格）、背包HUD（正常游戏）、随身界面（档案/制作/日志）、交互界面（NPC档案/送礼/口袋/商店/任务等全部子页）；集合术语表示统一修改全部页面。已写入AGENTS.md，工作台单独称工作台。基线96f1e8e；保持ModMenu1.14.0与QoL1.37.0，个人release/upload_steam.py仅保留未读未暂存，无安装/启动关闭游戏/AutoLoad同步/上传/推送。

修复两条手持位路径：右侧面板手持位的左摇杆向左按空间位置连接当前左页的可交互目标；下侧面板使用右摇杆从第一个普通格向左进手持、向右回普通格。右侧第一行向上进手持/向下返回、HUD左侧进手持的规则继续有效；原生6格的左摇杆路径不改。

ModMenu新增actions.controllerOnly及InputActionOptions.ControllerOnly，仅手柄配置显示和轮询，键鼠列表/冲突不加入、KeyboardApi.GetBinding返回未绑定；省略保持既有双设备行为。顶部面键语义gamepad:FaceNorth按硬件/名称解析Xbox Y、PS三角、Switch X，未知保留未绑定，不硬编码索引。SDK选中物品例子演示controllerOnly（默认未绑定，不预占业务键）。将CombatTargetting/Tag/ShowNamePlates明确为场景动作，修复它们在游戏和随身/交互页对物品追踪的误冲突；保留确认/返回/丢弃、两个同场景模组动作的真实冲突。QoL实际消费追踪/进入输入的按下、按住及松开，并拦截相关场景处理，避免绑定摇杆按下后同时锁定或标记，不只是取消提示。

QoL仅新增手柄EnterTooltip（名称“进入tooltip”，默认顶部面键，键鼠无条目），TrackItem和原生UI_Cancel沿用旧配置。TooltipControllerBrowser保留所属事件系统原物品栏焦点，独立黄色描边光标，不合成鼠标/提交事件；首次按进入键按从上到下、同行从左到右选第一个实际物品单元，制作配方先选原生材料。右摇杆按实际坐标选相邻单元、自动滚动显示；再按进入键展开已有详情组件的下一层，B逐层返回，追踪优先读当前高亮（叶层无子单元时追踪该层物品）。物品/材料卡片仍共用鼠标数据源，新增材料卡片同步配方/清空，保持中键追踪。

浏览期间固定根提示及子链，控制器静止鼠标不会自动展开其他单元；暂停底层背包导航、提交、隐藏区操作、HUD装备/丢弃。原生BaseMenu.Update的取消读取精确替换，另拦截Player.ProcessCloseContainer，防止B同时关闭容器；CraftingMenu.Update仅在消费期间取消原生长按制作计时，避免退出后继续制作。返回保护覆盖松开帧。切设备、弹窗、切页（即使仍共用同一背包对象）、来源物品变化和停用清理光标/固定/展开链；记录Rewired输入与游戏Player身份，旧Player延后销毁不能移除新场景的浏览器。不接管控制器归属或移动物品，不改配置结构/迁移版本。

验证：正式Release构建与SDK示例均0警告0错误；Input358、迁移/SDK51、背包原生入口/几何77、Tooltip34、存储布局37、布局刷新39，共596项相关检查通过，另verify-detailed-ui.ps1通过。新增tests/TE2_Qol/Tooltip直接编译生产浏览控制器，以引擎边界替身执行进入/空间移动/逐层返回/叶层追踪、取消松开消费、设备/弹窗/物品替换/页签/场景切换/其他玩家隔离及停止清理，不是Unity实机。原生入口检查确认取消读取数量、每个世界输入补丁只有一个目标及制作/关闭容器保护。文档、测试入口和两份累计中文changelog同步，发行包与构建及说明一致，无个人配置/日志/构建缓存。未声明Unity视觉、真实手柄、分屏或联机实测通过。

## QoL 1.37.0 同功能修复：HUD输入上下文、配方入口与选中即预览（2026-12-06）

用户反馈HUD按Y进入tooltip还会打开制作、制作配方不能进入、选中效果不明显，且希望选中单元即预览子tooltip、Y继续进入。最终明确tooltip只使用右摇杆，左摇杆保持正常移动；按此最终要求实现。基线3f1b5cf，ModMenu保持1.14.0、QoL保持1.37.0。仅保留个人release/upload_steam.py差异，不读取或暂存；不安装/启动关闭游戏/AutoLoad同步/上传/推送。本轮业务改动均在QoL，复用现有ModMenu接口，不添加左摇杆接口或配置。

HUD穿透原因：旧TooltipControllerPatches仅保护战斗锁定/标记/名称/关闭容器，未保护原版ProcessShowSelfMenu的制作快捷键松开路径。新增HudInputIsolationPatches统一以HudControllerBrowser.BlocksWorld（包括tooltip及释放保护）隔离12个原生布尔输入入口，覆盖随身/制作、地图、暂停、攻击、拾取、过渡、停止互动、锁定、标记、名称及关闭容器；已有使用/丢弃/格挡/互动保护继续复用。吞掉随身请求时清除m_bInventoryRequested，档案快捷键postfix也检查同一上下文，避免跳过原版后仍开页或退出HUD后延迟打开。EnterTooltip明确共享Hotkey_CraftingMenu，实际优先消费而非允许两个行为同时触发。键鼠操作及未聚焦时原生入口保持。

配方入口原因：原版配方格SetTypeDefForItem/LinkedItemDataID不会绑定实际Item，GetItemDataForItem仅返回实际Item的数据，旧浏览器据此误判为空。ItemTargetData.Resolve先读实际物品，再以有可见内容图标的LinkedItemDataID查ItemManager；空格即使残留ID也不解析，避免旧数据。tooltip、追踪和浏览器共用这一读取；保持未发现配方的材料保密检查。

选择与进入分离：Level.Preview在高亮时立即打开并固定该单元的子提示，Y只把光标推进已有预览并选下一层第一格；父层返回时关闭更深展开、恢复父层高亮及它的子预览，退出到物品栏才关闭整个展开链。制作材料预览按所属原生材料格/物品缓存复用，避免每帧释放和重取提示池。保留B按下/松开消费、追踪当前高亮、滚动显示、物品/页签/设备变化清理及多人归属保护。

样式：移除Outline，NativeRecipeSlotStyle从原版配方按钮读取highlightedSprite及ColorTint，物品/材料格高亮统一用该背景皮肤和颜色，离开后还原自身背景；不调用原版onClick或转移/制作。tooltip仍只读右摇杆；OwnerFixedUpdate精确替换四处轴读取，仅在tooltip导航期间屏蔽CombatTarget轴，人物Move轴原样返回，保留左摇杆正常移动及完整原生fixed update。

Release构建0警告0错误；Tooltip57项直接执行生产浏览器/输入隔离/数据解析（含选中即预览、右摇杆、左摇杆原移动、配方纯数据格与空格残留ID、父层预览、12个HUD输入入口和吞掉待打开请求），物品入口/原生几何77、存储布局37、布局刷新39、Input358，共568项相关离线检查通过，另verify-detailed-ui.ps1通过。原生元数据核对全部隔离入口签名、四处轴读取及原版高亮资产入口；使用说明、测试说明和累计中文changelog同步，发行DLL/说明与最新输出一致，无个人配置/日志或测试缓存。不把引擎边界替身、图形属性读取检查当成Unity视觉或真实手柄实测。

## 2026-12-06：物品提示与手柄存储/菜单快捷键修复
- ModMenu 1.14.0 / QoL 1.37.0 保持版本：物品/制作配方/子tooltip追加追踪提示（两设备）与Tooltip提示（仅手柄），保留原有提示，使用统一动态绑定图标。
- StorageTransferFocus在确认提交前记录实际物品实例，等待权威入库与UI刷新；存空背包后转到工作台该物品，必要时转隐藏分区；原版/智能存放共用，不重复发起请求，离页/设备变化/弹窗/后续主动导航取消恢复。
- 原因：原版ProcessInteractions早于菜单处理，隐藏TertiaryInteraction的继承Y会吞输入；ModMenu解除该默认映射（保留显式改键），QoL让游戏页原生菜单快捷键完整周期优先于场景互动。键鼠不变，tooltip仍只用右摇杆，左摇杆保持移动。
- 本轮仅构建发布目录与本地提交，未安装、未上传、未实机验证。

## 2026-12-06：QoL 1.37.0 手持位入口、物品提示与HUD快捷使用反馈修复
- 基线4ab994d，保持版本；ModMenu无源码改动。用户重申快捷使用只限游戏背包HUD，其他面板不新增此功能。个人release/upload_steam.py保留未读未暂存；不安装、不启动游戏、不上传/推送。
- StorageNavigation原本从右侧跨面板候选中按名称排除手持位，现在以实际手持格身份参与最近行选择（等距优先手持），仅手持格可用时也有入口；反向仍接最近左页，手持向下的候选排除自身。档案/制作/日志及共用页面统一生效，6格下侧原生路径不变。
- 新提示行原本使用左上pivot，但原生内嵌图标以文字中心为锚，导致半行偏移；同时Text.preferredHeight测量原始[IN=...]模板虚增高度。ItemPromptLayout统一读取T17已解析字符串测量，新增文字保留中心pivot并按上左行定位，装饰图标不参与射线。原有提示文字及绑定不变。
- HUD独立使用键原先也受0.2秒鼠标短击限制，改为按下使用一次并保护到松开；共享丢弃键保留原有短按使用/长按丢弃。原生HUD Update/UI Process之前先推进手势，并拦截该手势的原生OnItemClicked装备分支，防止抢走使用目标；不改物品可用性/归属/按键配置，不增加面板快捷使用。
- 相关验证使用生产HUD手势/使用器、提示测量与引擎边界替身，以及真实DLL导航/原生入口检查；未作Unity视觉或真实手柄实测。

## 2026-12-06：同版本手持位导航/刷新高亮、Tag穿透与快捷使用临时诊断
- 基线0d98a3e，ModMenu 1.14.0 / QoL 1.37.0不变；个人release/upload_steam.py未读未暂存，不安装/启动游戏/上传/推送。用户明确允许消耗品测试临时日志，测完再要求删除；本轮不把日志加入或替身测试当成实机快捷使用修复。
- InventoryPaging.Apply立即设置普通第一行向上到手持的链接，StorageNavigation.Advance先重建dirty链接再处理输入，避免刷新重置后依赖LateUpdate一帧空档。PagingPatches为原生与扩容Populate统一捕获/还原左侧有效焦点；InventoryRefreshFocus对未实际选中的手持按钮调用原生Selectable.InstantClearState清理残留视觉，不合成OnDeselect，不改键鼠悬停或真正手持高亮。
- 原因已证实：MultiTagInput直接轮询Tag，未走已有Player.ProcessTagTile隔离。新增ModMenu InputApi.IsScope复用ActionScopes.Current，SDK文档与ExampleMod.ReadWorldTag说明原生轮询自行守门；QoL GameplayInputContext同时检查world场景、HUD/tooltip释放保护、物品使用及菜单输入，多标记World分支统一接入，地图分支保留。
- 临时诊断集中HudUseTrace（加载build=hand-focus-scope；前缀[HUD use diag]）：物理键/按钮Down即使统一输入被屏蔽也可记录，比较设备/绑定/场景/目标与Down/Held/Up；HudItemActions记录拒绝阶段，HudItemUse记录逐项资格、native CanUse及Use调用结果。帧去重，中立不刷日志，Shutdown清理缓存。快捷使用行为范围与上一轮保持，仅加证据，不猜测游戏实机阻断原因；未来删诊断时同时移除这些调用/初始化和相应诊断测试。
- 验证：Release和SDK示例构建0警告0错误；Input365、Tooltip/焦点/诊断185、导航及真实原生接口99、迁移/SDK51，共700项相关离线检查通过，另verify-detailed-ui通过。发行输出与源码构建/说明一致；未进行Unity/真实手柄/快捷使用实机确认。

## 2026-12-06：测试默认安装授权与本次安装
- 用户明确长期约定“测试时每次都安装到游戏，但是不上传”，已写入AGENTS.md，覆盖此前逐次测试不安装的默认；后续测试完成构建/相关验证后，单独安装本轮游戏模组及必要运行依赖，无需重复确认。构建命令及上传脚本本身仍不隐式写游戏，不擅自启动/关闭游戏，游戏运行时等待退出再安装。没有上传/推送授权。
- 本次安装07a3f7b对应ModMenu 1.14.0与QoL 1.37.0至游戏BepInEx/plugins各自目录，包含临时[HUD use diag]日志。安装前未检测到游戏进程；按发行包逐文件覆盖ModMenu 7份、QoL 3份，安装后全部字节比较一致，两个DLL亦与最新Release构建一致。未更改个人配置、日志、存档、无关模组或AutoLoad托管记录，未上传、未推送、未运行游戏。测试仍需用户实际进入游戏操作。

## 2026-12-06：QoL 1.37.0 手持位刷新高亮的根因修复
- 用户反馈其他基本正常，仅从左侧移动物品到手持后仍出现错误高亮。基线337b831，保持版本与已有按键/导航/临时消耗品诊断，不读取/暂存个人release/upload_steam.py；按长期约定本轮验证后安装，不上传/推送，不启动或关闭游戏。
- 从游戏真实UnityEngine.UI.Selectable反编译确认：InstantClearState只清除指针/选中标志及即时显示，未写m_CurrentSelectionState；navigation等属性刷新经InternalEvaluateAndTransitionToSelectionState再次读取该缓存，所以旧Highlighted会重现。上轮仅验证即时画面的替身不完整，现按真实UI行为补齐其缓存与属性刷新模型，先复现旧生产代码失败。
- InventoryRefreshFocus在未实际选中手持位时，Clear后继续调用原生UpdateSelectionState(null)和InternalEvaluateAndTransitionToSelectionState(true)，同步内部状态及显示，包含禁用/重新启用路径；实际手持焦点和键鼠继续保留。不添加持续强制刷新、不合成OnDeselect/点击、不改变物品和其他已正常的操作。
- 验证与安装：Release构建0警告0错误；旧代码在新增“清除后刷新属性”用例上失败，修复后188项状态/焦点检查及102项实际DLL/原生UI检查通过。游戏进程未运行；仅QoL DLL和说明有差异并已安装，ModMenu无文件更新。安装后逐文件核对ModMenu 7份、QoL 3份与发行目录一致，两个DLL与Release构建一致；临时消耗品日志保留，不上传/推送，未作Unity实机验证。

## 2026-12-06：同版本手柄物品默认键位、3秒录入与组合键可行性
- 基线248b7c7，ModMenu 1.14.0 / QoL 1.37.0不变；仅改已授权的默认值与手柄录入时限，组合键只分析，不实现。继续保留临时消耗品诊断；个人release/upload_steam.py不读不暂存。验证后自动安装测试版，不上传/推送、不启动或结束游戏。
- 新语义gamepad:LeftStickPress与FaceWest按Rewired元素名称解析；QoL TrackItem默认左摇杆按下，UseBackpackConsumable默认物理左侧面键（Xbox X/PS方块/Switch Y）。现有动作身份/键鼠默认/配置版本不变，显式个人改键和解绑保留。未知设备元素不猜编号。SDK说明与示例注释同步。
- ControllerBindingEditor录入最长3秒，自初次BeginCapture固定截止；Conflict不再延长截止时间，更新正文文案，沿用关闭/焦点恢复及松开保护。键鼠录入时限未变。
- 组合键现状：Keyboard KeyBinding已有主键+ModifierKeyFlags的保存、录入、轮询和原生ElementAssignment映射；支持Ctrl/Shift/Alt/Command等多修饰键。Capture(Mouse*)刻意清除修饰键，普通双键未支持。手柄j1格式仅单元素/轴，ControllerInputCapture取首个输入，Assignment与图标也是单元素；扩展可行但需保存兼容、录入、冲突、图标、多动作优先级及原版动作转发共同改造。后续应保留旧单键格式，只给新组合扩展表示；当前没有实现或承诺已有手柄组合功能。
- 验证/安装：Release及SDK示例构建0警告0错误；Input390、迁移/声明/SDK53共443项相关离线检查通过，含三品牌物理位置、声明默认值加载、显式改键/解绑保留、恢复默认、固定3秒截止与既有键盘修饰组合。游戏未运行；已安装ModMenu差异3份、QoL差异2份，全部7/3份随包文件字节核对一致，DLL及声明与构建/源码一致；个人配置未改，不上传/推送，未做手柄实机验证。

## 2026-12-06：ModMenu/QoL 精简更新说明并准备Steam更新
- 用户明确授权精简VDF changenote、提交Git并将当前两个模组更新Steam，覆盖此前本轮不上传限制；范围为ModMenu 1.14.0（3850261406）与QoL 1.37.0（3850262117），使用现有Update VDF，仅更新内容和changenote，保留其他条目设置。不推送Git远端、不改其他模组。
- 两份中文说明按功能归并压缩，保留累计未上传改动要点；未变更版本、DLL或玩法。发行DLL/声明与最新构建/源码逐字节一致，BepInPlugin版本核对正确，包内无个人配置/日志/构建缓存。QoL临时消耗品诊断仍在，用户未要求删除。
- upload_steam.py双模组dry-run已确认选中两份Update及正确ID；个人上传账号设置未读取/暂存。先提交精简后的VDF，再执行一次SteamCMD批量更新，实际结果另行记录。

## 2026-12-06：ModMenu 1.14.0 / QoL 1.37.0 Steam更新成功
- 精简后的VDF及准备记录已提交2847a82。按用户当次授权运行upload_steam.py，选择2上传，仅选ModMenu与QoL；一次SteamCMD使用缓存登录，按两份现有Update VDF顺序执行更新，两项均返回“Committing update...Success.”，进程退出码0。条目ID保持3850261406与3850262117，未改其他条目或可见性，未推送Git远端。
- 本次实际上传的是已安装且核对一致的ModMenu 1.14.0与QoL 1.37.0内容，QoL临时消耗品诊断日志仍保留。现有changenote保留本次已发布摘要；下一轮仅从这次成功发布后重新累计，不混入已发布历史。SteamCMD成功不等于网页最终排版、公开可见性或订阅启动链已验证。

## 2026-12-06：QoL 1.37.0 本地同屏容量、布局与导航同步修复
- 基线e810053。用户授权修复、保持版本并安装测试，不上传/推送。仅改QoL；ModMenu仍为1.14.0，QoL仍为1.37.0，临时消耗品诊断保留。个人release/upload_steam.py不读取/暂存。
- 原版HUDMenuFlow/InGameMenuFlow.CheckMenuInstances复制第一屏的现有界面，导致后加入玩家把已扩容的格子和布局记录为原版。新钩子只在新增本地相机、需要复制界面时，将源背包/工作台恢复为原生结构并移除隐藏扩展格、动态隐藏工作台页；两条原生流程分别用finalizer在绑定完成后重新应用所有容器及界面。移除动态页只清理对应引用，不调用SetMenuBodies关闭无关随身页面。
- 背包6格改为明确的目标容量，不再恢复每个容器首次记录的尺寸。StorageNavigation在OnEnable和Mark中重新登记复制组件与所属菜单；全量界面刷新先恢复旧跨面板连接，刷新所有已初始化的活动/隐藏背包面板、HUD与工作台后，再依据当前几何重建导航并请求布局适配。手柄选中格因缩容隐藏时，焦点回到同一玩家仍可见的对应/最后一个格；原有左侧选中与手持位视觉修复保留。
- 加入Resize/SplitScreen引擎边界宿主，直接编译生产快照、容器、刷新和复制钩子，检查扩容后加入、2至4玩家6/12/18往返、隐藏界面、初始容器已为12时恢复6、非场景资源排除及刷新顺序。此宿主的布局/导航外部边界为替身；真实生产导航与两条原生钩子的元数据由Resize --inventory-controller核对，不等于Unity实机验证。
- 验证：QoL Release及相关测试构建均0警告0错误；同屏221、手柄导航110、布局37、界面刷新39、tooltip/焦点190，共597项相关离线检查通过。说明文档和Update VDF同步，changenote从最近成功上传基线重新累计本次修复，不夹带已发布历史。
- 安装：最初检测到游戏运行，已请求退出；安装前再次检查确认无游戏进程，再从release/steam/TE2_Qol安装DLL、声明与README共3份运行文件，逐字节核对并确认DLL与Release构建一致。未改个人配置/日志/存档，不启动/关闭游戏，不上传/推送；待用户实机测试两屏容量往返与各界面导航。

## 2026-12-06：分支上的本地同屏上下布局与右侧手持位
- 用户明确要求先保存当前代码，再在新分支实现，成功测试后由用户另行授权合并。开始时功能源码均已提交95c4407，main保留该提交；唯一脏文件为本机账号配置release/upload_steam.py，未读取/暂存。从95c4407创建并切换codex/local-splitscreen-layout，没有创建新工作树、不合并主分支、不上传/推送。QoL仍1.37.0，ModMenu仍1.14.0，临时消耗品日志保留。
- PlayerViewport按实际PlayerBindingID取得相机pixelRect，并用目标Canvas的UI相机转换到相应RectTransform坐标。面板和物品/制作材料/多级tooltip共用该玩家视口；安全区取交集，超大tooltip同比例适配且恢复较大视口时能还原。相机分屏矩形变化可独立于Screen分辨率触发布局失效。
- 仅本地分屏且背包大于6格时使用上下布局，主面板与背包同宽，横向按主面板/小地图两种实际宽度做2:1:2，纵向用原版主面板底部与背包顶部的实际间隔组成整体居中，随行数重新计算，空间不足时同比例缩小。单人扩容及6格原版布局保留。NativeInventoryPanels为工作台、档案/制作/日志及全部NPC交互页共用入口；上下模式不再将工作台分区强行对齐到背包底边。
- 手持位按用户新图放在背包右上侧，小地图下方。左摇杆主面板底边向下连接背包首行，手持位上接主面板、左接距离最近的可选背包格；右摇杆只在背包/手持位内移动，普通格向右可进入手持位，手持位向左按实际几何距离返回物品，不从上方进入手持位。横/纵导航取实际布局，未新增按键配置。
- RelativeUiPlacement记录本模组位移与缩放，能识别原版相机/分辨率重排写入的新基准，重复刷新不叠加偏移；关闭背包界面、恢复6格、停用或复制源恢复时还原原生主面板和小地图。已核对原版hud资源，RoutineAndTimeTrackerHUD在Map上，父Player_01_MiniMap为356×428.9159原生UI单位，含地图与警戒星级，两者一起横移且保留顶部；缓存仅在cache/assets/hud，不入Git。
- 验证：QoL Release及3个相关测试项目构建0警告0错误；新上下布局/导航/原生接线276、直接编译生产快照/容器/视口/相对放置的引擎边界检查283、手柄导航110、原布局37、刷新39、tooltip190，共935项离线检查通过。引擎替身只模拟本轮平移/缩放，不等于Unity渲染或真实手柄同屏实测；README与Update VDF累计更新。
- 安装：检查无游戏进程后，从release/steam/TE2_Qol安装DLL、声明和README三份运行文件，逐字节核对一致，DLL与正式Release一致。未改配置/日志/存档，未启动/关闭游戏，未上传或合并；待用户测试分屏12/18行数切换、所有随身/交互/工作台页面、右上手持位双摇杆导航、tooltip不越界及关闭后小地图恢复。

## 2026-12-06：同屏分支修复超扫描渲染尺寸导致的越界
- 基线71bcc72，继续codex/local-splitscreen-layout；main仍95c4407，QoL仍1.37.0，不合并/上传/推送。用户反馈左屏地图跨中线、右屏地图消失、主面板顶端出屏。个人release/upload_steam.py未读取/暂存；临时消耗品诊断保留。
- 确认直接原因：原版OverscanCamera.Build按Screen尺寸的1.2倍创建targetTexture，CompositePlayerCameras再合成/裁切到显示器；旧PlayerViewport读取Camera.pixelRect，1920×1080时误用2304×1296渲染坐标，半屏宽度和右屏起点变成1152而非960，高度也错误放大。不能通过硬编码除1.2修补。改为CameraManager.GetCameraViewportRects提供的最终归一化显示布局，按GetUsedBindingID匹配玩家后乘实际Screen宽高；初始化回退仅用camera.rect，完全不把render-target pixelRect当显示边界。已读取并核对原版OverscanCamera/CompositePlayerCameras代码与原生DLL元数据。
- 同时统一分屏布局的公共坐标为最终屏幕像素：主面板和小地图各自使用有效rootCanvas相机投影，RelativeUiPlacement.PixelBoundsOf/PlacePixels独立测量与逆投影；背包矩形再换回自身Canvas。解决不同Canvas世界坐标不能直接比较/平移的问题。大小与最终投影矩形共同验证，地图原始顶部若越界则移入视口，并为右侧手持位留空间；未初始化矩形延后布局。tooltip跨Canvas的锚点和缩放也走屏幕投影。
- 补充1920×1080显示/2304×1296渲染目标、非连续绑定与活动顺序变化、三人非对称视口、真实分辨率变化，以及菜单/HUD独立或共享UI相机、不同世界原点/投影比例的引擎边界场景。旧替身只有覆盖层的同一坐标系，未覆盖原版超扫描，是此前检查漏掉这次错误的原因。现有新检查会验证最终投影后的各屏主面板、小地图和背包范围，而非只检查布局公式返回值。
- 验证：QoL Release与相关项目0警告0错误；布局/原生元数据286、生产快照/视口/相对放置的边界宿主520、手柄导航110、原布局37、刷新39、tooltip190，共1182项离线检查通过。仍未启动Unity，不宣称实机通过。README/测试说明和Update VDF累计更新。
- 新增临时[split layout]日志，仅在已有Reflow实际重建时记录绑定、最终显示视口、主面板及地图的投影矩形，供这轮实机核对，不逐帧输出。确认实测后可按用户要求一起清理。
- 安装：用户回复已退出；再次确认无游戏进程后，从release/steam/TE2_Qol安装DLL、声明、README三份运行文件，逐字节核对并确认DLL与Release一致。未改个人配置/日志/存档，未启动/结束游戏，不合并、不上传。

## 2026-12-06：修复手柄加入后选人界面不弹出的事件时序错误
- 基线107be6f，继续codex/local-splitscreen-layout，main仍95c4407；QoL仍1.37.0，ModMenu仍1.14.0，不合并/上传/推送。个人release/upload_steam.py未读取/暂存，现有HUD使用与split layout诊断保留。
- 在TheEscapists2_Data/output_log.txt发现两次相同堆栈：InventoryItem.ResetTooltip访问已销毁Behaviour的isActiveAndEnabled，来自CameraManager.SetTarget → InGameMenuFlow.SelectPlayerForGamer → OnGamerCreated → Gamer.InsertGamer，异常继续传播到RPC_InsertGamer。BepInEx日志没有完整记录这段Unity异常；退出时的Rewired未初始化消息不是本次加入中断的原因。
- 原因是克隆准备在CameraManager.OnTargetsUpdated的分发过程中立即销毁扩展格/生成页。原版InventoryItem.Start向该事件订阅ResetTooltip，OnDestroy虽会退订，但当前已捕获的多播调用列表仍包含旧回调，随后调用已销毁组件导致后续选人逻辑中断。
- 新InventoryUiLifetime.Retire先标记、隐藏并脱离复制层级，再用Unity的帧末Destroy释放。HUD/背包快照裁剪、工作台克隆格、动态隐藏页及背包生成壳共用该路径；不拦截/吞掉原版SetTarget或加入RPC。LiveCapacity.SceneObjects排除已标记根及后代，防止同帧刷新重新处理正在退役的界面；原生OnDestroy仍负责最终退订。
- JoinDispatchChecks直接执行生产克隆准备及退役逻辑：用立即销毁先复现“已退订但当前通知仍调用”的中断，再检查HUD和面板均可继续执行后续选人回调、复制前层级已干净、回调对象暂时存活但不可见、帧末销毁后下一次事件不再调用，以及隐藏页后代与同帧刷新排除。原生DLL元数据核对Start/OnDestroy/ResetTooltip约定；不启动Unity，不宣称真实选人已验证。
- 验证：Release及相关测试构建0警告0错误；分屏/事件时序536、手柄导航与原生约定114、布局286、原布局37、刷新39、tooltip190，共1202项相关离线检查通过。README、测试说明与Update VDF累计更新。
- 安装：确认无游戏进程后，已安装QoL的DLL、声明、README共3份运行文件并逐字节核对，DLL与Release构建一致。未改配置/日志/存档，未启动/结束游戏。下轮先实测关卡内按A加入与原版选人弹出，再继续验证分屏布局。

## 2026-12-06：分屏首次物品提示排版与手持位首行对齐
- 基线e89301e，继续codex/local-splitscreen-layout；main仍95c4407，QoL仍1.37.0，ModMenu仍1.14.0。用户反馈首次打开NPC口袋等界面时提示内卡片过小、名称竖排，移动焦点后恢复，并要求手持位与背包第一行对齐。个人release/upload_steam.py未读取/暂存；现有HUD使用及split layout诊断保留。
- 原版InventoryItem.DisplayToolTip先在菜单层级建立tooltip，QoL此前在原父层测量制作卡片，最后才移入SafeZone浮层；首次与复用时可能采用不同的继承缩放基准。BindCore现在先移入最终浮层并重新应用原生分屏缩放，再读取卡片尺寸。首次记录原生矩形及刷新原生几何前强制完成Canvas/Layout布局。
- TooltipLayoutGate为每次显示/更换所属格或物品安排一次LateUpdate自动校正，复用既有RefreshGeometry保留详情链与滚动位置；校正先恢复原生矩形再重测，不把自定义扩展内容记为原版尺寸。同一绑定内部重入不会无限重建，回收时清理待办，稳定显示无逐帧重排。不依赖移动焦点触发重算；真实Unity首帧渲染仍待用户实测。
- 仅分屏扩容上下布局中，手持位上沿改为背包Viewport首行上沿，格子尺寸一致；两种摇杆继续复用实际几何距离导航，手持位向左优先返回首行最右格。极端狭窄/地图过高时，保持手持位首行位置并单独等比适配地图到其上方，横向继续按最终主面板/地图宽度分配2:1:2。普通可容纳的地图保留原顶部；单人/6格布局不变。
- 验证：Release及相关测试构建0警告0错误；布局/首次显示接线361、生产分屏/事件/视口/首次显示生命周期582、手柄导航114、原布局37、刷新39、tooltip190，共1323项离线检查通过。新增父层缩放差异反例、无需焦点事件的单次校正/回收/玩家隔离，以及各屏实际投影后的手持位首行对齐与最近格导航检查。均不等于Unity排版或真实手柄实测。说明与Update VDF累计更新。
- 安装：再次确认无游戏进程后，从release/steam/TE2_Qol安装DLL、声明、README共3份运行文件，逐字节核对一致且DLL与Release构建一致。未改配置/日志/存档，未启动/结束游戏；不合并、不上传、不推送。请用户优先测试刚打开界面不移动焦点时的提示，以及不同背包行数下的手持位首行对齐。

## 2026-12-06：恢复原版tooltip缩放并纠正三四人上下视口
- 基线cd73ade，继续codex/local-splitscreen-layout，main仍95c4407；QoL仍1.37.0、ModMenu仍1.14.0，不合并/上传/推送。个人release/upload_steam.py未读取/暂存；原有HUD使用和split layout日志保留。
- 用户实测首次排版稳定，但提示及文字明显变大，第三人加入后工作台跨到另一玩家屏幕。确认上轮PrepareLayoutSpace在移入SafeZone后调用SetLocalScaleSplit，仅恢复原生局部比例、丢掉菜单父层的IGM比例，导致提示整体放大。新增TooltipNativeSpace严格沿用InventoryItem.DisplayToolTip的顺序：回到原属菜单父层、设当前玩家绑定、调用原生SetLocalScaleSplit，再用SetParent(true)保持实际尺寸移入浮层。每次绑定重新从当前原生父层计算，不继承对象池上次适配尺寸。物品、多级/制作材料详情和CraftIngredientNames共用，后者使用原始制作tooltip父层，避免嵌套反复乘缩放。现有适配仅在扩展内容超屏时继续缩小，不放大原版比例；初次校正和首行手持位保留。
- 确认第二处原因：CameraManager.SetCameraViewportRects返回合成器顶部原点矩形，GameCamerasUpdate给实际相机/UI的矩形是底部原点。三人时BETA在合成器y=0，但真实屏幕是右上(y=.5)，GAMMA相反；四人也按同样方式翻转。旧PlayerViewport未转换，日志确实把BETA认成右下、GAMMA认成右上，布局数学虽在其错误视口内，仍跨入其他玩家区域。现在仅对合成器矩形做y=1-yMax转换，Camera.rect初始化回退保持其原本底部原点；继续用显示像素、不用超扫描pixelRect。Changed同时比较活动绑定，覆盖矩形未变但玩家换位的刷新。
- 顺带修正output_log.txt中ItemActionHints.Measure触发的T17Text.SetPlatformOverrides空引用：新建提示文字在非激活状态初始化m_PlatformOverrides后再由Measure启用，不修改原版已有字段或通用UiFactory。
- 检查改进：旧边界替身SetParent(true)未保持世界缩放，无法发现前轮放大问题，现已纠正平移/缩放语义。直接编译生产TooltipNativeSpace，与原版父层调用结果比较提示及文字尺寸，覆盖1/2/3/4人、反向恢复和多次回收/适配。视口检查使用原版真实上下顺序和非连续绑定，覆盖2→3→4→3→2及重排，每个所属区域再检查主面板/背包/地图/手持位边界；原生DLL元数据额外核对两套坐标的差异，不再只检验任意半屏中的范围。
- 验证：Release和修改的检查项目均0警告0错误；分屏/原版缩放/事件与投影734、布局/原生接线366、手柄导航114、原布局37、刷新39、tooltip190，共1480项离线检查通过。README和Update VDF累计更新；不等于Unity真实渲染/手柄实测。
- 安装：确认无游戏进程后安装QoL DLL、声明、README三份运行文件，逐字节核对且DLL与Release构建一致，未改配置/日志/存档、未启动/结束游戏。待用户实测双人提示大小、加入第三/第四人后每屏工作台/随身/交互界面与tooltip所属区域。

## 2026-12-06：物品提示内三列格子及名称宽度适配
- 基线3fd5596，继续codex/local-splitscreen-layout；main仍95c4407、QoL仍1.37.0、ModMenu仍1.14.0。用户反馈整体缩放与分屏基本完善，但提示内可制作/材料格集中在中间，名称一行仅一两字。个人release/upload_steam.py未读取/暂存，不合并/上传/推送。
- 原因是ItemTooltipLayout.ProductSize使用Min(1,available/native.x)，原生制作格仅作为尺寸上限，目标正文较宽或原生格受菜单缩小后也不能填满三列。移除这个上限，按(正文宽度-两份列间距)/3同时放大或缩小格子，保留原生长宽比、外观和间距。ItemTooltipDetails的可制作物品与配方材料共用该尺寸；现有名称按同一列宽测量换行及行高，无需改变字号、原版整体缩放、分页或手柄输入。
- 增加28项宽度适配检查，覆盖原生格大小、三种正文宽度、长宽比、重复计算稳定及小格放大反例。Release与Resize检查构建0警告0错误；布局/接线394、原版缩放/分屏734、tooltip控制190，共1318项相关离线检查通过，不等于Unity文字排版实测。README、测试说明和Update VDF累计更新。
- 安装：确认无游戏进程后安装QoL DLL、声明、README三份运行文件，逐字节核对一致、DLL与Release一致；未改个人配置/日志/存档、未启动/结束游戏。待用户实测金属板/木料等多物品详情在半屏和四分屏下的三列格子、下方名称换行及右摇杆浏览。

## 2026-12-06：分屏小地图常态固定位置并保持原版大小
- 基线a7905a5，继续codex/local-splitscreen-layout；main仍95c4407，QoL仍1.37.0、ModMenu仍1.14.0。用户要求常态HUD与打开界面共用调整后的小地图位置，地图只平移、保持原版大小，消除开关界面跳变。个人release/upload_steam.py未读取/暂存，不合并/上传/推送；现有诊断保留。
- 原因是SplitBackpackLayout把地图与主面板一起缩放、为手持位再单独缩放地图，NativeInventoryPanels.RestorePosition又在关闭界面时恢复地图。现在地图大小完全独立，按原版像素尺寸参与2:1:2横向留白，仅左侧主面板/背包在空间不足时缩小。手持位保持首行对齐，实际与地图相交时才为手持位增加横向空间，不无条件压小普通半屏面板。
- RelativeUiPlacement新增PlacePositionPixels，只做逆投影平移，不写localScale、不使用尺寸适配。NativeInventoryPanels按MenuPanel共享壳和原生位置快照；Plugin.LateUpdate在正常HUD中取得每名玩家对应的原生背包菜单壳，隐藏界面/首次打开前也使用与LayoutBackpack相同的CalculateSplit和PositionMinimap。关闭界面只恢复主面板，小地图保持当前布局；恢复6格或回单人由HUD流程还原，停用时QolLayoutRefresh.Stop统一恢复并清理共享壳。销毁场景的壳逐帧移出缓存，不跨关卡累积；原生分屏/分辨率写入的新缩放、位置基准仍由RelativeUiPlacement识别。
- SplitScreenInventory.Prepare在复制源HUD前恢复原生地图模板，再由每名玩家的常态HUD流程独立重放位置，避免新玩家继承被移动过的地图。原有帧末销毁/选人事件修复保持。
- 验证：Release及修改的检查项目0警告0错误；布局/接线432、生产分屏/地图像素投影与原生比例854、导航114、刷新39、原布局37，共1476项相关离线检查通过。增加原生地图尺寸不变、只平移API接线、正常半屏不无故缩小、隐藏菜单/常态HUD共用路径、关闭不恢复地图、复制前还原、停用清理，以及独立/共享UI相机下开关往返完全相同像素矩形、原生后续缩放更新与最终还原。引擎边界替身不等于Unity开关界面实测；README与Update VDF累计更新。
- 安装：再次确认无游戏进程后安装QoL DLL、声明、README三份运行文件，逐字节核对一致且DLL与Release一致；未改配置/日志/存档、未启动/结束游戏。待用户测试2至4玩家首次/反复打开工作台、随身及全部交互页面时地图不跳变，恢复6格/单人及重新加入的还原与定位。

## 2026-12-06：先保留原版横向位置，仅重叠时分配2:1:2
- 基线9ac4535，继续codex/local-splitscreen-layout；main仍95c4407，QoL仍1.37.0、ModMenu仍1.14.0。用户指出无条件横向分配会把四分屏地图拉向中间，要求优先仅上移原版主面板并在下面放背包，不与地图重叠才保留原位，只有重叠时使用2:1:2。个人release/upload_steam.py未读取/暂存，不合并/上传/推送。
- SplitBackpackLayout.Calculate改收完整原版主面板Rect，NativeInventoryPanels传入RelativeUiPlacement取得的原生像素快照，不再只传大小。首选保持原版横向位置、主面板与背包整体垂直居中；仅高度不足时缩小该组合并保留原横向中心，原先超出所属玩家区域的边缘仍需限制到本屏。原地图完整位置与大小保留，检查上移后的主面板/背包/首行手持位是否真正与地图相交，只有相交才执行2:1:2回退；回退后仅手持位仍相交时增加横向避让空间。地图全程不缩放。
- 常态HUD和打开界面继续共用同一计算、同一原生快照，新增Redistributed仅为内部几何结果状态，不新增配置或改变输入。上轮地图固定、只平移、回收及克隆前还原路径保留。
- 验证：Release及相关测试项目均0警告0错误；条件布局/接线492、分屏/原版比例/跨Canvas投影890、导航114、刷新39，共1535项相关离线检查通过。覆盖半屏与各四分屏的12/18/24格：不重叠时地图完全不动、主面板保持横向中心；真实重叠时2:1:2且主面板/背包/手持位均不交地图；原版边界本就越界时只做本屏限制；反复计算、开关往返仍稳定。原版坐标与最终投影共同核对，不等于Unity实测；README、测试说明及Update VDF累计更新。
- 安装：确认无游戏进程后，安装并逐字节核对QoL DLL、声明、README三份运行文件，DLL与Release一致；未改个人配置/日志/存档、未启动/结束游戏。待用户测试三四人小屏无重叠时地图留在原右侧、主面板上移后确实重叠的大屏才避让，以及两种状态开关界面地图不跳动。

## 2026-12-06：扩容背包按各玩家实际区域自动选择上下/左右布局
- 基线94abbe7，继续codex/local-splitscreen-layout；main仍95c4407，QoL仍1.37.0、ModMenu仍1.14.0。用户授权实现自适应、导航同步并安装，不合并/上传/推送；随后明确6格完全走原版，非6格保持既有容量定义与独立手持位。用户提出后又取消的“总格数包含手持位”方案未写入代码，不改容量、配置语义或存档，不新增迁移。AGENTS补充6格排除及扩容方向按实际布局理解的规则。个人release/upload_steam.py未读取/暂存。
- 新AdaptiveInventoryLayout为每个共享原版菜单壳分别计算上下及左右候选，检查主面板/背包/手持位/地图都在所属视口内且互不遮挡，用主面板与格子所需缩放的较小值评估可读性。上下候选沿用原生横向位置优先、碰撞才2:1:2；左右候选将背包与上方手持位放在原版地图下，主面板在左，统一适配大小。地图永不缩放。两种候选差距不足5个百分点时，形状变化较小便保留已有方向；首次或明显改变形状时按视口长轴选择同等可读的方案，避免双人变三/四人时沿用错误方向。几何、容量与原生度量不变时返回缓存；不到0.01像素的噪声不重排，两种候选均无效时等待几何就绪。
- NativeInventoryPanels对单人、半屏和四分屏共用该选择器，不再按PlayerViewport.Split强制上下布局。HUD常态和打开页面共享同一结果，只有容量/视口/原版度量改变才重算，不依赖焦点和当前子页。移除已不可达的原单人PositionPair/BackpackArea及警戒星级扫描分支，避免两套定位竞争；仍直接测量包含地图/星级的原版父层，原生模板恢复与停用还原保留。
- LayoutBackpack将最终Horizontal结果写入Stacked状态；InventoryPaging的跨面板方向、手持位上下/侧边入口、几何刷新及Desk联动据此更新，原生StorageNavigation已按该结果匹配最近行/列，无需复制各页面实现。上下时主面板底边向下进入背包，手持位在背包首行右侧；左右时主面板右边向右进入背包，手持位在背包上方。保留右摇杆仅在背包/手持位内移动、左摇杆/十字键跨面板以及既有确认/存取/tooltip行为。
- 6格仍由InventoryPaging.UseNative进入原版Populate并恢复原生结构；HUD定位在取得菜单壳和候选选择前直接返回，只还原先前扩容位置，既有6格导航和普通背包HUD未改。非6格仍为现有普通背包容量加独立手持位，不混入手持位计数。临时布局诊断现在以[inventory layout]记录当前below/beside和投影矩形，仅实际Reflow时输出，原HUD使用诊断保留。
- 验证：Release与修改的检查项目0警告0错误；布局/原生接线508、直接编译自适应选择器/分屏/投影/生命周期1104、原布局37、导航114、刷新39、tooltip190，共1992项相关离线检查通过。新增12/18/24格在窄高半屏、宽矮四分屏、普通全屏及单人窄窗口间往返、近似候选滞回、相同输入缓存/坐标噪声、两种手持位与边界/碰撞；跨Canvas宿主实际放置自适应结果并核对开关地图不变。导航检查覆盖主面板边缘入口、最近目标、右摇杆手持位方向，以及6格原版入口与HUD提前返回。均不等于Unity实机测试；README、测试说明和Update VDF累计更新。
- 安装：再次确认无游戏进程后安装QoL DLL、声明、README共三份运行文件并逐字节核对，DLL与Release一致。未改配置/日志/存档、未启动/结束游戏。待用户实测扩容12/18在三人同屏左侧上下、右侧左右，各随身/交互/工作台页导航及手持位，开关地图固定；再恢复6格核对原版路径。

## 2026-12-06：恢复左右方案的面板间距与背包前两行对齐
- 基线f78d9bf，继续codex/local-splitscreen-layout；main仍95c4407，QoL仍1.37.0、ModMenu仍1.14.0。用户反馈四分屏及单人左右布局间隔过大、背包下移，要求恢复原有两侧排布和背包前两行与左侧底部两行的对齐。只改左右候选与对齐引用，自动选择、上下候选、6格原版、容量/独立手持位和输入定义保持；不合并/上传/推送，个人release/upload_steam.py未读取/暂存。
- 原因是Beside将背包右沿直接对齐地图右沿，并为整个手持位预留地图下方高度，放大中间空隙且把背包往下挤；TryGrid又把三行背包的最后一行送给DeskPageLayout.AlignCombined，导致左侧对齐锚点跟着第三行变化。现在左右等宽并恢复原有2:1:2外侧/中间留白，手持位允许使用地图旁空白，仅通过实际矩形检查遮挡，不强制全部低于地图。
- NativeInventoryPanels在原生壳初始化时记录HiddenList内容区相对MainPanel底部的原始内边距，按当前原生像素比例传入候选及缓存。Beside将背包第二行下缘锚在主面板原生内容区下缘，首两行与左侧底部连续两行对齐，第三/更多行向下延伸。联合求解两侧垂直空间与地图避让，必要时同步缩放/移动两侧，仍保持行高、格子大小与对齐，地图原版尺寸/位置不变。缓存同时比较该原生度量，不读取已被Desk对齐修改后的当前网格作为新基准，避免反馈漂移。
- InventoryPaging.TryGrid明确返回第二行及实际格子/间距给既有DeskPageLayout.AlignCombined，不再把三行背包的最终行当对齐行；工作台现有容量/分区留白/原生格子保护规则保留。上下方案及方向导航继续依实际几何运行。
- 验证：Release及相关测试构建0警告0错误；布局/接线510、分屏/自适应/投影1155、原布局37、导航114、刷新39、tooltip190，共2045项相关离线检查通过。新增单人/四分屏等宽和留白比例、12/18/24格首两行锚点、额外行向下、40/64/40原生底部内边距变化与缓存重算；检查手持位位于地图旁时互不遮挡，生产接线核对原生度量传入与TryGrid不再取最后一行。仍不等于Unity格子视觉对齐实测；README、测试说明及Update VDF累计更新。
- 安装：起初检测到游戏进程，按AGENTS请求退出，用户回复“已退出游戏”；安装前再次核对进程结束，已安装并逐字节核对QoL DLL、声明、README三份运行文件，DLL与Release一致。未改配置/日志/存档、未启动/结束游戏。待用户复测图中单人和四分屏的工作台6普通/12隐藏与12/18背包，核对前两行、第三行向下及两侧间距，另确认地图开关稳定和6格原生。

## 2026-12-06：用户测试通过，同屏优化合入main并删除本地分支
- 用户反馈本轮测试没有问题，明确授权将本地同屏优化分支合回主分支并删除分支，版本保持、不上传。核对main是codex/local-splitscreen-layout的祖先后，将main从95c4407快进到已测试的f7babd2；提交历史完整保留，无冲突，合并后的全部已跟踪内容与已测试分支一致。
- 已切到main，使用git branch -d删除本地codex/local-splitscreen-layout；没有其他工作树或该分支的远端分支需要处理，未推送、未上传。QoL仍1.37.0、ModMenu仍1.14.0，已安装运行文件继续使用此前测试版，无源码/构建变化，无需重复构建或安装。
- 仅追加本条合并与用户测试结果记录；既有临时诊断保留，个人release/upload_steam.py的本机修改继续留在工作区，未读取/暂存。后续开发以main为基线，Steam更新仍需用户另行授权，现有Update VDF保留全部待上传改动。

## 2026-12-06：QoL 1.38.0 新增关闭友伤
- 用户要求模组设置增加“关闭友伤”，队友不能互相锁定且攻击范围内不会误伤。基线main的3e7b7dc，升级QoL为1.38.0；ModMenu保持1.14.0。个人release/upload_steam.py未读取内容、未暂存；不上传/推送，不启动或结束游戏。
- 新增“联机/关闭友伤”布尔配置，默认false、推荐true、房主控制。接入已有SettingChanged、菜单有效值/只读、房主设置修订、启停/恢复及混合容量投影；访客等待房主参数时不套用个人友伤偏好。会话载荷升级为3并携带此项，能力协议升级qol-gameplay-v4，旧v1/v2存档仍可读取且缺项默认关闭；旧QoL/原版端按已有兼容规则处理，完整锁定/攻击过滤要求双方兼容版本。
- FriendlyFirePatches在Player.OwnerFixedUpdate两次候选/历史Add及两次鼠标CharacterOwner读取处过滤合作玩家，在原生Attach/高亮之前排除队友；开关启用时用原生DisableTargetElement解除已有队友锁定，SetCharacterTarget也拒绝友方目标。Character.AttackAnimationDoDamageEvent在角色命中候选阶段跳过队友，保留普通/蓄力原生范围、NPC命中及挥空逻辑，避免友方命中带来的耐久消耗；Player/Character.DamageCharacter及网络直达DamageCharacterEvent均设前置保护，避免格挡耗能、击退、伤害、命中音效与震动。玩家身份按Player类型判断，不按服装/角色/本地所有权；覆盖本地同屏与远程合作玩家，NPC、自伤、Versus保留原版。补丁随既有运行Harmony启停，不增加逐帧全场景搜索。
- 验证：正式net35 Release构建0警告0错误；Combat81、Lifecycle47、配置迁移/SDK53，共181项相关检查通过。生命周期宿主原先缺少当前ModLifecycle所需的输入刷新边界，补齐测试替身后通过，未改ModMenu生产代码。Combat直接运行生产友伤/会话逻辑，并对实际原生IL核对补丁入口、两段过滤及标签/异常边界；另新增Native/verify-friendly-fire.ps1，在隔离x86 .NET Framework进程加载实际游戏/Harmony与本轮QoL，真实类处理器发现7个补丁，两段生产transpiler处理原版指令为574→578及357→358。曾尝试在外部CLR直接安装Unity方法detour，因Unity ECall不受外部CLR支持而失败；最终原生检查只声明补丁发现和transpiler处理通过，不声称实际Unity挂钩/联机或战斗实测通过。游戏内仍由现有ApplyPatches记录实际方法数。
- README、中英设置说明、测试入口和两份VDF同步；changenote更新为1.38.0并保留自上次成功上传后的全部同屏/布局改动。发行包只有DLL、声明、README和根preview，无个人文件。用户在本轮明确回复“已退出游戏，可以安装”；再次核对无游戏进程后，已将QoL的DLL、声明、README三份文件安装到游戏并逐字节核对，DLL/声明/说明均与正式构建或源文件一致。未改个人配置/存档/日志、订阅选择或无关模组，未上传Steam、未推送。后续请实测键鼠/手柄互锁、队友与NPC同处攻击范围、普通/蓄力、已有锁定切换开关和同屏/双机联机。

## 2026-12-06：QoL 1.39.0 全员睡觉自动加速
- 用户先要求只排查，随后明确授权实现，并最终选择无需确认弹窗、无需起床后重新形成全员上床状态：晨间第一次点名期间禁止加速，结束后如果仍全员在床就直接继续，允许连续睡多天。原版/不兼容玩家在场或能力待确认时禁用新增功能；正常熄灯睡眠保留原版。“关闭友伤”继续默认关闭、推荐开启。基线main d2c22ef，QoL升级1.39.0、ModMenu仍1.14.0；个人release/upload_steam.py未读内容、未暂存，不上传、不推送、不启动/结束游戏。
- 新增房主设置“联机/睡觉加速”，默认false、推荐true，接入现有设置通知/有效值/只读/设置帧与回退投影，混合房间状态提示暂不可用但不改写房主偏好。SessionSettings载荷升级4、qol-gameplay-v5仅作现有业务通道的能力/设置兼容标识，v1/v2/v3旧存档继续读取且缺项默认关闭。没有扩展ModMenu NetworkApi、注册新RPC名称或新增Photon消息类型。
- SleepAccelerationRuntime用原版全员各自床位状态和m_bFastForward驱动日间睡眠；只由房主设置标志，客机据兼容性/床位/晨间条件做本地保护与停止过滤。起床、未就绪、封锁/禁闭通缉、过场、教程、限时/运输、对战等阻止或中断；空玩家列表不触发。普通熄灯开始保持原版，日间开始的会话可跨夜至晨间。以原版第一段RollCall识别晨间，整个包含结束分钟的区间禁止加速，结束仍躺床自动开始新会话；不要求重新上床、不弹窗。
- 复用GetCurrentGameSecondsPerRealSecond并夹紧到每个原生日程结束分钟之后及目标晨间开始，避免大帧跳过短工作/点名时段；原版TimeHelper的结束分钟包含在日程内，因此08:59的边界按09:00处理。日间会话绕过仅供原版夜间的end+1分钟跳转，晨间也阻止滞后一帧的LightsOut继续触发原版倍率。使用现有SetTimeFrozenRPC以相同冻结值广播原版可靠RPC_SyncTime，在开始/停止时校时，不使用ResyncTime让客机时钟反推房主；客机原生停止标志快照尚在途中时，两个原版标志读取点根据本地晨间/起床/兼容状态过滤旧标志。房间/房主/场景/回拨清理旧状态，加载未Ready时不读取未赋值的日程资产；只在上下文改变时反射缓存资产，无逐帧全场景搜索。
- SleepRoutineLedger按原生Routine对象与绝对起止时间记录有限窗口，避免中途起床/关闭选项后班次结束补罚，也避免同一Routine对象次日误继承。精确跳过Character.RoutineChanged的旧日程处罚块，保留新日程目的地和到场宽限；阻止新增迟到/失踪、独立JobOfficer热度，利用JobsManager原生shouldQuotaBeForgiven分支保留收尾及已赚取奖励但不增加玩家/NPC失败或解雇，不伪造配额/工资。跳过的点名SearchDesks清除待搜列表，晨间搜桌保留；加速期间暂停ObjectiveManager常规已接任务推进。商人/可领取任务、库存、跨天/刑期、早晨降星及原版血量/精力恢复与热度消退仍正常。不直接清空真实违规/既有通缉。关闭选项保留所涉班次的结算豁免；完整停用QoL释放加速并清理本轮运行状态。
- 验证：正式net35 Release构建0警告0错误；新增Sleep116、Combat81、Lifecycle47、配置迁移/SDK53，共297项相关离线检查通过。Sleep直接运行生产控制器/账本/补丁与引擎/Harmony边界替身，覆盖自动连续多天、晨间完整禁止、精确落点与原版结束分钟、起床/改设置/混合房间、客机延迟标志、原版可靠校时、换主/回拨/场景、工作延迟结算、搜桌/任务、旧存档和各种安全门。实际游戏与Harmony的隔离x86宿主发现16个睡眠补丁/15个目标，四段生产transpiler接受真实IL（Character.RoutineChanged 231→235，Player.OwnerUpdate 130→131，GetFastForwardFactor 20→20，IsTimeSpedUp 8→8）；友伤7个补丁/2段transpiler仍通过。宿主只验证发现和指令处理，不执行外部CLR不支持的Unity detour，不声称真实同屏、联机或战斗/睡眠已实测。
- 中英设置说明、README、测试入口和Create/Update累计中文changenote更新为1.39.0，保留自上次成功上传后的友伤及同屏布局等改动。确认无游戏进程后，已按长期授权安装QoL DLL、声明、README三份文件，逐字节核对与发行目录一致；发行DLL BepInPlugin版本核对1.39.0，包内仅这三份运行文件及根preview。个人配置、日志、存档、订阅选择和无关模组未改；未上传Steam、未推送。待实测三人一直在床跨晨间点名、点名后自动恢复、晚间点名、任意玩家起床、工作班次与跨天、客机起床/加入退出及混合房间。

## 2026-12-06：QoL 1.39.0 单人非熄灯睡眠确认
- 用户要求单人非熄灯睡眠先弹确认，避免误触床位直接加速；多人不增加确认。基线8492d98，同一睡觉功能的继续完善，按AGENTS保持QoL 1.39.0，ModMenu仍1.14.0，不变更现有配置键/默认/推荐、存档格式或qol-gameplay-v5协议。个人release/upload_steam.py未读取内容、未暂存，不上传/推送、不启动或结束游戏。
- 新增SoloSleepConfirmation，只在当前仅一名本地玩家且没有其他联机参与者、日间加速其他条件全部满足时请求所属玩家的原版T17DialogBox；独自处于联机房间同样防误触。确认之前不设置加速、不标记日程豁免，保持普通休息速度；确认才启动，否/返回只休息。本次躺床批准/拒绝只记忆一次，不反复询问，起床/角色归属变化后重新确认。已确认且一直在床者保留晨间暂停后自动继续的既有体验；仅原版夜间上床、未确认者在进入可加速日间时先询问。多人全员在床仍直接自动加速，正常熄灯不弹此确认。
- Runtime.Tick仅维护候选/许可，弹窗延后到Plugin.Update的SoloSleepConfirmation.Tick，避开床位状态事件中直接打开UI；其他原版弹窗优先，等待上床按键与松开帧结束后才显示。新增ProcessStopInteraction前置保护及原生SetBlockInteraction/SwallowStopInteraction，清除旧长按计时并消费确认/取消到松开，避免关闭框同时起床。弹窗文字英中本地化，使用原版确认/拒绝按钮和输入绑定，不新增动作/按键/网络消息。
- 原版Confirm先Hide/Release再调用OnConfirm，因此答案按请求代次、玩家/Gamer身份、池中回调所有权和当前床位/设置/时间条件复核，不以IsActive判断有效答复；起床、选项关闭、晨间/熄灯、人数变化、换场景/房主或停用会移除显示中/排队中的请求，过期回调不能开加速。池条目被其他UI复用时不隐藏新窗口；原版外部Hide、初始化失败也安全清理，避免永久输入阻止或每帧重试。
- 验证：正式net35 Release构建0警告0错误；Sleep161（直接运行生产单人确认/控制器/补丁并以引擎/Harmony边界替身覆盖原版Hide前置顺序、排队/池复用/晚到答复、拒绝不刷窗、每次躺床许可、单人/多人转换、晨间/熄灯和按键释放）、配置迁移/SDK53，共214项相关检查通过。实际游戏/Harmony隔离x86宿主发现17个睡眠补丁/16个原生目标，原四段transpiler仍接受真实IL；Cecil核对原版Confirm顺序、ReleaseMe移除队列、真实Stop长按字段及中英文案。未执行Unity detour，不宣称键鼠/手柄弹框、床上存档菜单叠加或同屏/联机实测通过。
- 设置说明、README、测试入口及Create/Update累计changenote同步补充单人确认，保留1.39.0全部未上传改动。确认游戏进程未运行后，按长期授权安装QoL DLL、声明、README三份文件并逐字节核对发行目录；发行目录和构建/源声明/说明一致，仅三份运行文件及根preview，个人配置/存档/日志、订阅选择及无关模组未改。未上传Steam、未推送。待实测单人误触/确认/取消与返回、手柄松开不离床、普通熄灯无确认，以及多人全员上床仍自动加速。


## 2026-12-06：QoL 1.40.0 今日已搜索工作台标记
- 用户批准此前桌体淡色标记效果，要求设置默认关闭、推荐开启，每位玩家只显示自己的搜索记录，次日工作台刷新统一清空；追加询问是否需要修改bundle，已说明采用运行时颜色参数，无需修改原版bundle。基线32ff975；本次为独立新功能升级QoL至1.40.0，ModMenu仍1.14.0，qol-gameplay-v5及会话存档结构未改。个人release/upload_steam.py保留，未读取其内容/差异、未暂存；未上传、推送或启动/结束游戏。
- 新增工作台本地设置“已搜索工作台标记”。只在原版DeskMenu.Show成功显示且容器IsDesk时按实际本地Player对象记录，排除中断/失败搜索、远端玩家操作、餐具柜等非工作台。玩家编号仅用于读取PlayerDataManager.GetPlayerSpecificStuff(...).colour，不作为记录身份，避免同屏槽位复用串记录。
- 原版CullingObjectCollector.DeskWrapper已使用MeshRenderer和_Color材质属性。仅首次搜索缓存桌体网格/颜色属性块，在Camera.onPreRender按CameraManager当前目标玩家应用30%强度乘色，在onPostRender恢复原属性块；保留原版光照、透明度、贴图和动画，不克隆/改写共享材质、不染地面或shadow网格。不做每帧全场景查找，无新增网络消息或同步字段，可与未装模组玩家一起使用。渲染缓存仅包含当日已打开的工作台。
- 复用RoutineManager原生RPC_SetRefreshedItemContainerDay及RPC_MasterSendingSync接收的刷新日值，只有刷新日改变才清空全部本地记录；同日重同步不清空，不以午夜代替实际物品刷新。开始/退出关卡、关闭该选项或停用QoL清空记录并恢复可能尚在应用的颜色；桌体及Player销毁按对象移除记录。记录不保存进存档，重载后重新搜索。
- 验证：net35 Release构建0警告0错误；DeskMarks51项通过，直接运行生产搜索/相机/刷新/清理路径，模拟Unity属性块复制与相机边界，覆盖同屏各自配色与隔离、远端/失败搜索、槽位复用、重复搜索/同步、次日刷新、颜色/光照/透明度恢复、无颜色参数/阴影/已销毁渲染器及停用恢复；Cecil核对实际游戏7个唯一补丁目标、刷新日字段及本地配置。真实游戏/Harmony隔离x86宿主发现7个补丁；ModMenu配置迁移/SDK53项通过，包含实际新声明加载。合计104项业务/配置检查，另有原生Harmony发现检查。未执行Unity detour、GPU渲染或实际单人/同屏/联机游玩，不宣称实机效果已验证。
- README、测试入口、Create英中特性及Create/Update累计changenote已同步，保留自上次上传以来的布局、友伤、睡眠等全部未上传改动。确认游戏未运行后，按长期授权从Steam发行目录安装QoL DLL、声明、README三份运行文件，逐字节核对发行/构建/源码及安装结果；发行包仅此三文件及根preview，原版bundle、个人配置/存档/日志及无关模组未改。待实测各桌体方向的染色、实际分屏相机渲染顺序及跨日库存刷新。


## 2026-12-06：QoL 1.40.0 加深工作台搜索标记
- 用户实测反馈30%颜色太浅、难以区分原版；将玩家颜色乘色强度提高至75%，增强饱和度与明暗差异，继续保留原有贴图、光照与透明度。仅调整颜色强度及既有颜色断言，不改变本地/同屏隔离、刷新或配置逻辑；同一功能反馈完善，按AGENTS保持1.40.0。基线ac3d085，保留个人release/upload_steam.py，不读取或暂存其内容。
- Release构建0警告0错误；现有DeskMarks51项通过，包含加深后的各玩家配色、原始颜色/透明度恢复、同屏隔离及每日清理。README和Create/Update累计changenote同步更新，保留全部未上传改动。未新增测试或执行无关回归，未启动游戏验证实际渲染。
- 确认游戏未运行，按长期授权安装本轮QoL DLL、声明和README三份运行文件；发行/构建源码/安装结果逐字节一致，发行包仍仅三文件及根preview。原版bundle、个人配置、存档及无关模组未改；未上传或推送。


## 2026-12-06：QoL 1.40.0 工作台标记强度配置
- 用户要求取消工作台搜索标记的布尔开关，改为0–100、步长5的强度配置，默认0，推荐值待其游玩测试后确定。新增整数“工作台 / 标记强度”，0关闭，声明暂省略recommended（框架推荐预设回落默认0）；本地作用域及各玩家独立记录不变。沿用1.40.0，基线a0c3416，无网络/存档协议变更。个人release/upload_steam.py未读取/暂存，保留原改动。
- 渲染改用当前配置值/100；非零强度之间调整先恢复原属性块、保留今日搜索记录，下一次相机渲染应用新强度，无需重新搜桌。设0立即恢复并清空，保持此前关闭语义；每日原版刷新、角色/桌体销毁及关卡/停用清理不变。
- 配置结构升至2，新增QolConfigMigration.BeforeBind，在MenuApi.Load之前应用单一C#迁移计划；完整保留原版本1的三个历史布局键清理，版本2把旧布尔“已搜索工作台标记”true转换75、false转换0并移除旧键，已有新强度优先（含0），未知项/其他偏好保留。移除JSON重复迁移声明，不同时维护两份同cfg计划。非法旧值或强度越界/不符步长会原子拒绝迁移并保留原文件；迁移只在下次游戏加载时处理配置，安装过程不直接改个人cfg。
- 验证：Release构建0警告0错误；生产DeskMarks路径55项通过，新增5/50/100强度及非零调节保留记录/恢复活动颜色检查；ModMenu迁移与SDK72项通过，通过正式QoL DLL执行真实BepInEx配置迁移，覆盖旧开关、目标优先、跨版本历史布局清理、重复运行、未知项保留及失败原子性。合计127项相关离线检查。未执行游戏渲染/实际菜单游玩，不重复无关回归或未改动的原生补丁发现检查。
- README、英中特性、测试入口和Create/Update累计changenote已更新，保留全部未上传改动。确认游戏未运行后按长期授权安装QoL DLL、设置声明和README三文件；发行包仅此三文件和preview，源码/构建/发行/安装逐字节核对通过。未改个人配置、存档、日志、原版bundle或其他模组，未上传或推送。


## 2026-12-06：QoL 1.40.0 包裹可见状态与蓝色标记偏暗
- 用户反馈加入本地同屏后返还物品包裹只弯腰、不能打开，后续明确只测试过二号玩家，未确认一号情况；截图中二号标记暗蓝，玩家标识为亮蓝。基线e02f9ec，按同一功能反馈修复保持1.40.0。个人release/upload_steam.py保留且未读取/暂存；无上传、推送或启动/结束游戏。用户已退出游戏并明确可安装，本轮进程检查亦确认退出。
- 配色仍取原版PlayerDataManager.GetPlayerSpecificStuff(player.m_PlayerNumber).colour；同一信息结构包含mapIcon/homeIcon，模组不写死槽位颜色。读取到用户当前标记强度100，原先乘色把蓝色乘以棕色木桌很低的蓝通道，导致截图偏暗。改为按原纹理每像素最大RGB分量保留明暗，再按强度在原像素与系统玩家颜色着色之间插值，透明度逐字节保留。保留原版材质、光照与动画，通过每名玩家相机的_MainTex属性块临时绑定内存生成贴图并恢复原块；不改原版贴图文件、bundle或共享材质。
- 新DeskMarkTextures缓存每张原版小型桌体spritesheet的像素（原版Centre Perks的OBJ_Desk_Down_01为64x256）及每位本地玩家的一份颜色/强度变体；首次成功打开时预热，正常逐帧复用。颜色/强度变化才重建对应变体，玩家销毁、次日刷新、0关闭、重载及停用时销毁模组生成贴图，不销毁原版资源。此Unity没有公开Texture2D.isReadable，使用一次GPU读回，finally恢复RenderTexture.active及GL.sRGBWrite并释放临时目标/副本；读回失败保留原版外观、每源仅记一次日志/不逐帧重试，次日或重载可重试。配置范围/默认/推荐与迁移结构均未变。
- 包裹静态排查发现原版SetSwagBag只在调用端清除m_bIsHidden，RPC_SetBagPosition在接收端仅移动位置；TryOpenSwagBag以物品数/隐藏标志作为门槛，可能出现可见包裹仍被视为隐藏而不打开。新增SwagBagPatches：位置RPC后清除隐藏标志，实际尝试打开前以原版私有静态HidePosition校正已恢复的可见包裹，真正隐藏位置保持隐藏。未接管物品、容器锁、菜单打开或网络流程。打开未完成时记录本地实际玩家编号/相机绑定、物品数、隐藏标志、菜单准备及打开容器对应情况，以定位其他失败路径；此修复尚不能据离线检查确认就是用户这次二号玩家故障的全部原因，需实机复测。
- 验证：Release构建0警告0错误；DeskMarks70项通过，包括棕色贴图着蓝保留原明暗/Alpha、强度插值、各玩家纹理变体隔离、源读回复用、样式/退出/每日释放及读回失败状态恢复/一次回退；SwagBags17项通过，包括可见/真正隐藏状态、玩家所属失败诊断及原版字段/门槛元数据、不修改物品/锁/网络调用。真实游戏/Harmony隔离x86宿主分别发现7个标记补丁及3个包裹补丁。未执行Unity detour、真实GPU染色或二号玩家打开包裹，不宣称实机问题已全部解决。
- README、设置说明、测试入口及Create/Update累计changenote已同步，保留全部未上传改动。构建后按长期授权安装QoL DLL、声明、README三文件，发行目录仅这三文件及根preview；源码/构建/发行/安装逐字节一致。个人配置（含标记强度100）、存档/日志、原版bundle和无关模组未改。待用户复测二号返还包裹、蓝色标记亮度、不同桌向开合及同屏隔离；若包裹仍失败，读取新增[swag bag]诊断，不把一号也受影响当作已确认事实。


## 2026-12-07：QoL 1.40.0 精简两项菜单说明及工作台标记显示名称
- 用户要求缩短睡觉加速与工作台标记强度的模组菜单说明，并显示为“已搜索工作台标记强度”。更新两项说明的中文/英文与强度显示label/本地化，README同步新菜单显示名称。内部section/key（工作台/标记强度）、labelKey、类型、范围/步长、默认/推荐、迁移及运行行为不变，无需迁移或重设用户值；作为当前功能文案完善保持1.40.0。基线73c88cd，个人release/upload_steam.py未读取/暂存且保留。
- 菜单仅保留使用条件与主要效果：睡眠为全员各自床位、单人白天确认、起床/晨间停止、缺席/工作豁免及任务暂停、房主与兼容要求；标记为玩家配色/仅自己可见、次日刷新清空和0关闭/强度效果，完整边界说明仍在README。
- 验证：Release构建0警告0错误，现有配置迁移/SDK72项通过（包含实际声明解析），核对仅label/description变化及JSON有效性。不新增文案断言或运行无关业务回归，未启动游戏检查菜单排版。Create/Update累计changenote同步文案精简并保留全部未上传内容。
- 游戏未运行，按长期授权安装QoL DLL、声明和README，发行/构建源码/安装逐字节一致；发行包仅三文件及preview，个人配置、日志、存档、bundle和无关模组未改；未上传或推送。


## 2026-12-07 QoL 1.41.0 性能优化
- 用户先要求审查整个QoL，后授权开始优化，要求保留全部功能。基线26bef52。独立性能更新按AGENTS升至1.41.0，配置声明、迁移、原版资源、房间协议qol-gameplay-v5和存档结构保持原样。个人release/upload_steam.py未读取或暂存，保留原改动。
- 背包HUD用一次绑定的Harmony字段访问器读写原版状态，保留原前置/后置调用形态与显示/停用恢复。消耗品诊断仍按原逻辑记录物理边沿，只有有边沿才分配明细列表。地图标记及物品追踪直接倒序读取原版玩家数组，只处理本地玩家，保持输入顺序。HUD、背包、工作台界面销毁时移除对应缓存引用。
- 扩容背包/小地图共享单次HUD查询、画布相机及同次计算的面板矩形，保持原始几何和跨Canvas换算，继续按原频率感知原生布局变化。地图名称改用缓存字段访问器、共享角点数组、复用同一父层在当前遍历的地图边界。保留标签层级、移屏跟随和命中顺序。
- 工作台标记跳过未启用、非激活或被当前相机图层掩码排除的网格，在纹理缺失时也不触碰材质块。继续使用原版可见性和各相机渲染回调，已记录标记在可见时照常显示。睡觉加速只在同次Tick复用权威及兼容性结果，功能不可用时跳过无用单人候选遍历，保留原版时钟、床位回调和确认时序。
- Release构建0警告0错误。DeskMarks72、Sleep161、SplitScreen1155、Resize分屏510与库存导航114、Tooltip190、地图输入提示51、配置迁移/SDK72，共2325项相关离线检查通过。Cecil分屏接线检查明确选择相机复用的FromPixels重载。实际游戏/Harmony x86宿主成功绑定HUD/地图字段及发现HUD/菜单钩子。标记替身验证不可见网格0次属性块读写，并在恢复可见后应用原标记。未启动Unity、执行真机detour或测量帧率。
- README版本与Create/Update累计changenote同步。游戏未运行，按长期授权安装QoL DLL、设置声明和README；只更新三份运行文件，构建/源码、发行、安装逐字节一致。未修改个人配置、日志、存档或其他模组，未上传或推送。


## 2026-12-07 QoL 1.41.0 工作台标记排除自己的桌子
- 按玩家对象及原版工作台归属判断，自己的工作台打开后不写入搜索记录。如果此前作为访客搜索过的桌子后来分给当前玩家，也在其画面中隐藏标记。其他玩家在能够打开这张桌子时，仍按各自颜色和自己的搜索记录显示。保持1.41.0，基线f285302。
- Release构建零警告零错误，DeskMarks 77项与配置迁移/SDK 72项通过，实际游戏/Harmony发现7个标记补丁。补充中英文菜单描述、README与累计changenote。未启动游戏验证实机效果。
- 游戏关闭后按长期授权安装DLL、声明及README三文件，逐字节核对构建、发行和安装结果。个人release/upload_steam.py原修改未暂存。未上传或推送。


## 2026-12-07 QoL 1.41.0 扩容背包HUD快捷键标签
- 用户要求新增HUD格子没有数字快捷键并显示“-”。原版资源含五个普通格（InventoryItem_HUD_0至4）及独立手持格，读取实际HUD资源确认最后普通格的Number文本为“6”，手持格为“1”。原版PlayerInventoryHUD.Update通过五个HUD_HotKeySlot动作直接选普通格固定索引0–4，不读取Number标签，克隆格没有复制绑定。保留原版直接按键、循环、鼠标点击及手柄导航。
- 初次初始化与运行中扩容均走BackpackHud.ExpandSlots，通过SlotExpander仅将新克隆格的m_SlotNumberLabel写为非本地化的“-”。其他扩容界面使用默认行为。基线183c528，作为已有HUD修复继续使用1.41.0，README与Create/Update累计changenote已同步。
- Release构建零警告零错误，库存控制114项及分屏1155项离线检查通过。Cecil核对实际HUD五个动作、标签不参与快捷键分发，以及两个生产扩容入口。未启动游戏检查排版。游戏关闭后安装DLL、声明及README三文件，构建、发行及安装逐字节一致。个人release/upload_steam.py原修改未暂存，未上传或推送。

## 2026-12-07 ModMenu 1.14.1 首次打开配置列表宽度修复

- 截图实测配置列表宽527像素。原版前端MusicSlider宽1055.095、高63，行枢轴居中，内容区枢轴靠左。`T17NavigableGrid.AddNewObject`暂时把行放在内容区原点，隐藏页来不及完成`VerticalLayoutGroup`排版时，原有裁剪计算只保留约527.55单位。
- 初建及刷新共用首行测量。仅当首行仍位于内容区横向原点，且父布局启用、左上对齐、控制并填满宽度并保留原行高时，按原版内容区和边距推导该行排版后的边界。已排好的原版行和其他布局继续按实际矩形测量。
- Release构建零警告零错误，布局41项和手柄菜单40项离线检查通过。通过原版前端资源核对修复触发条件，用半宽实例验证首次和重开有相同的配置列表及说明边界，并比较底部三个按钮的位置。正式发行DLL复核1.14.1及两个生产入口，未启动Unity进行实机验证。
- 游戏关闭时安装并逐字节比对ModMenu的DLL与SDK说明。Update VDF按上次已发布的1.14.0基线记录此修复。基线4084f92，既有QoL文档和个人上传脚本改动继续留在工作区。未上传或推送。

## 2026-12-07 QoL 1.42.0 复用游戏内菜单界面

- 扩容背包按玩家菜单及容量复用格子和已绑定的回调。关闭时按原版清理物品引用及选择索引，保留扩容格回调。重新打开仍恢复自适应摆放，格子和手持位实际尺寸、方向、玩家名称或语言变化时才重排。始终用当前交互的物品容器和原版存取行为。
- 工作台按可见格数复用普通区和隐藏区格子数组。换桌继续更新标题、权限和物品容器。格数、分页或几何变化才应用网格排版。隐藏隔间填充完成时排版一次，去掉同次打开的重复调用，保留原版容器填充、动效与存取。跨面板导航缓存每页可选按钮、坐标和目标，关闭时卸下回接共享背包的连接，重开可复用目标。容量刷新清除旧连接缓存。
- NPC只读口袋每次只填充一次。切换NPC继续绑定当前容器，格数不变时保留现有网格。普通倒地搜身仍走原版。制作页面复用高亮组件及格子数组，按当前配方和可用性刷新；追踪日志复用额外条目，只在扩展状态或实际尺寸变化时重排。
- Release构建零警告零错误，库存导航117、存储布局39、分屏布局510、同屏1155、提示框190项离线验证通过。另通过NPC页签、只读口袋、物品追踪与实际原版DLL的Harmony补丁发现检查。未在Unity内实测交互帧时、外观或实际手柄输入。
- 基线a2f663d。QoL配置、存档和联机协议保持当前格式。README与累计changenote更新为1.42.0，游戏关闭时安装并逐字节核对DLL、声明及随包说明。个人上传脚本保留在工作区，未上传或推送。

### 同版本完善：空物品格可导航

- 基线b5055c6。HUD、菜单背包、工作台、口袋和商店的可见物品格均可选中。格子清空时保留按钮的可导航性，填入物品时沿用同一连接。容量、页签可见区域和实际布局改变时仍更新导航。扩容HUD也按现有格子顺序复用格内导航。
- 空格的提交、鼠标点击、原生快捷存放和提示入口有保护，HUD装备、消耗和丢弃仍要求实际物品。制作配方占位格及独立工具提示不加入此规则。销毁格子时移除记录，停用QoL时恢复被调整的空格状态。
- Release构建零警告零错误，库存导航122、存储布局39、分屏布局510、同屏1155、提示框190项离线检查通过，另核对实际原版DLL的Harmony补丁发现及只读口袋/追踪入口。游戏关闭时安装并逐字节比对DLL和随包说明，沿用1.42.0并累计changenote。未在Unity里实测手柄导航，未上传或推送。

### 同版本完善：物品提示框减少首次加载和重复排版

- 当前关卡的原版房间、容器、物品与配方数据就绪后，在主线程用限时批次预建可能来源索引和本地化详情，缓存物品属性、配方及可制作物品。提前打开时以完整的当前索引为准。切换语言重建本地化详情，换关时清理当前关卡缓存。
- 玩家背包和玩家工作台从来源索引排除，常规物品存取不使其重建。可能影响来源的容器、工作台归属、配方和生成配置仍按现有规则刷新。
- 包含原版内联图标的提示、属性及配方名称复用相同字体、宽度和渲染比例的测量结果。新布局保留原版父层缩放和首帧校正，复用布局条件一致时跳过第二次完整绑定。锚点移动时重新定位，自动定位仍考虑周围格子。
- 基线40b0683，沿用1.42.0并累计changenote。Release构建零警告零错误。来源623、提示框193、同屏1163、分屏布局511项离线检查通过。另在实际原版程序集核对Harmony补丁发现、关键传参和制作材料提示框定位入口。已安装并逐字节比对DLL、声明和说明，未在Unity中测量交互耗时或观察首次渲染。个人上传脚本保留在工作区，未上传或推送。

## 2026-12-07 QoL 1.43.0 手柄确认卸下手持道具

- 背包 HUD 及菜单内扩容背包在手柄确认手持位时调用玩家原版装备接口，把物品放入所属玩家的空余背包格。沿用原版档案页背包满时的服装交换规则。空手、普通道具无空位、道具暂时无法切换或已有待处理的物品请求时保留现状。
- 菜单内的操作只匹配扩容背包上实际显示的手持位，在确认发起工作台存取之前处理。鼠标存放仍使用现有路径。HUD 卸下成功后沿用确认的松键保护，卸下失败时保留选格。
- 基线0899cf5。Release构建零警告零错误。库存手柄124项、提示框和物品操作200项离线检查通过，并在实际游戏程序集检查 HUD、菜单确认补丁的发现。未在Unity实测，个人上传脚本保留在工作区。

### 同版本更正：只在 HUD 卸下手持道具

- 背包 HUD 现在可用鼠标左键点击手持位，或用手柄聚焦后按确认。两种输入共用原版档案页的卸下及服装交换规则。鼠标入口复用 ModMenu 现有指针过滤器，按鼠标所属玩家的 HUD 处理。移除菜单扩容背包的确认覆盖，档案页和工作台按各自原来的流程处理确认。
- 基线553fb84。Release构建零警告零错误。库存手柄124项、提示框和物品操作206项离线检查通过，另通过实际游戏程序集的补丁发现检查。游戏关闭后安装并逐字节核对DLL、声明和说明。尚未实机验证。

## 2026-12-07 QoL 1.44.0 智能存放违禁品回落到普通区

- 智能存放优先把违禁品放入隐藏隔间，隐藏隔间满且普通区有空位时改放普通区。两区均满时沿用原版传输的容量校验。鼠标左键与手柄确认共用选区规则。沿用原版存放请求和隐藏隔间权限。
- 基线748527b。Release构建零警告零错误。仓储与手柄126项、来源与本地化623项离线检查通过。游戏关闭后安装并逐字节核对DLL、声明和说明。尚未实机验证。工坊更新文件中既有的介绍改动和个人上传脚本继续留在工作区，本轮提交只记录新增的版本说明。

## 2026-12-08 QoL 1.45.0 锻炼与关注度倍率

- 角色设置新增锻炼倍率和关注度下降速率，两项均为 1–5 的整数。默认均为 1，推荐分别为 1 和 2。锻炼倍率在阅读和健身小游戏的成功结算处乘以原奖励。关注度倍率作用于 CharacterStats 的原版自然下降公式，保持时间加速、关注度下限及其余加减来源。
- 单人、本地同屏和全员兼容的联机房间采用房主配置。只有全员支持时发送含倍率的 v5 设置帧，混合房间继续用原有格式和 1 倍。设置帧沿用原业务通道，既有兼容 QoL 的其他功能继续使用原条件。早期存档缺省两项均为 1，混合房间的回落不覆盖房主偏好。
- 基线0b5c0ee。Release构建零警告零错误。睡眠、角色数值与版本帧182项，战斗与旧帧81项，启停47项，来源和本地化643项离线检查通过。实际原版程序集验证阅读、健身和关注度三处补丁。游戏关闭后安装并逐字节核对DLL、声明和说明。尚未实机验证。工坊更新文件既有的介绍改动和个人上传脚本继续保留在工作区。

## 2026-12-08 LAN 1.4.0 自定义模式跳过 Steam 联机检查

- 用户在 UU 虚拟局域网 172.19.163.2／.3 联机遇到 ED000001，明确要求自定义模式跳过 Steam 在线检查。排查时本机为 .3，到 .2 的 ping 正常，配置目标 .2:5055；日志提示 Steam 未登录且无 LAN ConnectToMaster 记录。原版 ED000001 对应 PlatformDisconnected；NetGoOnlineHelper 在请求 Photon 前先检查平台访问，T17NetConnectAgent 还等待 Steam 应用票据。
- 工作基线为 main 的 621a283。已有 QoL Update VDF 删除 description 的修改先单独记录为 40c28a5；release/upload_steam.py 的本机账号配置未读取或暂存，继续保留。当前环境未配置 Git 作者，以上一条提交的作者信息作本次命令级身份，不修改全局设置。
- LAN 升级 1.4.0。新增 SteamSessionPatches，随原生命周期安装／卸载，只有插件运行且 Runtime.Active 才启用。仅改写 NetGoOnlineHelper.GoOnline 的联机平台访问调用，以及暂停菜单切换公开／私密房间的两个在线检查；官方模式及非 Steam 平台保留原访问行为。Steam 非排行榜的房间／同屏入场检查与 Photon 票据就绪检查在自定义模式直接通过，不写 Steam 登录状态或原生票据字段。Steam 登录失败／异地登录通知及平台网络状态通知不会中断自定义 Photon 会话，真实 Photon 连接失败、断线及超时路径不变。Steam 全局 OnlineCheck、好友、排行榜、工坊及共享服务端协议未修改。
- 新增 --steam-session 入口，直接编译生产平台边界逻辑并覆盖自定义／官方、仅保存偏好未启用、票据、同屏检查、排行榜和其他平台保留、断线处理、连接提交失败、切回与重复启停，共 23 项通过；现有 LAN 核心／生命周期／诊断／实际本地 UDP 监听启停 39 项通过。新增隔离 x86 原生宿主，使用实际游戏与 Harmony DLL 发现七个补丁、核对目标与参数；两段生产 transpiler 处理真实原版 IL，分别替换 1／2 个调用，指令数 59／181 保持不变。不执行 Unity detour、游戏方法或 Steam API。
- 正式 net35 Release 构建零警告零错误。README、上游适配说明、测试入口及 Update VDF 已更新；changenote 保留此前待上传的对外地址／端口功能。确认无游戏进程后，从 release/steam/TE2_Lan 安装 DLL、声明、README、UPSTREAM-NOTICE 四份运行文件并逐字节比较一致，安装版本 1.4.0.0。未改个人配置／日志／存档、未启动或结束游戏、未上传或推送。
- 待双机实测：双方更新 LAN，地区均为自定义；.2 主机连接 127.0.0.1:5055，.3 客机连接 172.19.163.2:5055，对外地址留空／端口 0；主机建公开房，客机浏览加入。尚未实际验证 Steam 离线双机建房、地图加载与同步，远端 UDP 5055／防火墙可达性也未由本轮证明。

## 2026-12-08 ModMenu 1.15.0 模组标题显示实际加载版本

- 用户要求每个可见模组名称后显示版本号，直接读取插件元数据，不单独维护显示版本。基线 main 4eb901b；原有 release/upload_steam.py 的个人账号配置未读取或暂存。
- ModMenuPage.CreateGroup 按现有组 ID 查询 BepInEx Chainloader.PluginInfos，对 Instance 非空的已加载插件，将 Metadata.Version 直接追加到本地化名称后，格式如“自定义联机 v1.4.0”。只在创建标题时取值，不添加声明／配置／缓存版本字段，不改变模组身份、排序、折叠与启停逻辑；停用但仍已加载的插件仍显示实际版本。沿用标题原有宽度、换行和自动缩字。ModMenu 升级 1.15.0，启动日志也改为读取自身元数据，避免重复硬编码日志版本。SDK 说明及 Update VDF 累计更新，保留未上传的首次菜单列表缩窄修复。
- 正式 net35 Release 与现有菜单检查项目均零警告零错误。布局核心 41 项、手柄设置与弹窗 40 项通过；该低影响标题显示变更未新增镜像测试，尚未观察 Unity 实际文字渲染。
- 确认无游戏进程后，从 release/steam/TE2_ModMenu 安装 DLL、声明和更新的 SDK README，并逐字节核对一致。未改个人配置／日志／存档，未启动或关闭游戏，未上传工坊或推送远端。

## 2026-12-08 QoL 1.45.0／ChatCheat 1.5.0 显示名称本地化

- 用户指定 QoL 中文显示“更好的游戏体验”、英文“QoL”，ChatCheat 中文显示“聊天作弊”、英文“ChatCheat”，要求模组 ID 不变。基线 main e642154；个人 release/upload_steam.py 保留，未读取或暂存。
- 两份 modmenu.json 增加 nameKey=Mod.Name 及对应中英文词条，name 采用指定英文作为回退。QoL 的 pluginId 继续为 com.trisoil.esc2tweaks，ChatCheat 继续为 TE2_ChatCheat；不更改配置文件名、设置键、动作或插件元数据。仅补充本轮名称显示，沿用 QoL 1.45.0 和 ChatCheat 1.5.0，不增加版本字段或升级版本。README 与各自 Update changenote 已累计更新，QoL 保留此前全部待上传改动。
- JSON 解析及与 Git 基线的结构比较通过，确认除了 name、nameKey 和新增 Mod.Name 词条之外其余声明完全相同；两项正式 Release 构建零警告零错误，已刷新各自 release/steam 包。尚未在 Unity 内切换语言观察标题。
- 安装前检测到 TheEscapists2 仍运行（进程 41192），依项目规则等待用户退出，已通过交互问题请求退出后回复。本轮截至记录时尚未向游戏目录复制名称更新，未启动／结束游戏、未上传／推送。待退出后安装两项模组的 DLL、声明及 README，并逐字节核对，再补记安装结果。

### 名称本地化测试安装完成

- 用户回复“已退出”后再次确认 TheEscapists2 进程已结束，已从对应 release/steam 目录安装 QoL 与 ChatCheat 的 DLL、modmenu.json、README 共六份文件，并逐字节比较一致。额外核对游戏目录中两份声明的 Mod.Name 中英文词条及原 pluginId，均符合用户要求。
- 未改个人配置、日志、存档或无关模组，未启动游戏，未上传／推送。下次启动游戏后按当前语言显示名称，尚未实机观察渲染。

## 2026-12-08 保留用户手改文件并恢复工作台标记推荐值80

- 用户指出其已手改“已搜索工作台标记强度”推荐值为80，要求后续更新不得回退。排查发现源码、发行包和游戏声明均缺少 recommended，ModMenu Manifest.Parse 在缺省时取 default=0，因此推荐预设显示0；个人 te2qol.cfg 中实际“工作台/标记强度”仍为80，未被改为0。上轮名称更新直接将整份发行声明复制到游戏，只对比了发行与安装结果，未先核对／合并用户在发行或游戏目录中的编辑，这一流程不能证明保留了用户修改。
- 在正式 QoL 声明增加 recommended=80，default/original继续为0，个人cfg不写入。README及Update changenote同步，沿用QoL 1.45.0。AGENTS.md新增明确规则：构建／安装前先比较源码、已有发行物和游戏文件，保留并合并用户手改内容，不能只凭git status忽略未跟踪运行目录；固定记录本项推荐值80，后续不可擅自回退。
- Release构建零警告零错误；JSON结构比较确认仅增加本项recommended，其他声明完全未变；发行包确认recommended=80且default/original=0，git diff --check通过。当前游戏仍运行（40504），尚未替换游戏目录声明，未启动或关闭游戏，未上传或推送。退出后应重新读取目标声明，只补此recommended字段，保留其他用户编辑，不以整份发行JSON覆盖；安装说明按需要同步，不写个人cfg。

## 2026-12-08 ModMenu 1.16.0 精简配置声明与本地化 cfg 注释

- 用户要求去除公开 settings 中的 original、visible、order、label，顺序直接跟随 JSON，名称仅留 labelKey；随后确认内部项直接绑定 CFG、不放游戏配置行，并要求 CFG 注释也直接读 descriptionKey，去除重复 description。保留稳定 section/key、类型及配置身份。基线 main 80b5c01；个人 release/upload_steam.py 保留且未读取／暂存。
- 修改前比较源码、发行包与游戏中的四个模组声明及 SDK 示例，只有此前待安装的 QoL recommended=80 与游戏缺项有已知差异。运行 DLL 三方匹配，README 仅 QoL 有上轮推荐值说明未安装的已知差异。本轮合并这项修正，保持推荐80、default=0；个人cfg实际80未写入或重置。
- QoL、LAN、ChatCheat 与 SDK 示例的 settings 移除上述五个重复字段，严格保留剩余数组顺序、公开配置身份、默认／推荐值、语言表、动作和迁移。18个QoL公开项、6个LAN公开项；ChatCheat没有独立公开项，仍通过模组组头启停。既有框架对缺省order使用数组次序，因此无需改排序算法；旧插件可选字段兼容读取保留，正式声明与SDK统一用精简格式。
- 内部配置从JSON移到同一menu.File的原键绑定：QoL 调试/详细日志默认true，LAN State/LanMode默认false，ChatCheat General/Enabled默认true并继续作为生命周期偏好。已有cfg的用户值优先保留，内部项不进公开元数据列表，不做配置迁移或删除。ChatCheat内部说明继续从现有语言词条读取。
- ModMenu升1.16.0：Manifest.Parse从descriptionKey的默认语言词条构造说明；Bind按绑定时游戏有效语言读取同一词条生成ConfigDescription，再由BepInEx写cfg注释。已有翻译回退机制沿用，旧description文本仍兼容作为备用；没有新增重复文本字段或改实际配置值。游戏语言尚未初始化时遵循原版语言选择结果；切语言的菜单显示仍实时，cfg说明在后续启动绑定保存时更新。业务模组版本沿用QoL1.45.0／ChatCheat1.5.0／LAN1.4.0，本次持续完善配置菜单声明。README、SDK、AGENTS和各Update changenote累计更新。
- 验证：各相关正式Release及测试构建均零警告零错误。新增--declaration-core的30项真实BepInEx检查通过，覆盖精简声明、JSON排序／重排、default重置、descriptionKey生成中文ConfigDescription及实际cfg注释、内部值／未知cfg条目保留、推荐值和个人值80。菜单原有解析／权限／事务／本地化122项、迁移／SDK72项、LAN生命周期／诊断／实际本地UDP监听39项、ChatCheat协作核心20项通过，共283项。适配两个旧测试边界：ChatCheat测试不再假定settings[0]是隐藏开关；离线菜单宿主显式设置语言覆盖，避免调用外部CLR不支持的Unity Application.isPlaying ECall。未在Unity内实测渲染。
- 安装：最终再次核对游戏声明与Git基线，排除额外用户编辑后，确认无游戏进程。对游戏中的三份业务声明及SDK示例仅合并本次字段删除／内部项移除／推荐80，语义核对与对应release相同；安装四个模组DLL及相关README／SDK说明，复制文件逐字节核对。三份个人cfg在安装前后逐字节一致。未启动／结束游戏、未上传工坊或推送。上一轮待安装的工作台标记推荐80现已合并到游戏声明。
- 说明：section/key共同组成BepInEx稳定配置身份，用于cfg分区定位与跨语言／显示名／JSON排序变更后的旧值读取；用户曾要求举例，最终回复应继续说明，不把后续关于descriptionKey的意见视为取消该问题。


## 2026-12-08 ModMenu 2.0.0 / QoL 1.46.0 统一区域输入

- 开始基线 main 52121da；用户授权重构：ModMenu 处理区域、输入优先级、消费及松键保护，QoL 轮询并执行业务。用户追加要求 activeIn 同时接受 page 页面选项。release/upload_steam.py 的个人账号改动保留，未读取、未暂存；未推送或上传。
- JSON 动作使用 page（改键分类）与必填 activeIn（生效范围）；删除 contexts/scopes/handler/pollOnly/sharedInputWith。activeIn 支持 game/map/minigame/self/interaction/pause，整页包含子区域；支持 game.world、game.inventoryHud、game.itemTooltip、self.inventory、self.itemTooltip、interaction.inventory、interaction.itemTooltip，inventoryPanel/itemTooltip 是集合别名。page 不隐式添加活动范围；pause 仍只作活动区域。现有动作 id/page/default、手柄语义默认和个人档案身份未变，公开 settings 完全保留，工作台标记 default=0/recommended=80。
- 新 InputAreas 从原生页面、每玩家事件系统/鼠标顶部命中和原生提示层级识别区域；InputRouteCore 按物理手势确定单一自定义动作归属，修饰键更多/范围更窄优先，同级按完整ID稳定排序。输入从按下保持归属到释放；区域/绑定/设备/焦点改变取消并防止释放穿透，旧物理绑定在改键后继续追踪到中立，不以轮询顺序决定胜者。业务拒绝不会回传或触发其他动作。
- Rewired 的 GetButton/Down/Up、GetNegativeButton/Down/Up、GetAxis/Raw 的字符串与整数入口统一路由；物品UI与场景隔离，普通移动保留原生映射，鼠标悬停HUD仍可用键盘菜单快捷键。新增 InputApi.ReadNative / Button* / ReadRightStick(player,area) / IsArea / CurrentArea。QoL 删除原生隔离、菜单抢占及提示输入拦截类，业务从统一状态读取；原有映射继承仅负责设置映射，不用作输入可用性注册或执行反馈。旧 C# 注册签名保留兼容，新 SDK 示例只用轮询。
- 提示浏览以空子对象承接正常 UI 焦点，避免制作材料格自带的原生选择/提交；保留库存格为业务锚点。物品提示和制作提示浏览期间保持显示，退出恢复锚点焦点；制作页的原生长按状态由 ModMenu 清理。HUD消耗品 kind:tap 允许同区域业务读取伴随 UI_Drop 来决定短按使用/长按丢弃，默认原生读者仍被消费，不维护共享动作名单。
- 生产及 SDK Release 编译零警告零错误。Input 390 项、集中路由 34 项、迁移/SDK 72 项、公开声明/配置保留30项、QoL 提示业务100项、导航/原生IL接线121项通过。隔离x86宿主发现真实17个Rewired/制作目标并验证字段，现有UI原生补丁发现通过；不执行Unity detour或实际手柄操作。相关新检查见 tests/README.md。
- 安装前确认无游戏进程，比较已安装声明与基线、公开设置和动作身份；游戏 CFG 及绑定文件逐字节保持不变。自动 staging 因外部进程占用 QoL 发行空目录而删除失败，改用 -p:TE2StageGameMod=false 正常编译并直接复制正式文件重建发行内容；未关闭占用进程，未改构建系统。已同步 release/steam 中 ModMenu/QoL 的 DLL、声明及资源，并安装到游戏对应插件目录。未启动游戏，尚需实际游玩验证提示/HUD切换、制作、同屏及真实改键操作。


## 2026-12-08 ModMenu 2.0.0 绑键输入穿透修复

- 用户反馈录入手柄RB仍会切换设置页，要求所有绑键界面屏蔽本次输入对底层操作的影响。基线 bf35e0f，仅有 release/upload_steam.py 的原有个人账号改动，未读取、未暂存。连续测试修复保持 ModMenu 2.0.0，QoL 不改动。
- 原因：InputRouting.FilterButton/Axis 对前端和无在关卡Gamer的系统UI玩家提前透传，未检查录入锁；BindingCaptureLock 又在长按录入结束后的首次中立帧立即放行，而原生T17TabPanel恰通过GetButtonUp读取肩键切页。
- 修复：按用户追加意见，将录入及释放保护统一为 InputAreas.Exclusive 返回的 InputArea.BindingCapture 最高优先级独占区域；普通动作按 activeIn 不匹配（含 *），不靠Common中的额外录入锁判断。该区域不作为业务JSON的activeIn选项，无需业务逐项补配置。原生按钮（含负方向）、轴及指针先服从独占区域，再判断关卡/玩家，设置UI分发与取消也查询同一区域。保留内部原始读取，键鼠和指定手柄录入不被屏蔽。结束后观察首次中立帧并整帧消费，下一帧才放行；延迟到较晚才轮询也不能跳过松键保护。未改变绑定内容、个人cfg或声明。
- 验证：ModMenu Release 编译零警告零错误；新增 --capture 的34项检查通过，原有集中路由34项、完整输入392项及控制器设置/弹窗40项通过，隔离x86宿主确认17个原生输入/制作入口。真实游戏IL确认设置页两处肩键读取均为Rewired.Player.GetButtonUp。对应SDK说明、测试说明及待上传changenote累计更新。
- 构建前源码产物、发行包与已安装ModMenu DLL/声明匹配；使用 -p:TE2StageGameMod=false 避免删除发行资源，随后仅同步本次DLL与SDK说明。最初检测到游戏运行，验证期间游戏已退出；最终安装前再次确认进程关闭，仅更新本次ModMenu DLL及SDK说明，CFG、绑定和JSON声明保留。未结束或启动游戏，未上传或推送。


## 2026-12-08 ModMenu 2.0.0 原版按键隔离、默认恢复及LT录入

- 基线3e0186f，开始仅release/upload_steam.py为个人账号改动，保留且未读取/暂存。用户授权：普通改键与原版独立，按键页点击默认可同时恢复原版和模组键位，包含隐藏项；背包HUD上一项/下一项默认LB/RB；修复LT录入成功后UI失去响应。持续完善2.0.0，不单独升版本，不改QoL。
- 只读检查原版保存链：T17UserDataStore.SaveControllerMap通过GlobalSave.Set保存原生XML及KnownActionIds，GlobalSave经PCPlatformIO写加密GlobalSave.json。ModMenu本已独立CFG/运行副本/保存前恢复保护，但原生“应用”仍会调用Save。新增NativeBindingPersistence.CanSave在最终原生映射写入处默认拒绝（含隐藏），唯一允许入口是明确的默认应用事务。校准及其他全局设置/进度不受阻止。
- Defaults为草稿，默认当前玩家、当前设备全部页面（键盘+鼠标一组，手柄当前硬件档案）。模组含未打开页面及文件中的手柄项回inherit；Apply才克隆原生Factory全部类别/布局，替换当前设备映射并以GetMapSaveData(...,false)写回；现存且无Factory的退役映射清空，避免保留旧解绑/杂项。事务结束恢复写入禁用，其他玩家/手柄保留，断开时拒绝提交。Cancel/Hide清理默认请求，模组普通改键继续仅保存bindings.cfg。
- ControllerDefaults.HUD_CycleLeft/Right改为LeftShoulder/RightShoulder，已有显式个人键位/空绑定不覆盖；未绑定继承或恢复默认时采用LB/RB（PS L1/R1、Switch L/R语义）。
- LT问题：旧释放锁用PollForFirstElement.success查询整只手柄，扳机端点静止或其他轴持续活动可能导致永远无法离开BindingCapture独占区。ControllerNeutral识别按钮/轴静止值（含通用HID端点），录入阶段忽略静止端点，成功后记录ReleaseInput及ReleaseRest，只等待该物理输入释放并消费首次中立帧；按键/触发器保留原始录入和分屏归属。
- 本机GlobalSave及游戏自动Backup只读在内存解密，按已知NRBF字符串格式解析，没有BinaryFormatter对象反序列化，没有导出明文或写回文件。当前有37份ControllerMap记录（键盘4/鼠标5/手柄12/Custom16），1份与自动备份XML不同；不足以证明该差异是模组造成，未获得受影响他人的原始配置，不声称已复现历史污染。
- 构建前ModMenu源码产物、发行DLL及游戏DLL匹配。使用-p:TE2StageGameMod=false只构建相关项目，保留声明和个人cfg。新增--storage17项、--capture46项及完整Input393项通过；覆盖隐藏/退役键、当前设备范围、普通保存阻止、默认草稿/原生写入接线、LT端点恢复及LB/RB。Native x86宿主验证17个输入/制作目标并发现实际SaveControllerMap拦截，未执行Unity detour或原生写存档。最终安装及其余验证见本节后续记录。

- 最终控制器菜单/弹窗40项与区域路由34项通过。原生保存边界及17个输入目标的Harmony发现通过。恢复默认缺失Factory/设备断开时保留当前映射并取消应用，显示可重试提示；默认草稿不丢失。最终确认游戏关闭，将ModMenu DLL及SDK说明同步发行目录并安装、核对DLL字节一致。安装前后个人CFG/绑定/声明、原版GlobalSave及自动Backup逐字节一致；没有在工作过程中直接执行原版默认恢复。尚需Unity内实测LT录入后导航和默认→应用→卸载的完整流程。未上传或推送。

- 范围说明：原版重置按当前玩家/设备，手柄模组按玩家硬件档案；键鼠模组配置仍沿用既有的全局共享存储，恢复键鼠默认也作用于共享这套键鼠配置的本机玩家，不改变既有配置身份。


## 2026-12-08 ModMenu 2.0.0 LT/RT首次释放后的录入锁

- 基线21224a7，用户反馈录入LT/RT后仍需额外按一次同一扳机才能操作界面。开始仅release/upload_steam.py的个人账号改动，继续保留，未读取/暂存；ModMenu源码产物/发行DLL/游戏DLL基线一致。
- 找到可复现路径：ControllerBindingEditor.Conflict在扳机仍按下时new ControllerInputCapture，ControllerNeutral把当前按下值采为静止值；后续松开边沿可能被当成反向新绑定并关闭录入，释放锁等待错误静止值，表现为再按扳机才解锁。改为ControllerInputCapture.Retry只复位等待中立和候选，不重采样；中立值提前在Edit打开选择弹窗时记录，BeginCapture与BindingCaptureLock.Begin共用该快照，避免进入录入时扳机已被按下。
- --capture新增45项至91项，覆盖LT/RT各0/-1/+1静止值、冲突时仍持按、松开不误录反向、重录后首次松开恢复UI、延迟进入录入及生产Conflict→Retry接线。完整Input393项、区域路由34项、原版保存隔离17项、控制器设置/弹窗40项通过；实际x86游戏/Harmony的17个输入目标及原版保存拦截发现通过。Release零警告零错误，不执行Unity detour或真实手柄动作。
- 延续2.0.0版本，不改CFG/声明/原版存档/已有键位或默认策略，仅更新ModMenu DLL及SDK说明。游戏起初运行，验证结束检测已退出；安装前再次检查进程，未主动关闭或启动游戏。安装结果见后续记录。未上传或推送。

- 最终确认游戏进程关闭，将正式ModMenu DLL和SDK说明同步发行目录及游戏并逐字节核对；CFG、绑定、声明、GlobalSave及自动Backup安装前后逐字节一致。尚需用户在Unity中确认真实LT/RT首次录入/冲突重试后的恢复行为。


## 2026-12-08 ModMenu 2.0.0 区域目录与作者命名完善

- 基线1663881；用户要求区域划分和命名清晰、有逻辑。继续本次输入重构的完善，ModMenu保持2.0.0、QoL保持1.46.0。开始仅release/upload_steam.py个人改动，未读取/暂存该文件。修改前确认相关源码资源、发行包和游戏资源一致，两模组DLL三方一致；构建关闭TE2StageGameMod，避免重建发行目录覆盖资源。
- page仍为五个稳定改键分类；activeIn新增22个明确区域和集合：game.world/hud/tooltip；self.profile/crafting/journal/tooltip；interaction.npc.profile/gift/pockets/shop/quest；interaction.container.desk/toilet/bag/cutlery；interaction.tooltip；map/minigame/pause；menu.frontend/dialog。self.panel、interaction.panel、interaction.npc、interaction.container、panel、tooltip等集合覆盖范围在SDK目录中完整列出。物品提示按来源大类独立，不虚构每个子页的tooltip名称；未识别随身/交互页保留各自panel兜底，其他未识别原生状态返回None。
- ModMenu直接读取每玩家已记录的原生InGameRootMenu当前页/容器枚举，无QoL可处理性注册或执行结果回传。主菜单/对话框分别识别且真正接入自定义轮询与原生按钮/轴消费；前端保留非UI命名的原生动作回退，绑键独占保护仍优先。具体子页切换触发既有手势取消/松键保护，两个同屏玩家独立识别。
- 保持原有C#枚举旧位值，路由入口统一展开SelfPanel/InteractionPanel/InventoryPanel/Menu以及旧All(2047)到新细分范围；新CurrentArea返回实际叶区域，作者通过IsArea判断集合，不用原始位与或等号判集合。旧JSON区域名保留原范围兼容；QoL/SDK示例仅替换game.inventoryHud→game.hud、self.inventory→self.panel、interaction.inventory→interaction.panel、itemTooltip→tooltip。逐结构比较确认动作ID/page/默认值/控制器默认、settings及其他字段不变；工作台标记default=0/recommended=80。
- SDK README增加完整树形目录、集合边界、旧名表、典型JSON和C#查询示例，明确页面共享背包仍归属当前页，panel不代表选中了有效物品。Update changenote按现有版本累计合并，未上传/推送。
- 验证：ModMenu、QoL、SDK示例Release构建零警告零错误。Input393、capture91、storage17、routing100、migration/SDK106、declaration30、controller-ui40共777项相关检查通过；真实游戏/Harmony x86发现17个输入/制作目标及原版保存拦截通过。新检查覆盖页面分类/集合/别名/同屏/换页持键/前端消费，未执行Unity detour、真实存档写入或真手柄测试。
- 发行包已准备：ModMenu DLL与3份SDK资源、QoL声明已同步release/steam，对应mock项仅更新updated；QoL DLL与既有包/游戏仍逐字节相同。最终准备提交时游戏仍运行（6316），未覆盖任何游戏文件、个人CFG/绑定或存档，未结束/启动游戏。退出后应重新检查游戏资源相对1663881是否被用户编辑，仅合并本轮区域别名变更及SDK更新，再安装ModMenu DLL；不得因发行包较新而整包覆盖个人资源。
- 上一轮只读旧新逻辑审计的5个差异仍须单独处理，本轮区域目录验证不代表已修复：慢速扳机跨0.35/0.5阈值可能丢按下；HUD原生确认缺少物理手势消费租约导致同帧场景穿透；仅ModMenu/无QoL业务时HUD焦点仍可能吞原生输入；Edit采样前已持按LT/RT可能误认静止端点；原生m_bInventoryRequested预置请求缺少旧版Guard清理。审计脚手架在忽略的work/TE2_ModMenu/parity-audit，未纳入发行。后续不能把上述已知差异当作已通过完整等价验证。


## 2026-12-08 区域划分版安装与差异修复必要性

- 用户明确允许安装55279c2区域划分版。确认TheEscapists2进程已退出，相关4份游戏文本资源与1663881安装基线一致，未发现额外手改；正式源码与发行包资源/DLL一致。由release/steam安装ModMenu DLL、SDK README、SDK示例Plugin.cs/JSON及QoL声明共5份文件，逐字节核对一致；QoL DLL本次不变。安装前后10份个人配置/绑定、原版GlobalSave/自动Backup及未涉及的ModMenu声明逐字节一致，工作台标记recommended=80/default=0保持。未启动/关闭游戏、未上传或推送。
- 回答用户“哪些旧新版差异必须改”：慢速模拟轴丢输入、HUD确认同次输入可能穿透场景、无QoL业务时吞原生HUD输入、Edit前已持按扳机导致松开误绑，4项为已在隔离对比复现的功能回归，应修复；不是重构需要牺牲的旧行为。预置m_bInventoryRequested绕过GetButton的入口是源码路径风险，尚未执行完整Unity打开流程，应补请求来源/消费时机验证，保留合法打开请求，不能无条件照搬旧版清空字段。本轮按用户范围完成安装及判断，5项修复尚未实施。


## 2026-12-08 ModMenu 2.0.0 修复旧版对比的前四项输入回归

- 基线9477a53，用户要求先修复四项已复现回归，并解释第五项供其游戏内验证。个人release/upload_steam.py保留，未读取/暂存。修改前确认ModMenu/QoL源码产物、发行与游戏DLL一致，相关声明和SDK README一致；构建禁用TE2StageGameMod，保留发行与游戏资源。仅修改ModMenu运行逻辑，QoL源码/配置/动作身份及DLL不变，沿用2.0.0。
- 慢按模拟轴：物理手势以0.5进入、0.35退出，在InputRouteCore按键保持状态上应用同一迟滞，避免0.35先阻断、0.5再产生Down造成整次输入丢失。未到按下阈值的连续值按确定性优先级交给单个预览动作，已有归属/取消保护优先。移除绑定后的物理探测沿用绑定方向归一化，签名空闲端点不会被当作持续按住。
- 原生UI确认消费：ReadNative在返回前按实际原生映射建立每玩家物理输入占用，默认原生按钮/轴/鼠标指针及后来出现的自定义动作不能再用同次输入。占用跨焦点/页面/绑定变动保留到松开当帧结束，新物理按键才恢复；不影响其他物理键或另一玩家手柄。原有tap/hold伴随读取继续使用自定义动作既有归属，不反向取消其长按。没有占用的HUD原生UI/导航输入保留回退，修复只有ModMenu或QoL未接管时吞原生UI。
- 录入已按住的LT/RT：KeyboardRuntime.Tick在编辑前按设备记录静止样本，Edit和录入复用此前样本，不把Edit瞬间的按下值当作静止值；无历史且原生轮询活跃时先等中立，松开不录成反向轴。部分按下值不作为新静止位置；样本仅在内存中保存，元素名称按连接分类一次，断开清理、Shutdown清空，不写原生校准或个人配置。冲突Retry及首次松开保护保留，无业务回调/执行反馈。
- 验证：ModMenu及SDK Release构建零警告零错误。Input393、routing202、capture168、storage17、migration/SDK106、declaration30、controller-ui40共956项相关检查通过。新正式ParityRegressionChecks覆盖模拟轴正负方向/三种逻辑类型完整轨迹、键盘/鼠标/手柄实际映射确认后同键别名/轴/指针/新动作/按住/松开/新按键、原生UI回退、同屏独立，以及LT/RT的0/-1/+1静止值、有/无历史与Edit前已持按/部分按下矩阵；正式DLL IL确认Runtime确实在Edit前采样。x86真实游戏/Harmony的17个路由/制作目标及原版保存拦截发现通过。
- 再次运行work/TE2_ModMenu/parity-audit，与52121da相同输入轨迹对比，慢轴、HUD确认穿透、无QoL原生UI被吞、持按扳机误录四项差异全部消失，仅预置请求一项保留。脚手架使用引擎边界替身，结果不等于Unity/真手柄实机验证，不调用真实存档写入。
- 第五项已定位实际原生来源：PlayerStatsHUD.OnStatsHUDClicked调用Player.RequestToOpenInventory设置m_bInventoryRequested；下一次ProcessShowSelfMenu先读取并清除该标志，经过CheckInputEnabled、pending/dialog/HUD/pause、已有菜单/容器/交互等原生保护后，可在没有Open Ingame Menu按下的情况下打开自己的档案页。此前审计只验证标志通道存在，未执行完整Unity流程，不能把全部程序请求都认定成串键。正常点角色状态栏本来就应开随身菜单；需要用户检查HUD/物品提示操作是否意外触发状态栏回调/请求，不能为等价而无条件删除合法请求。本轮不改该通道。

- 安装完成：最终再次确认游戏退出，只同步ModMenu DLL及SDK README两份文件至release/steam和游戏，并逐字节核对。15份个人CFG/绑定、全部游戏声明、原版GlobalSave/自动Backup和QoL DLL安装前后逐字节一致；工作台标记default=0/recommended=80保持。只更新对应mock条目的updated，未改变订阅选择。未启动/结束游戏、未上传或推送。第五项保留正常状态栏打开档案的请求，等待用户按说明实测。


## 2026-12-08 ModMenu 2.0.0 HUD左摇杆移动与原生导航隔离

- 基线a07d94b，用户反馈手柄聚焦背包HUD时左摇杆同时移动人物和物品焦点，并询问是否删一个activeIn即可。根因是上一轮恢复未接管的原生HUD UI输入后，RewiredStandaloneInputModule.GetRawMoveVector也通过UIHorizontal/UIVertical读取与Move_Horizontal/Move_Vertical重合的手柄轴；QoL自身HUD浏览仍只读右摇杆和HUD_CycleLeft/Right。JSON中的activeIn只约束自定义动作，删game.hud不会阻止这条原生UI导航通道，反而可能禁用已有查看/使用动作。
- 本轮仅在ModMenu路由处理：game.hud内按当前启用原生映射的实际设备/轴元素识别人物移动轴，从UI横纵导航及下划线别名中排除这些物理来源；保留人物移动、右摇杆/肩键浏览、其他十字键与键盘输入。剩余UI来源按方向组合，按帧生成一致轴值和正负按钮状态，避免左摇杆与十字键方向相反时原生聚合值吞掉合法导航；显式原生UI消费也不占用被保留给人物移动的轴。普通面板、暂停、地图不套用HUD限制。没有QoL可用性注册或执行反馈，也不改原生映射文件。
- 修改前源码产物/发行/游戏ModMenu与QoL DLL、相关声明及SDK说明一致，保留用户资源；沿用ModMenu2.0.0，不改QoL DLL/JSON、任何activeIn、已有改键或配置值。release/upload_steam.py个人改动未读取/暂存。SDK和累计changenote同步说明。
- 验证：Release构建零警告零错误，Input393/routing224/capture168/storage17/controller-ui40共842项相关检查通过。新增22项覆盖左右轴/正负方向/四个原生UI轴名、右摇杆/肩键、十字键和键盘与左摇杆同时操作、确认回退及消费、其他页面导航；实际游戏IL确认原生UI同时读GetAxisRaw和正负GetButtonDown。x86真实游戏/Harmony发现17个路由/制作目标及原版保存拦截通过。旧版52121da对比仍只剩第五项预置请求，前四项未回退。未进行Unity/真实手柄实测。
- 安装：确认游戏退出，只同步ModMenu DLL及SDK README两份文件至发行目录和游戏，字节一致。15份个人CFG/绑定、全部声明、原版GlobalSave/自动Backup及QoL DLL安装前后逐字节一致；工作台recommended=80/default=0。只更新对应mock条目的updated，不改订阅选择；未启动/结束游戏、未上传/推送。

## 2026-12-08 ModMenu 2.0.0 / QoL 1.46.0 nativeInputs统一管理

- 基线6a37f05，用户明确授权原生输入放在actions同级nativeInputs，由ModMenu统一管理；QoL仅声明调整范围，继续轮询/业务判断，不新增可用性回调、执行结果反馈或反复分配输入。持续同一输入重构，不升版本。开始仅release/upload_steam.py个人账号改动，未读取内容、暂存或覆盖。
- 新NativeInputRules集中管理33条来源/原生自动接收/快捷键优先规则；Manifest严格解析每项id和activeIn，支持native-only及空数组禁用，拒绝未知/重复ID、无效区域和额外字段。目录与actions共用区域命名，不创建原生改键记录或第二份绑定。加载自动安装声明，按已有生命周期Running状态生效；同一路由多个启用模组声明取交集，交集为空诊断，停用恢复其他声明/基础规则。
- InputRouting按实际设备/启用映射识别物理来源，从输入合成前过滤，统一字符串/整数按钮、正负按钮、轴、ReadNative、两个ReadRightStick重载和旧GetActionInput/GetButtonExcept映射读取。移除HUD专用导航分支，原生自动接收范围也集中在规则目录。右杆浏览独立通道，保留场景进入HUD的连续浏览；不在当前范围的轮询不能取消其他范围的同一右杆读取。
- 生命周期变动只刷新绑定缓存，不清空物理归属；原生UI消费的物理探测在原UI映射禁用/移除后仍跟踪原硬件至松开，逻辑取值则严格尊重map.enabled，防止场景同键穿透。声明恢复或切页时仍按住的输入必须先释放；来源重合/反方向时保留其他合法来源。无模组声明时保留基础原生回退。
- QoL C#和DLL未变，只在JSON新增ui.navigate.leftStick声明，排除game.hud原生左杆导航；移动人物、右杆/肩键浏览、十字键及键盘导航各按原有范围处理。SDK增加完整33条目录、严格格式、查询API、合并/启停/松键说明及示例。现有settings/actions/本地化/迁移逐结构比较与6a37f05完全一致，仅新增nativeInputs；工作台标记default=0/recommended=80保留，所有已有动作ID/page/个人键位不变。
- 验证：ModMenu、QoL和SDK示例Release零警告零错误（TE2StageGameMod=false）。Input393、routing224、capture168、storage17、native policy31、native declaration/lifecycle61、migration/SDK106、declaration30、controller-ui40，以及QoL tooltip100/inventory-controller121，共1291项相关检查通过。新增检查覆盖交集/启停、来源合成、两个右杆重载/轮询顺序/连续入口、旧映射API、CFG未知项保留及正式DLL接线；真实游戏/Harmony x86发现17个路由/制作目标及原版保存拦截通过。没有执行Unity detour、真实存档写入或真手柄测试。
- 旧版52121da隔离对比仍只剩第五项预置m_bInventoryRequested请求差异，前四项已修复行为未回退。正常状态栏点击打开档案的请求保留，本轮未修改该业务通道；不可把这次验证称为完整实机等价。
- 安装：再次确认游戏已退出，先比对发行/游戏资源相对6a37f05无额外手改，再仅更新ModMenu DLL、SDK README、SDK示例JSON及QoL JSON共4份文件；正式源码/发行/游戏逐字节一致。安装前后13份受保护文件（个人CFG/绑定、无关声明、GlobalSave/自动Backup及QoL DLL）逐字节一致。只更新对应ModMenu/QoL mock条目的updated，订阅选择不变；没有重写配置、启动/结束游戏、上传或推送。当前安装2.0.0/1.46.0，仍需Unity实测HUD左杆只移动人物、Dpad/右杆导航，以及绑键/切页/模组启停后首次松键恢复。

## 2026-12-08 QoL 1.46.0 移除背包HUD原生方向连接

- 基线be4eaea，用户要求清除HUD格子的原生方向连接，保留右摇杆/LB/RB轮询，删除QoL用于屏蔽HUD左杆的nativeInputs，其他界面和既有配置保持。连续完善输入重构，QoL1.46.0、ModMenu2.0.0不递增。开始仅release/upload_steam.py个人改动，未读取内容/暂存/覆盖；构建前两模组DLL及本轮涉及QoL声明/SDK说明三方一致，工作台标记default=0/recommended=80。
- 新HudSlotNavigation在BackpackHud.Adjust中于6格返回之前清理HUD普通格、隐藏/扩容克隆及独立手持位，保留Explicit模式但四向引用全部为空，防止Automatic重新找邻居，也避免None改变T17Button指针处理。移除HUD的WireNavigation调用，几何缓存名称改为LayoutSlots/InvalidateLayout；右摇杆、LB/RB、焦点及物品业务代码完全未改。原生十字键/键盘也不能通过这些HUD格子连接切换焦点，此变化已在前一轮分析明确，保留独立肩键/鼠标/物品快捷键。
- NativeInventoryState只新增CaptureNavigation，以保存格子根之外手持位及新格子的初始导航，不覆盖已有快照；原有恢复/同屏复制流程自动恢复这些引用。6格HUD同样清理原生连接；6格打开页面的背包面板不接入此逻辑。未修改InventoryPaging/StorageNavigation/UiFactory及其他页面导航。
- QoL JSON仅删除原有单条nativeInputs声明，逐结构核对其余settings/actions/本地化/迁移与be4eaea完全一致。ModMenu通用原生路由、DLL和SDK示例保留，仅修订SDK说明，区分QoL自身HUD选择与通用声明示例。累计QoL changenote合并HUD左杆不再同时切换物品，保留全部既有未上传记录。
- 验证：QoL Release零警告零错误，关闭TE2StageGameMod以免发行重建覆盖手改文件。新生产HUD清理/快照行为24项、既有生产同屏快照/容量/刷新/复制/布局1163项、控制器导航/手势/正式DLL接线125项、物品提示业务100项、ModMenu声明加载/生命周期61项、通用native policy31项，共1504项相关检查通过。新增6/12/18格检查覆盖隐藏克隆、根之外手持位、重复清理、不污染原快照、复制前恢复/复制后清理及无关格子不变；IL确认右杆/肩键直接计算并FocusUi，打开页面背包仍接原生方向连接。未启动Unity或进行真手柄测试。
- 发行准备：只更新release/steam中的QoL DLL、QoL JSON和ModMenu SDK README三份文件，源码/发行逐字节一致，仅对应两项mock updated变化。安装保护元数据位于忽略的work/TE2_Qol/hud-navigation/install-state.json，仅保存本轮3份游戏目标的大小/修改时间，不包含个人配置或备份。准备时游戏仍运行（38100），未写游戏文件，未启动/结束游戏。用户已收到退出提示；退出后运行python work/TE2_Qol/hud-navigation/install.py --install，重新校验游戏未运行、目标无新编辑，再仅安装上述3份文件，并逐字节保护CFG/绑定、无关声明、GlobalSave/自动Backup和ModMenu DLL。未上传或推送。

- 安装完成（用户回复已退出后）：确认游戏进程关闭，目标文件大小/修改时间及原有JSON/SDK内容与准备时基线一致，没有额外手动修改。由发行目录只安装QoL DLL、QoL JSON及SDK README三份文件，正式源码/发行/游戏逐字节一致。安装前后14份受保护文件（个人CFG/改键、无关声明、GlobalSave/自动Backup及ModMenu DLL）逐字节一致，工作台default=0/recommended=80保留。未启动/结束游戏、上传或推送；代码提交5d8cf9c已安装，仍需游戏内验证HUD左杆只移动人物、右杆/LB/RB浏览及鼠标/手持位操作。

## 2026-12-08 ModMenu 2.0.0 / QoL 1.46.0 输入采样与分配优化

- 基线4df308c，用户明确授权按性能审计优化并前后比较，保持输入逻辑、优先级、消费、松键保护和所有个人改键/手改配置。开始只有release/upload_steam.py个人账号改动，未读取内容/暂存/覆盖。构建前两模组DLL、两个声明及SDK说明源码/发行/游戏一致；更新QoL说明前另行确认其三方一致。持续当前输入重构版本，不递增，不写个人CFG、不上传或推送。
- InputRouting每次独立查询只执行一次新的鼠标命中，区域/Common/NativeAllowed共用这个查询的目标；没有整帧冻结指针命中，因此同帧出现/移动HUD、提示或文本焦点仍立即可见。FilterButton复用已准备的State，不再为检查过滤结果第二次Prepare。GamerFor按原版GetAllGamers已有数组逆序查找本地玩家，避开GetLocalGamers每调用一次新建数组，同时保持加入/离开即时可见，不建立陈旧玩家缓存。
- 只对原生动作的原始Down/Held/Up按玩家/动作/正负/帧/区域纪元缓存；每次仍运行消费、范围和手势判断，不缓存最终交付结果。别名/菜单快捷键使用静态目录并共享原始采样，避免重复查询自身；原生getter传入的当前原始值若不同立即使样本失效，映射类别应用及实际重建也主动失效，生命周期保留物理租约及现有松键保护。范围策略及优先级没有变化。
- Candidate池、临时held/down字典、当前物理键集合和回收列表复用；物理键字符串、StoreId及原生方向路由名称缓存，过滤器作用范围使用枚举字典键，减少逐帧字符串/闭包/集合创建。旧绑定探针改为可复用记录，只在输入中立、首个松开保护帧结束且没有自定义归属或原生租约后回收，随后清除其废弃手势；原有按住期间改键/解绑和释放消费不变。ExternalBindings.Tick直接使用已登记动作，不再Substring再拼接查询动作。
- QoL临时HudUseTrace默认关闭（内部开发开关，不新增CFG），正常不遍历手柄全部按钮或生成输入诊断文本。将原来混在诊断字符串参数中的TryUse调用拆出，确保诊断关闭时仍正常使用物品；原有业务手势/轮询/确认/丢弃、右杆与LB/RB焦点代码不改。更新QoL说明及两个模组累计最新changenote，保留之前全部未上传改动。
- 前后对照：tests/TE2_ModMenu/Input/Performance/compare.py从Git读取4df308c生产源码和固定检查边界，构建隔离前后版本于忽略的work/TE2_ModMenu/input-performance。720帧、两玩家、7个自定义动作，包含0.2/0.4/0.6/0.8模拟轴、焦点/提示/暂停切换、失焦、改键、声明范围改变、同帧确认消费后退回场景，共56260条状态/按钮/轴输出逐字节完全一致。脚本可重复运行，差异即失败，不读取个人CFG或启动Unity。
- 性能计数为固定每帧40次空闲查询、7动作的.NET引擎边界替身：键鼠射线280→40次/帧；普通按钮附加读取120→3、返回别名600→12、手柄场景交互含快捷键720→18次/帧；查询路径玩家数组400→0。键鼠普通查询分配39944→4048字节/测试帧；其余7动作场景分配下降约72%–93%。60次中立改键后探针60→1。还检查0/24动作规模。分配数字仅属于该测试宿主，不能冒充Unity/Mono分配、FPS或实机耗时。
- 正式检查：Input393、routing224、capture168、storage17、native policy31、性能/同帧失效18、native declaration/lifecycle61、migration/SDK106、declaration30、controller-ui40、QoL tooltip101、inventory-controller125，共1314项相关检查通过。新增覆盖原生同帧值变动、同鼠标位置出现新HUD/提示、文本焦点切换、映射更新、本地玩家变化及退休探针完整释放保护。ModMenu/QoL/SDK示例Release零警告零错误；真实游戏/Harmony x86发现17个路由/制作目标和原版保存拦截通过，没有执行Unity detour或真实存档写入。未进行真手柄/FPS实测；第五项预置m_bInventoryRequested业务通道仍保持正常来源，不在本轮修改范围。
- 安装：工作开始游戏运行（14992），验证结束再次检查已退出，未启动或结束进程。只更新ModMenu DLL、QoL DLL和QoL README三份文件，源码/发行/游戏逐字节一致；24份受保护的个人CFG/改键、全部modmenu声明、无关模组DLL/资源及GlobalSave/自动Backup安装前后逐字节一致。两个声明没有任何修改，QoL仍无HUD左杆nativeInputs覆盖，工作台标记default=0/recommended=80。只更新对应两项mock updated，保留订阅选择，未上传/推送。

- 最终复核诊断关闭路径：保留原来业务前每玩家每帧一次的UseBackpackConsumable状态采样，硬件全按钮扫描与诊断文本仍仅在开发开关开启时执行；诊断字符串参数中原有UI_Drop读取移到正常路径，保留其消费效果。TryUse始终由原有业务条件调用，关闭日志不跳过物品使用。Tooltip101项再次通过，并直接计数确认关闭诊断时手柄Down/Up扫描为0；最终DLL重新安装，24份保护文件仍逐字节一致。
