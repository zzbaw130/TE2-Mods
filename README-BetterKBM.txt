TE2_BetterKBM 1.1.0 —— 键鼠体验优化

依赖BepInEx5.4.21 x86及TE2_ModMenu>=1.3.0，不依赖TE2_Qol；不要同时安装旧te2_KeyboardTweak。解压对应zip至游戏目录，压缩包保留BepInEx顶层。

地图：保留中键固定单个NPC名称，R切换全部NPC名称，G切换地图图标名称；地图提示读取当前改键。鼠标缩放步长默认/推荐0.4，键盘/手柄保持原速。鼠标缩放读取ModMenu的原生ZoomIn/ZoomOut动作，不硬编码滚轮，不新增鼠标缩放改键行。
物品：HUD右键按下立即开始原生丢弃累计/动画，小于200ms松开只使用可直接使用的消耗品，长按丢弃；物品栏菜单支持改绑的主操作和丢弃。原生InventoryItem/Player/Item接口及RPC处理实际物品操作，原生格子和QoL扩展格子均适用。
随身页：档案快捷键可从制作/日志切换档案，档案页再次按下关闭，使用映射动作而非固定Q。随身移动配置也由BetterKBM管理，默认/推荐开，原版预设关；保留暂停、对话、失焦、输入文字等限制。

配置：本模组各自提供TE2_BetterKBM.modmenu.json；实际值BepInEx/config/TE2_BetterKBM.cfg，键位仍统一存TE2_ModMenu.bindings.cfg。首次导入原QoL中的地图缩放步长；未完成上一版迁移则先使用原ModMenu值，再兼容旧KeyboardTweak。自己已有值优先，旧文件保留。
地图名称和物品操作的旧键位逐项迁移，保留未绑定和修饰键，不重置其他模组配置。
QoL未安装时不使用扩容布局；安装时通过可选委托适配智能存放的背包右键屏蔽，且标准点击和合成点击共用一次过滤链，防止重复转移。

构建：dotnet build src/TE2_BetterKBM/TE2_BetterKBM.csproj -c Release。所有插件目标net35，C#7.3，Private=false的游戏/框架引用。

1.1.0新增：地图中使用游戏界面的原生“标记”键（沿用其改绑），松开时在鼠标指向地块放置原版红叉。指向自己的红叉图标或名称再次标记则取消。每玩家一个标记，新位置替换旧位置，合作联机通过原版TagManager RPC同步给其他人。标记可出现在当前查看的楼层，无需走到该位置；未改变原版地面标记或对战可见性规则。
“随身界面允许移动”首次从QoL导入当前值，BetterKBM已有值优先，旧文件保留。
