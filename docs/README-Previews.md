# 工坊预览图

五个工坊模组的最终图片统一存放在各自的 `src/<项目名>/preview.jpg`，是应提交 Git 的源码素材。Release 构建复制到 `release/steam/<项目名>/preview.jpg`，Create.vdf 的 `previewfile` 指向该发布文件，Update.vdf 按需添加该字段。预览图随 Steam 发布目录提供；AutoLoad 不复制根预览图到游戏目录。

使用内置 imagegen 分别生成五张图，无外部 CLI 或 API Key。生成结果目视检查标题与主题后，仅转为 JPEG（质量90），保留1254×1254原始尺寸，不裁切或重绘；每张小于1 MiB。原始PNG留在Codex默认生成目录，不在源码中另存一套。

独立 LanServer 是部署后端，不作为游戏工坊模组发布，不新增 VDF 或封面。

## 生成提示词

每次调用的完整提示词为以下公共部分，加上对应条目的 `Text (verbatim): "<title>". Central illustration: <subject>`，无输入参考图、非透明背景。

```text
Use case: ads-marketing. Create one finished square 1024x1024 Steam Workshop preview cover for a The Escapists 2 community mod. This is one tile in a coherent five-tile series: crisp carefully hand-placed pixel art, charming top-down prison-game objects, dark navy background, warm sandstone pixel frame, restrained teal and orange highlights, clean strong silhouette and high contrast readable at thumbnail size. Use a simple professionally composed game-cover layout: exact large cream pixel-letter title across the top with generous margins, one large thematic central illustration below. Pixel edges must be sharp and intentional; no photorealism, no gradients, no 3D gloss, no tiny text, no fake screenshots, no watermark, no official logos. Do not draw a grid of multiple covers. Opaque background. Only visible text is the exact requested title.
```

### TE2_AutoLoad

- 最终文件：`src/TE2_AutoLoad/preview.jpg`
- title：`TE2 - AutoLoad`
- subject：

```text
A sturdy prison workshop loading dock: one glowing pixel download arrow fits into a small stack of modular plugin crates, with a wrench and a simple gear. Communicate automatic mod loading and the bundled foundation, welcoming and reliable.
```

### TE2_ModMenu

- 最终文件：`src/TE2_ModMenu/preview.jpg`
- title：`TE2 - ModMenu`
- subject：

```text
A large pixel-art prison clipboard / settings panel with three slider bars and a small keyboard key, a pointer selecting one slider. Communicate a clean common mod settings and keybinding menu, with simple graphic shapes rather than readable tiny UI.
```

### TE2_Qol

- 最终文件：`src/TE2_Qol/preview.jpg`
- title：`TE2 - QoL`
- subject：

```text
A tidy open prison inventory satchel beside a compact crafting workbench, a magnifying glass highlighting a useful item, and a small golden sparkle. Communicate smoother inventory, crafting and information tools, rather than combat or cheats.
```

### TE2_Lan

- 最终文件：`src/TE2_Lan/preview.jpg`
- title：`TE2 - LAN`
- subject：

```text
Two small friendly orange-uniform pixel prisoners in separate prison-room vignettes connected by a bright clean network cable through a central router. Communicate playing together over a custom local network; no world map, no internet service logos.
```

### TE2_ChatCheat

- 最终文件：`src/TE2_ChatCheat/preview.jpg`
- title：`TE2 - ChatCheat`
- subject：

```text
One large pixel-art speech bubble above a prison desk, magically producing a coin stack and a bar of soap beside simple scissors. Communicate chat commands that grant money or items, playful sandbox utility. No text inside the bubble, no weapons, no actual command strings.
```
