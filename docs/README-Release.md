# Steam 工坊上传

`release/upload_steam.py` 负责上传选中的一个或多个模组，使用 Python 3.8+ 标准库；不构建、不打包、不生成或补齐 VDF、不安装游戏文件。

先构建需要发布的项目，例如 `dotnet build src/TE2_Qol/TE2_Qol.csproj -c Release`，成品自动更新 `release/steam/TE2_Qol`。构建 TE2_Lan 时自动将独立服务器和 Docker 部署文件合入 `release/steam/TE2_Lan/TE2_LanServer`，不单独上传。ModMenu 的 SDK 随其目录发布。

`release/TE2-All-in-One.zip` 是此前保留的整合包，上传脚本不会生成或刷新它，不能据此判断最新构建内容。

## 提供 Create / Update VDF

用户手动维护两份公开配置，例如：

- `release/TE2_AutoLoad_Create.vdf`：完整首次发布信息，包含 appid、publishedfileid、contentfolder、title、description、previewfile、visibility 和 changenote。
- `release/TE2_AutoLoad_Update.vdf`：后续需要提交的字段。

两份文件都必须存在，并且各包含一个有效的 `publishedfileid`；缺失文件或 ID 直接报错，不创建、不补齐。文件里的内容目录等发布字段由用户填写正确，交给 SteamCMD 处理。

```powershell
# 交互式选择模组与操作，默认仅预览
python release/upload_steam.py
# 指定模组仅做离线检查，跳过所有交互提示
python release/upload_steam.py TE2_AutoLoad TE2_Qol --dry-run
# 也可指定模组和工具，仍需在菜单选择2才上传
python release/upload_steam.py TE2_AutoLoad --steamcmd D:/Escapists2Mod/tools/steamcmd/steamcmd.exe
```

无参数进入交互菜单，按现有 `TE2_*_Create.vdf` 列出模组；编号可用逗号或空格多选，例如 `1,2,4` 或 `1 2 4`，重复编号自动去重并保持选择顺序。逐项显示本次首次创建/更新、VDF路径和ID，再选择 `1 仅预览`（默认）、`2 上传` 或 `0 取消`。无Create文件时报错；编号或操作输入无效会重试，回车/0可退出模组选择，Ctrl+C或输入结束可取消。`--dry-run`只选择和同步必要ID，不提示上传或登录。不保留 pack、init-steam 或平台子命令。

Create 的 ID 为 0 时提交 Create；非 0 时提交 Update，并仅将 Create 的 ID 同步到 Update。首次上传后，SteamCMD 把真实 ID 写回 Create，脚本再同步到 Update；即使后续上传失败也保留已写回的 ID，避免重复创建。不要删除 Create 或将真实 ID 重置为 0。

普通内容更新可使用以下 Update，不包含标题、描述、封面或可见性：

```text
"workshopitem"
{
  "appid" "641990"
  "publishedfileid" "3850215322"
  "contentfolder" "D:/Escapists2Mod/release/steam/TE2_AutoLoad"
  "changenote" "本次更新说明"
}
```

需要修改页面时在 Update 加入 title、description、previewfile 或 visibility；要保留网页值就省略对应字段，不要填空字符串。每次更新发行内容都要更新changelog，统一维护在对应Update VDF的changenote：正文仅列最新待上传版本号，合并自上次成功上传以来的全部改动。连续修改多个版本但尚未上传时保留先前改动，只替换版本标题并追加/归并说明；构建、预览和失败上传不清空。确认成功上传后的下一轮才重新累计；首次发布选中Create时也同步其changenote。脚本不复制其他字段、不自动注释、不生成临时VDF。标准VDF没有独立语义化version字段，版本号写在changenote正文并与DLL一致，不新增重复元数据文件。

changelog统一采用“版本号：简要改动”，只写简短中文，概括玩家感知的变化；同类改动合并，不写英文对照、实现细节、测试过程或逐轮修复记录。例如：`1.33.9：优化不同分辨率下背包与工作台的显示。` 未上传改动仍全部归并保留，仅列最新版本号；工坊description继续按既有双语规则维护。

## 素材与双语描述

预览图在 `src/<项目名>/preview.jpg`，Release 构建复制到 Steam 包根目录，由 VDF 的 previewfile 引用。素材规则见 [预览图说明](README-Previews.md)。

description 统一英文在前：`[h1]Description[/h1]`、`[h1]Features[/h1]`、`[h1]Installation and Uninstallation[/h1]`；英文结束后空三行（四个换行符），再写中文 `[h1]说明[/h1]`、`[h1]特性[/h1]`、`[h1]安装与卸载[/h1]`。内容简洁、信息对应，介绍实际游玩改善及必要安装/卸载步骤，不罗列内部实现。

用 UTF-8 保存，在 description/changenote 引号内直接写真实换行，使用 Steam BBCode；不要依赖字面量反斜杠 n。脚本保留用户的多行文本、注释及 BOM/CRLF，只替换必要的 Update ID。首次 AutoLoad 上传已接受中文和真实换行，网页最终排版仍待作者查看。

AutoLoad 发布目录包含 BepInEx 5.4.21 x86 环境及自身前置。玩家首次手动复制其 winhttp.dll、doorstop_config.ini 和 BepInEx 到游戏根目录后，才可在启动时同步其他订阅模组；只订阅 AutoLoad 不会给原版游戏安装环境。AutoLoad 会识别并跳过自己的整包，自身和环境更新仍需手动安装。

## 登录与验证状态

脚本最开头提供可配置的账号名（默认留空）：

```python
STEAM_USERNAME = "你的Steam账号名"
```

选中上传后，账号名优先使用这个全局变量，其次读取同名环境变量，均为空才提示输入；交互输入不保存到文件。该变量只填账号名，不填密码或验证码；仓库中的默认值保持为空。

批量上传先检查全部选中VDF，再启动一次SteamCMD：一次 `+login`，按选择顺序执行多个 `+workshop_build_item <VDF>`，最后一次 `+quit`。每份Create被SteamCMD写回的ID都会同步到对应Update，失败后也保留。批量不是原子操作，结束后需检查各项结果；不自动重试。SteamCMD路径优先 --steamcmd 或 STEAMCMD，其次本仓 `tools/steamcmd/steamcmd.exe`，再从PATH查找；仍未找到才提示输入完整路径。

SteamCMD直接继承Python所在终端的标准输入、输出和错误流，不另开窗口。密码、Steam Guard及登录日志都由同一终端中的SteamCMD处理，Python不读取或记录密码/验证码，不将它们放进命令参数、VDF、源码或Git。请从终端运行脚本以便完成交互。单模组工作目录固定为 `work/<模组名>/upload`，批量固定为 `work/CrossMod/steam-upload`，不向游戏目录写入文件。

离线验证：`python -B tests/CrossMod/Release/test_release.py -v`。23 项检查全部模拟 SteamCMD，覆盖用户名配置优先级、多选分隔/去重/顺序、批量单进程单次登录/缺失VDF整体拒绝/失败后逐项同步ID、交互选择/默认预览/取消/无效输入重试、账号与工具路径提示、文件/ID缺失报错、Create/Update选择、首次写回及失败后保留ID、可选字段与多行/BOM/CRLF保留、重复准备不改字节、凭据隔离及继承终端输入输出；不打包或实际上传。

AutoLoad 于 2026-12-04 已私密上传，日志确认成功，真实 ID 为 [3850215322](https://steamcommunity.com/sharedfiles/filedetails/?id=3850215322)，两份 VDF 已保留该 ID。ModMenu 1.14.0（ID 3850261406）与 QoL 1.37.0（ID 3850262117）已于 2026-12-06 更新成功，SteamCMD 均确认提交成功。各模组后续按真实 VDF ID 选择更新，发布基线记于 HANDOFF.md；真实订阅启动链、当前网页排版和可见性尚未验证。新上传、公开可见性和其他模组发布都需用户当次授权。

参考：[SteamCMD 工坊 VDF 规范](https://partner.steamgames.com/doc/features/workshop/implementation#SteamCmd_Integration)。
