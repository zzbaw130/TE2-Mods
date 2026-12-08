# 项目开发规则

- 界面术语及修改范围：右侧背包面板指背包设置大于6格时打开任意界面后右侧的背包；下侧背包面板指6格时打开任意界面后下侧的背包；背包HUD指正常游戏画面的背包。随身界面统一包含档案、制作、日志；交互界面统一包含NPC档案、送礼、口袋、商店、任务等全部NPC交互子页。用户使用“随身界面”“交互界面”等集合术语时，默认要求覆盖集合内全部页面，不只修改其中一个；工作台单独称工作台，除非用户明确扩大范围。
- 自适应布局只用于大于6格的扩容背包；6格背包面板完全使用原生流程，不接入自适应面板生成、选择或导航。扩容面板按每名玩家的实际视口和面板尺寸选择左右或上下排列，因此扩容背包的方向术语按实际位置理解，不再从容量或单人/同屏人数推断；普通游戏背包HUD与打开界面的背包面板分别处理。

- 正式源码及 Codex 项目目录：D:\Escapists2Mod。先读 HANDOFF.md 和 git status，保留已有未提交工作。
- 用户手动修改的源码、发行文件和游戏安装文件都必须保留，不能只查看 git status 就假定生成目录或游戏目录没有用户修改。构建会重建 release，安装会覆盖运行文件；执行前先比较本次涉及的源码、现有发行文件与游戏目标文件，识别并合并用户修改后再构建／安装。只合并本次授权改动，不用整份旧声明覆盖用户编辑过的文件；明确的用户偏好应同步到正式源码并提交，避免下次生成回退。QoL 的“工作台/标记强度”推荐值已由用户指定为80：保持 recommended=80、default=0，原始重置跟随default，不再在JSON重复维护original；后续不得擅自删除或改回0，也不因此重写用户cfg实际值。
- 每次模组版本变动都必须形成可回退的本地Git提交：修改前确认当前基线已记录，完成本版本源码、changelog、必要文档和核心验证后，以模组名及版本号提交；不得只升DLL/发行目录而不记录源码。若开始时有历史未提交工作，先单独保存基线，再提交本次版本，避免混淆。生成产物、个人配置/日志/存档、缓存和凭据不入Git；本机上传账号保持仅工作区配置，索引中留空。仅在明确授权后推送远端，不用reset/清理覆盖未提交内容。
- 游戏目录仅作原版依赖来源和 BepInEx 运行环境；构建与上传命令本身不隐式安装 DLL，不启动/关闭游戏。用户已长期授权测试安装：每轮测试版本完成构建和相关验证后，默认将本轮涉及的游戏模组及必要运行依赖从对应 release/steam 目录安装到游戏，无需反复确认；测试不上传、不推送，除非用户另外明确授权。只更新对应模组运行文件及随包资源，不覆盖个人配置、日志、存档或无关模组；如游戏正在运行，先等待用户退出，不擅自结束进程。除该测试安装范围或另行明确授权外，不向游戏目录写文件。
- 游戏模组 Release 构建后由 src/Directory.Build.targets 自动更新 release/steam/<项目名>；TE2_Lan 构建自动附带 TE2_LanServer，服务端单独构建也更新 release/steam/TE2_Lan/TE2_LanServer，不生成同级服务端发行目录。部署模板位于 src/TE2_LanServer/Deployment，仅使用 compose.yaml 配置，不生成 .env。
- BepInEx环境只随TE2_AutoLoad发布，不恢复release/steam/BepInEx或独立BepInEx.zip。AutoLoad Release构建从cache/BepInEx_x86_5.4.21.0.zip展开固定官方环境，缺失时下载、后续复用；缓存不入Git，不从实际游戏打包配置/日志/业务插件。发布前确认AutoLoad环境完整；首次安装仍由玩家手动复制发布目录中的加载器和BepInEx，不能靠工坊订阅引导未安装BepInEx的游戏。
- release保留steam/、upload_steam.py和每个游戏模组的<模组名>_Create.vdf、<模组名>_Update.vdf。上传脚本仅为Steam服务，不构建、不打包；原TE2-All-in-One.zip仅作为既有产物保留，不自动刷新，不代表最新构建。没有Nexus目录或独立ZIP生成逻辑。
- release/upload_steam.py和release/*.vdf是应纳入Git的发布源码/公开元数据；steam和既有ZIP是生成内容。不要恢复 BAT、PowerShell 发布脚本或项目根 server/examples/scripts 目录。
- ModMenu 示例和 SDK 说明统一维护在 src/TE2_ModMenu/SDK，随其 Steam 目录发布；不另存根 examples，不保留工坊上传示例。
- tools/unity-assets 保留原版资源解析工具。cache 为可重建原版缓存；work/<模组名> 为每模组唯一工作根目录，使用固定子目录，不按时间/GUID积累副本。
- 不建立手动备份；不把个人配置、日志、缓存、存档混入发行物。Steam发布目录保留必要说明、许可与运行资源，ModMenu保留完整SDK。
- 开发mock在release/steam/workshop.mock.xml，只列普通模组，不列BepInEx环境、AutoLoad自身或独立服务器。用户可删除item或设subscribed=false来取消订阅；完整有效的空清单表示取消全部托管模组，前置环境和AutoLoad保留。测试不得把订阅数固定为四个；无关任务不改用户订阅选择。AutoLoad通过cfg的General.Source=Steam/Mock或临时TE2_AUTOLOAD_SOURCE切换来源，MockWorkshopManifest/TE2_AUTOLOAD_MOCK_MANIFEST提供本地路径；DLL不含本机源码目录。配置选择下次启动生效，不自动对真实游戏执行同步。
- 只验证本次相关构建、入口与包结构，不做 SHA256或无关大量回归；未实机验证应如实说明。
- 只修改授权功能，日常先构建所改项目，发行以对应Steam目录为准；上传仅在明确授权后执行。新增功能、独立改动或大版本改造才升级对应模组版本；同一功能在测试反馈后的连续修复、调试和完善保持现有版本号，不按修复轮次递增，仍累计更新changelog并形成独立可回退的本地Git提交。BetterKBM/KeyboardTweak/Network 已退役，相关业务在 QoL/Lan，ModMenu 的 Input/NetworkApi仍有效。
- 配置身份尽量稳定：pluginId、section/key、类型、动作id/page不随文案或普通功能更新改变，新增默认值不覆盖用户已有设置。确需结构、单位或语义变化时，使用ModMenu的独立版本化迁移计划，在Bind前执行；保留完整迁移链、已有新值优先、只显式清理废弃键，不以“未声明”批量删未知/延迟绑定/未连接手柄记录。不继续Bind旧兼容字段或按DLL升级反复重设用户键位；迁移步骤不改存档/网络/安装文件。详见src/TE2_ModMenu/SDK/README-ModMenu.txt。

- 测试按每模组一个顶层目录维护：tests/TE2_AutoLoad、TE2_ChatCheat、TE2_ModMenu、TE2_Qol、TE2_Lan、TE2_LanServer。跨模组契约/协作测试集中于tests/CrossMod；公共辅助代码在tests/Shared，不算独立测试项目。
- 同一模组内部按功能/宿主保留必要csproj或原生检查，不因新任务在tests根新增功能目录。清理失效/一次性检查前确认其依赖和用途，不用过时断言要求当前实现恢复旧行为。
- 测试入口与参数以tests/README.md为准。测试项目由tests/Directory.Build.props统一RepoRoot/GameDir，不引用游戏已安装的旧插件DLL；只检查测试构建时使用-p:BuildProjectReferences=false，并按改动选必要入口，不自动全量运行UDP/业务回归。

- 上传入口见docs/README-Release.md：python release/upload_steam.py进入交互菜单，按现有Create VDF列出模组；菜单编号支持逗号或空格多选，按选择顺序去重；也支持多个模组名与--dry-run。逐项显示Create/Update及ID，默认仅预览，只有明确选择2上传才启动SteamCMD；回车/0可退出。没有pack/init-steam/steam子命令。用户必须提供Create和Update两份VDF及各自的publishedfileid；文件或ID缺失直接报错，不生成、不补齐。--dry-run只做选择及必要ID同步；用户要求不上传时只能dry-run或模拟离线检查。
- 脚本开头STEAM_USERNAME全局变量默认空，可由用户填写账号名；优先全局变量、其次同名环境变量，均为空才询问。不得填写密码/验证码或代填真实账号；工具优先--steamcmd/STEAMCMD，其次本仓tools/steamcmd/steamcmd.exe、PATH，找不到再询问路径。选中所有VDF先完成本地检查，再仅启动一次SteamCMD，以一次+login、多个+workshop_build_item和一次+quit完成批量上传；每份Create写回的ID在结束或失败后分别同步到对应Update。单模组工作目录仍为work/<模组名>/upload，多模组固定work/CrossMod/steam-upload。SteamCMD继承Python当前终端的标准输入输出，不另开窗口；密码/Steam Guard由SteamCMD交互或缓存处理，不由Python接收或记录；VDF不含凭据，由用户维护，不自动创建模板。SteamCMD直接写回Create中的真实ID，脚本只同步到Update，不恢复旧ID或文案。
- 发布逻辑的离线检查集中tests/CrossMod/Release，所有外部进程必须模拟；修改上传逻辑不自动升级业务模组、安装游戏DLL或运行真实发布。

- Steam发布信息只在持久化VDF维护，不恢复重复填写ID/标题/介绍的命令行流程。每次生成或更新模组发行内容，必须同步更新changelog（现有对应Update VDF的changenote）：只保留最新待上传版本号，累计记录自上次成功上传以来的全部改动；多次构建/升级但未上传时，更新版本号并合并旧改动，不因再次构建、预览或上传失败而清空。确认成功上传后，下一轮以该已上传版本为基线重新累计。首次发布使用Create时也同步对应changenote。标准VDF没有语义化version字段，实际版本以DLL为准，版本号写在changenote正文，不擅自加入无效的version字段或新增重复元数据文件。
- changelog仅用简短中文，统一采用“版本号：简要改动”的格式。围绕玩家可感知的变化概括，同类修改归并，例如“优化不同分辨率下背包与工作台的显示”；不写英文对照、技术实现、验证过程或逐轮修复细节。仍累计全部未上传改动，但可合并为一句或少量简短说明，不重复列历史版本号。此规则仅针对changelog，不改变工坊description的双语要求。
- 工坊只使用Create/Update双VDF：Create包含完整首次发布信息，其publishedfileid为唯一判断依据，0选Create，非0选Update并将真实ID同步到Update。Update默认仅appid/publishedfileid/contentfolder/changenote，用户自由添加每次要更新的其他字段，省略的标题/描述/封面/可见性不提交。移除旧的自动注释、恢复注释与原文合并逻辑，不新增临时上传VDF或第三份元数据。首次上传即使后续失败但已写回ID，也同步并保留，防止重复创建；不删除Create或将真实ID重置0。
- 五个工坊模组的预览素材保存在各自src/<项目名>/preview.jpg并纳入Git，Release构建复制到模组发布根目录；Create指向发布图片，Update按需添加previewfile。根preview.jpg由Steam作为封面使用，AutoLoad不会将其同步到游戏；独立LanServer不新增工坊封面/VDF。用户提供的Create标题使用TE2 - <名称>，引用已构建的preview.jpg；脚本不补齐元数据。
- description/changenote在VDF引号内使用真实换行与Steam BBCode，上传脚本保留原文；本地旧转义兼容不代表SteamCMD已实测支持反斜杠n。按实际结果区分未上传、上传成功及网页排版验证，不能把离线解析或SteamCMD本地写回说成平台排版验证。精确生成提示词和素材规则见docs/README-Previews.md。
- 现有和后续新增工坊模组的description统一英中双语：英文先写[h1]Description[/h1]、[h1]Features[/h1]、[h1]Installation and Uninstallation[/h1]，英文结尾后空三行（四个换行符）再写中文[h1]说明[/h1]、[h1]特性[/h1]、[h1]安装与卸载[/h1]。两种语言信息对应、保持简洁，尽量覆盖实际游玩改善；不宣传SDK、协议、缓存或内部实现，不罗列开发细节。必要的前置依赖、启用方式、房主权限和安全卸载步骤应保留，不能为简洁省略首次手动安装或扩容存档收尾要求。
- 发布状态按实际结果记录：离线准备不等于已上传，私密上传也不等于公开发布或实机验证。仅上传用户明确指定的平台/包/可见性，不能把一次AutoLoad私密上传授权扩大到其他模组；成功后保留SteamCMD写回的真实ID，不回填0，不提交账号、密码或验证码。
- AutoLoad已于2026-12-04首次按私密设置上传，真实publishedfileid为3850215322，持久化在release/TE2_AutoLoad_Create.vdf，Update已同步同一ID；后续选择Update，不重复创建。ModMenu 1.14.0与QoL 1.37.0已于2026-12-06按用户当次授权更新成功，真实ID以各自VDF为准；每次成功发布基线记录在HANDOFF.md，后续changenote仅累计该基线之后的改动。SteamCMD成功不代表真实订阅启动链、网页排版或公开可见性已验证；此前授权不扩大到未指定模组、可见性或下一次上传。

- AutoLoad两个来源共用已有installed.xml/originals，不扩展运行文件；来源读取失败、Steam未登录或切换目标未下载完成时停止同步并保留原安装，不静默切换到其他来源。真实Steam初始化不得用于普通离线测试；用tests/TE2_AutoLoad --sources隔离替身验证。
- AutoLoad按包内BepInEx/patchers/TE2_AutoLoad.dll识别自身前置，在待下载/来源切换检查之前跳过整个包、记录Ignored且不登记托管；不依赖标题、工坊ID或DLL版本，不仅跳过core后安装剩余文件。可识别的自身待更新包不得阻止其他模组同步；普通包的core/patchers/config保护不放开。相关BootstrapChecks使用实际release合包和Steam替身，禁止调用真实SDK。
- AutoLoad仅递归同步包根下BepInEx/和TheEscapists2_Data/，忽略根元数据/预览图及其他目录；不按扩展名过滤运行资源，保留原有core/patchers/config等保护。旧记录超出这两个目录时，包就绪后即使更新戳不变也重新规划，只清理已有托管记录并按原记录恢复原文件，不扫描删除未托管文件。

- 源码Git远端为git@github.com:zzbaw130/TE2-Mods.git，主分支main。提交发布脚本时STEAM_USERNAME默认值保持空；本机已填写的账号名不入Git，可仅在暂存区清空该值并保留工作区配置，不设置skip-worktree来隐藏变化。

- 模组菜单声明精简约定：settings 只列公开配置项，按JSON数组先后顺序展示，不重复写original、visible、order、label、description；显示名称使用labelKey，菜单说明与cfg注释统一读取descriptionKey。内部状态用插件的menu.File.Bind沿用原section/key及类型绑定，不暴露为公开设置，不删除或重置已有cfg值。用户已确认去除重复description文本，绑定配置时从descriptionKey词条生成cfg说明注释。

- 动作声明的界面字段只维护page和activeIn：page是改键分类，activeIn是必填生效范围数组，支持全部页面选项及其细分区域；不再写contexts、scopes、handler、pollOnly、sharedInputWith。ModMenu统一处理操作区域、输入优先级、消费和松键保护，QoL只轮询并作业务判断，不注册可处理性回调或反馈执行结果以重新分配输入。动作id/page及既有个人改键保持稳定。

- 按键保存隔离：普通改键/解绑不写回原版ControllerMap及KnownActionIds。用户按键页点击默认并应用时，明确授权恢复当前玩家/当前设备全部类别和隐藏原生项的出厂映射，并重置同设备全部模组页面；其他玩家原生映射/手柄档案保留（键鼠模组配置沿用全局共享），默认在应用前是可丢弃草稿。手柄HUD上一项/下一项默认LB/RB，显式个人改键或解绑优先；不得擅自回退默认未绑定。

- 原生输入范围声明放在与actions同级的nativeInputs中，每项只写框架路由id和activeIn（空数组表示禁用）；ModMenu负责目录、实际来源解析、范围合并、原生自动接收、消费及松键保护。模组仅声明需要调整的范围并保留轮询/业务判断，不新增输入可用性回调或执行结果反馈。同一路由的启用模组声明取交集，停用恢复基础/其他模组规则；不创建第二套原生绑定或改写既有动作id/page/CFG身份。

- QoL背包HUD焦点仅由右摇杆与LB/RB轮询计算并设置，普通格（含隐藏克隆）和手持位保留Explicit导航模式但清空四向连接，不再为HUD生成原生方向导航，也不再用QoL的nativeInputs屏蔽HUD左摇杆。随身/交互背包面板、工作台等其他界面的连接保持；停用或同屏复制前恢复原始导航，包括格子根节点之外的手持位。

- 输入性能优化保持优先级、消费和松键保护：每次独立查询重新确认鼠标最上层命中，仅在查询内部复用区域/焦点，不将鼠标命中盲目缓存整帧；原生按下/保持/松开只共享原始采样，不缓存消费后的交付结果，映射/区域/配置变化须失效。候选/临时集合复用，旧物理键探针只在松键及其保护帧结束后回收。临时HUD输入诊断默认关闭，不逐帧扫描全部手柄按钮；物品使用/丢弃不得放在诊断开关内。
