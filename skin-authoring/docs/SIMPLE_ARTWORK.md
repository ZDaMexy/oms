# oms iidx style 素材来源与修改

## 修改现行素材

OMS 内置 oms iidx style 和 SimpleTou，两款都可以按玩法和键数选择。BMS/PMS 首次默认 oms iidx style，osu!mania 首次默认 SimpleTou。需要补齐皮肤部件时由 oms iidx style 保底。

oms iidx style 的转盘、底板、键帽和仪表来自离线配方。`notes/` 内的音符、长条和按键光柱沿用随包 SimpleTou 的素材，另有 oms iidx style 的皿红素材。文件分工见[oms iidx style 作者源](../sources/oms-simple/README.md)和[套件说明](../README.md)。

请先复制作者目录。直接修改文件后，用 `Author.ps1 check` 检查，再用 `Author.ps1 pack` 打包。只有准备重绘配方素材时才运行 `Author.ps1 generate`，它会覆盖配方管理的 PNG 和配置。具体步骤见[制作入门](START_HERE.md)。

## 2026 年 11 月 27 日的美术更新

当时的控制台、转盘、轨道、短音符和长条、HUD、血槽及命中图由 `tools/SkinAuthoring/SkinRecipe.CompactArtwork.cs` 根据 `author.json` 配色离线绘制。BMS 使用冷青仪表和玫红皿轨，mania 使用紫色仪表和暖色中键。后来 oms iidx style 改用了上文所列的音符与光柱素材。

[素材拼合预览](../dist/oms-simple-preview.png)由当前作者源生成。2026 年 11 月 27 日的实拍与验证范围见源码仓库 `doc_md/subline/P1-A/CHANGELOG.md` 的当日美术记录。

## 2026 年 9 月旧版素材记录

> 本节记录旧版素材。下文的 `doc_md/` 路径用于回查源码仓库的验证记录。离线制作从[完整手册](SKINNING.md)开始。

2026 年 9 月退役星轨后，当时只随客户端提供 oms iidx style，complex 留作历史参考。以下记录保留旧版的制作步骤与素材来源。

- `sources/oms-simple/bms/lane-*.png`、`divider*.png`、`target.png`、`stage.png` 等精确几何素材由 `tools/SkinAuthoring/SkinRecipe.cs` 离线生成。修改配方后重新生成、检查、打包即可。
- [scratch-platter.png](../sources/oms-simple/bms/scratch-platter.png) 是本轮内置 imagegen 生成的原创转盘素材，透明 PNG。已复制到作者源目录，游戏经普通 `playfield.key` 和 legacy `KeyImageS` 路径引用；保留原始 alpha，未后期裁剪或改色。生成配方不会覆盖此文件。
- [预览板](../dist/oms-simple-preview.png) 用实际素材绘制，明确标记为作者预览，不能替代游戏截图。转盘素材、配方、配置与 `.osk` 一起保留供后续打磨。

### 转盘生成提示词

使用内置 imagegen 工具；没有调用 CLI/API，也未使用外部皮肤图片作为可分发素材。

```text
Use case: stylized-concept. Asset type: production 2D game skin sprite, a single rhythm-game scratch turntable for OMS Simple, a restrained arcade controller. Create one clean orthographic top-down perfectly circular turntable platter, centered on a genuinely transparent square canvas. The disc occupies 94% of canvas width and height with equal clear margins. Dark graphite black radial brushed metal surface with subtle concentric machining rings, a slim clean satin silver outer rim, an inset black ring, a small muted cyan circular center cap (about 15% of disc diameter). Subtle realistic studio highlights to convey metal, readable at 80 pixels, clean symmetrical geometry, no perspective tilt, no cast shadow outside the circle. Simple premium hardware, restrained and functional, no elaborate fantasy decoration. No text, no logos, no labels, no screws, no scene, no keyboard, no rectangular background, no glow halo. Output transparent PNG; this image itself will be used as the actual in-game texture, not as a mockup.
```

### 完整底板与精细仪表

新原创素材位于 [scene/cabinet.png](../sources/oms-simple/scene/cabinet.png)：通过内置 imagegen 生成金属面板，没有输入外部参考图片，保存生成原图，不改写前述外部图片凭据。原始生成文件为 `exec-dcd5ecdf-092d-4aa0-a10d-437f686b49f4.png`，1536×1024，原样复制，不裁剪或改色，生成配方不覆盖。完整实际提示词：

```text
Create one production-ready ORIGINAL game UI texture asset, not a mockup or screenshot. A seamless-looking dark brushed graphite anodized metal console panel, perfectly flat front orthographic view, rectangular 3:2 landscape image. Full opaque background, edge to edge material. Premium Japanese rhythm arcade cabinet industrial finish: extremely fine horizontal brushed metal grain, restrained cool silver illumination along the very top, subtle charcoal geometric inset panel seams near the outer corners, tiny countersunk screws at four corners, one slim muted ice-cyan horizontal accent inset near the lower edge. Overall very dark (near #10151d to #242d37), sophisticated understated precision-machined finish. Center 80 percent must remain quiet uniform dark metal to support separately composited game controls and numbers. No text, no logos, no numbers, no buttons, no screen, no keyboard, no turntable, no existing brands, no perspective, no scene, no shadow outside panel. Asset must be useful as a scalable game console background with tasteful metallic detail rather than a complete game interface. Crisp clean high-resolution game production artwork.
```

本轮同时完善 BMS 键面和插槽、BGA 独立内边框、连续血条金属边及分立 HUD 仪表，并启用作者文件提供的按键灯和命中光。完整底板使用 Global `stage.background` 公共最小扩展，mania 透明 Global 背景保持原样。不是通过私有皮肤接口加载，也不新增跨拓扑 scene 条件实例能力。

当时已验证源文件、生成包、Release 和相关回归，留有桌面合成谱截图。整体视觉和完整歌曲仍待签收。机台记录和图 07 见源码仓库 `doc_md/other/SKIN_SIMPLE_CABINET_20260912.md` 和 `doc_md/other/references/simple-1p-20260912/README.md`。

### 按键区与固定血槽

继续对照LITONE/IIDX的控制台比例：oms iidx style 声明`ScratchKeyWidth: 2`，让既有原创转盘在独立按键区向外扩展，仍按比例显示。白键和短黑键重绘为带统一上下金属轨、凹槽与下方灯座的PNG，白键面占区域约80%、黑键约60%。这些精确拼接素材继续由离线配方制作，不修改转盘生成原图。

`bms/gauge.png`为1024×96的完整50格血槽，保留给纯纹理消费路径。这版 oms iidx style 由同包模板分别引用`scene/gauge-frame.png`和`scene/gauge-cells.png`，固定外框和暗槽不随血量变暗，亮格从左展开。上方显示GAUGE与实时百分比。各格使用统一青色，不把静态红色分区误称为所有gauge模式通用的过关线。

### 图 10 之后的细节迭代

图12之后继续修改普通作者素材：白键增加底部斜面，黑键增加上部高光和凹入支座，所有键保留原尺寸与连续上下轨。血槽/底部仪表使用同一切角金属外壳配方，分开标签区和暗色读数区；血量标签/数值设为12/22像素。既有Global背景素材通过普通scene的`colour`压暗为`#adb6c0ff`，引用本玩法已准备的素材，mania透明背景继续透明。转盘/底板原图、音符和布局保持已有文件及配置，不按单张1P截图硬画固定左右底座。

BMS普通音符及长条头尾保留24像素画布和最后不透明行21，只收薄上方轮廓并集中高光，避免素材变化移动原落键边缘。长条身体和mania音符保持既有素材。判定采用大写文字，连击向判定靠拢；通过公开同源Stage素材模板绑定实际事实，不在游戏代码中另写 oms iidx style 专属HUD。精确格距、边框和音符仍由离线PNG配方制作，既有原创转盘与底板原图不变。效果与限制见源码仓库 `doc_md/other/SKIN_SIMPLE_STAGE_HUD_20260913.md`。

### 信息区与轨道比例（2026-09-13）

曲名、作者、作者标级与难度表归类使用独立的公开文字绑定；`song.table-classification` 显示已启用表的“表名 等级标签”，不以作者等级代替，多表以 ` / ` 分隔。实时判定数据、Score/Hi-Speed 与 MIN/BPM/MAX 分别放入普通场景仪表，作者标级与当前 BPM 已移除额外矩形底色。具体字段见[作者参考](REFERENCE.md)，保留素材边框与生成配方即可自定义排版。

5K/7K/14K 当时的白、黑、皿轨权重为 `1 / 0.7777778 / 1.7037037`，皿旁间隔为零；这是对照用户 LITONE/IIDX 截图的近似测量，不是官方像素规格。`BlackLaneWidth` 由每侧物理键序决定，14K 第二侧重置键序；9K 不应用黑键宽配置。音符/LN 头尾的透明边距和 `divider/divider-accent/divider-scratch` 普通 PNG 同步补偿，不改变落点，LN 身体继续原独立窄条。

外部参考仅作只读对照。图 17 存在源码仓库 `doc_md/other/references/simple-1p-20260912/17-simple-lane-proportions-runtime.png`，测量和纠错过程见 `doc_md/other/SKIN_SIMPLE_LANE_PROPORTIONS_20260913.md`。当时按用户要求暂停打磨，完整歌曲、设备和整体视觉未签收。
