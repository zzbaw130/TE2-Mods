The Escapists 2 模组源码

项目目录：D:\Escapists2Mod。先读 AGENTS.md、HANDOFF.md。

src/      模组、独立服务器源码及构建规则
          TE2_ModMenu/SDK：随菜单模组发布的示例与说明
          TE2_LanServer/Deployment：服务端部署模板
release/  steam/：构建生成的发布目录；upload_steam.py：仅Steam上传
          <模组名>_Create.vdf、<模组名>_Update.vdf：手动维护的公开发布信息
          TE2-All-in-One.zip：此前保留的整合包，不由上传脚本生成或更新
docs/    各业务模组使用说明、独立服务端部署说明
          README-QoL-Features.md 记录当前 QoL 相比原版的功能、操作和兼容条件
tests/   按六个模组归并的检查；跨模组在CrossMod，入口见tests/README.md
tools/   dnSpy、unity-assets原版资源解析工具
cache/   可重建缓存、固定环境依赖及原游戏归档，不入Git
work/    每个模组一个可复用工作根目录，不入Git

构建指定项目：
  dotnet build src/TE2_Qol/TE2_Qol.csproj -c Release
成品自动更新 release/steam/TE2_Qol，不安装到游戏。
其他项目：TE2_ModMenu、TE2_ChatCheat、TE2_Lan、TE2_AutoLoad、TE2_LanServer。
AutoLoad构建会合入BepInEx 5.4.21 x86环境；官方ZIP缓存为cache/BepInEx_x86_5.4.21.0.zip，缺失时下载。首次安装由玩家把AutoLoad发布目录内的winhttp.dll、doorstop_config.ini和BepInEx复制到游戏根目录；只订阅工坊条目不能引导原版游戏。
ModMenu目录保留完整SDK和说明；构建TE2_Lan自动附带TE2_LanServer子目录，含app及Docker部署模板，只使用compose.yaml配置，不再生成独立ZIP。
预览图素材在src/<项目名>/preview.jpg，构建复制到Steam包根目录。双语描述规范见docs/README-Release.md。

用户准备好两份VDF后直接进入交互菜单：
  python release/upload_steam.py
按编号选择模组，支持1,2,4或1 2 4多选并自动去重，逐项显示Create/Update及ID；默认仅预览，选择2才上传，0取消。批量只启动一次SteamCMD、登录一次并顺序上传。
也可指定一个或多个模组仅做离线预览：
  python release/upload_steam.py TE2_AutoLoad TE2_Qol --dry-run
Create中的publishedfileid为0选Create，非0选Update并同步ID；其余字段由用户维护，缺失文件/ID报错，不生成或补齐、不打包。可在脚本开头配置STEAM_USERNAME="你的账号名"，优先使用该值，其次同名环境变量，均为空才提示输入；不要填写密码/验证码。SteamCMD优先--steamcmd/STEAMCMD、本仓tools/steamcmd/steamcmd.exe和PATH，未找到再询问路径。
SteamCMD与Python共用当前终端，不另开窗口；密码/Steam Guard直接交给SteamCMD，不放源码或Git。
完整说明：docs/README-Release.md。离线检查：python -B tests/CrossMod/Release/test_release.py -v。

AutoLoad新安装默认Steam；cfg可切Source=Mock并指定release/steam/workshop.mock.xml，详见docs/README-AutoLoad.txt。
源码根不保留server、examples或scripts目录。构建与上传脚本不启动/关闭游戏、不安装游戏DLL、不修改订阅。
