TE2_AutoLoad 0.2.2 — Steam订阅 / 本地mock来源切换

用途
在BepInEx枚举普通插件之前同步所选来源，正常用户启动游戏时生效。不自动启动/关闭游戏，不在运行中热替换已加载DLL。
正式安装位置：BepInEx/patchers/TE2_AutoLoad.dll。构建和发行只写源码release，不手动安装。

前置发布与安装
release/steam/TE2_AutoLoad直接包含BepInEx 5.4.21 x86环境：winhttp.dll、doorstop_config.ini、BepInEx/core与AutoLoad的patchers DLL。release/steam不再单独保留BepInEx包；此前保留的TE2-All-in-One.zip包含同一套前置，但上传脚本不再更新该ZIP，应以Steam发布目录为准。
首次使用由玩家将AutoLoad发布目录内的winhttp.dll、doorstop_config.ini和BepInEx复制到游戏根目录（不要再套一层TE2_AutoLoad目录），随后正常启动。只订阅工坊AutoLoad条目不会让原版游戏自动具备BepInEx；前置仍需先手动安装，AutoLoad不会同步或覆盖自身/core。
Release构建从cache/BepInEx_x86_5.4.21.0.zip展开环境；缓存缺失时下载固定官方包，后续复用。离线准备方法见README-Release.md，不从当前游戏复制个人配置或其他插件。

来源配置
BepInEx/config/TE2_AutoLoad.cfg：

[General]
Enabled = true
Source = Steam
MockWorkshopManifest =

新安装默认Steam，DLL不包含D盘源码目录或其他本机mock路径。
旧cfg若已明确配置MockWorkshopManifest但还没有Source，则首次升级保持Mock，避免突然切换原有开发环境。
Source也可以明确改成Steam或Mock；留着mock路径不会覆盖已明确选择的Steam模式。

正式Steam
Source = Steam

真实Steam没有一份可替换的订阅XML。此模式直接通过游戏自带CSteamworks/steam_api SDK读取当前用户的订阅ID、安装目录、更新戳和下载状态，不扫描目录猜订阅，不依赖手工导出的XML或ACF。
只在Steam已登录且AppID为641990时接受订阅快照；发现列表变化、SDK失败或离线时停止本次同步，不把错误当成全部取消订阅。已安装文件继续保留，不自动退回mock。
只识别包含BepInEx或TheEscapists2_Data的包，并且只递归同步包根下这两个目录，保持相对路径；普通地图不复制。根目录的JSON、预览图、说明及其他目录均忽略。按目录筛选而非文件扩展名，模组目录内必要的modmenu.json、图片及其他运行资源正常同步。
环境core、加载器patchers、配置和AutoLoad数据仍受保护，AutoLoad自身及BepInEx前置仍手动安装，不订阅它们来覆盖自己。
工坊订阅列表可以保留AutoLoad条目。发现包内含BepInEx/patchers/TE2_AutoLoad.dll时，整包跳过并记录Ignored日志，不复制环境、自身DLL或包内其他文件，也不加入installed.xml。识别不依赖标题、工坊ID、数字目录或DLL版本；Mock若误列同样的普通mod包也适用。
若该前置包正在更新但本地仍有上述文件，也在检查待下载项目之前跳过，不阻止普通模组同步或来源切换。普通模组试图写core、其他patchers或config仍会拒绝，不因这次修复放开保护。
只订阅AutoLoad而取消其他模组时，其他模组仍正常卸载并恢复原文件；取消AutoLoad订阅也不会移除手动安装的环境和前置。AutoLoad及环境更新仍需手动安装新版，不能靠自身同步覆盖正在使用的加载器。
升级后，已就绪的包即使更新戳不变，也会清理旧installed.xml中记录的这两个目录之外的托管文件；原先存在的文件按原恢复记录还原。没有托管记录的文件不扫描、不删除；下载未完成时仍保留旧安装。
仍在下载或需要更新的同来源包保留已安装版本；切换来源时若目标还有未就绪项目，先保留整套旧安装，待下次正常启动重试。不会在游戏中途再装DLL。

本地mock开发
例如把同一份cfg改为：

Source = Mock
MockWorkshopManifest = D:/Escapists2Mod/release/steam/workshop.mock.xml

该路径只是开发者自己的cfg配置，不是DLL默认值。相对路径按游戏根目录解析；XML的folder按XML所在目录解析。
mock继续使用schema=1/complete=true、subscribed/installed/needsUpdate/updated；它是完整来源快照，未列出的旧托管文件会按清单卸载，不是叠加Steam后再单独覆盖一个模组。
清单只列普通模组，不列随前置安装的BepInEx环境、AutoLoad自身或独立服务器；包内的BepInEx目录仍是正常运行内容，与名为BepInEx的环境条目不同。
直接删除某个item与把该项subscribed改为false一样，都会在下次启动时卸载其托管文件并恢复被覆盖的原文件；其余条目和release里的源包保留，不要求手动改updated。个人配置和未托管文件保留。
要取消全部托管模组，保留有效空清单：<workshop schema="1" complete="true" />。不要删除XML文件或破坏其格式；文件缺失、损坏或complete不为true表示来源不可用，会停止同步而不是卸载。前置环境和AutoLoad不在托管清单，始终保留。
改好Source并重启游戏即可切换；结束开发后把Source改回Steam。mock订阅选择由开发者维护，测试接受任意订阅数，包括零个。

临时环境变量覆盖（不改持久cfg）
TE2_AUTOLOAD_SOURCE=Mock
TE2_AUTOLOAD_MOCK_MANIFEST=D:/Escapists2Mod/release/steam/workshop.mock.xml

也可TE2_AUTOLOAD_SOURCE=Steam临时使用正式来源。变量只影响当前继承该环境的游戏进程，不保存到cfg；删除临时变量后回到cfg选择。
注意：从已经运行的Steam客户端点击启动，游戏通常继承Steam进程的环境，而非当前PowerShell环境。普通开发切换优先改cfg；自动化启动时确保游戏确实继承变量，不要仅修改终端变量后就假定Steam客户端会传递它们。

安装状态与恢复
两个来源共用原有BepInEx/TE2_AutoLoad/installed.xml和originals恢复映射，不建立两份互相覆盖的安装记录。
内部安装ID区分steam与mock（mock也包含清单位置），切换时即便公开ID/更新时间相同也会按所选来源更新；从另一来源切过来不会把上一个模组版本再当原文件备份。
最初覆盖前已有文件的恢复机制保持不变；取消托管后恢复最初原文件，原先不存在的文件删除。不触碰个人cfg、日志、存档。不要手动删除installed.xml/originals。
不新增运行文件、存档字段或业务联机协议；Steam快照仅在内存中归一化，日志复用BepInEx。

早期Steam读取边界
预加载阶段尚不能加载Unity/游戏程序集，因此Windows适配器只读取游戏既有的32位原生SDK。若已有Steam会话则借用；否则临时初始化读取，并仅关闭自己创建的会话，随后由原版SteamManager正常初始化。不会调用RestartAppIfNecessary、创建steam_appid.txt或发起下载。
本轮用真实游戏程序集核对原生入口/ABI，但没有初始化真实Steam会话或启动游戏；此早期初始化和实际工坊下载/取消订阅效果仍需首次实机验证。当前适配器只支持Windows版现有SDK，其他平台会停止同步并保留已装文件。

开发与验证
在D:\Escapists2Mod：
  dotnet build src/TE2_AutoLoad/TE2_AutoLoad.csproj -c Release
  dotnet build tests/TE2_AutoLoad/AutoLoadChecks.csproj -c Release -p:BuildProjectReferences=false
  dotnet run --project tests/TE2_AutoLoad -c Release --no-build -- --sources
  dotnet run --project tests/TE2_AutoLoad -c Release --no-build -- --release-paths
  dotnet run --project tests/TE2_AutoLoad -c Release --no-build -- unused D:/Escapists2Mod/src/TE2_AutoLoad/bin/Release/TE2_AutoLoad.dll

--sources使用隔离Steam替身，覆盖模式/临时覆盖、旧配置、下载状态、切换、失败保护、原文件恢复及实际SDK入口核对；不会调用真实Steam。--release-paths只安装到work/TE2_AutoLoad/checks模拟游戏。
针对检查：61项来源/切换检查通过，包含真实AutoLoad合包放入数字工坊目录后与普通模组共同订阅、自身更新/待下载、来源切换、取消普通订阅和只保留自身订阅、名称误判及保护检查。其余入口覆盖mock来源、目录白名单、运行资源保留和旧记录迁移。所有同步写入隔离目录；未启动游戏、未初始化真实Steam、未同步真实目录、未改真实cfg或Steam订阅，也未进行平台上传。
