# OMS Simple · 静线

这是同包支持 BMS 与 mania 的完整静线作者目录。视觉素材在 `bms/`、`mania/`、`scene/`，普通击打与持续音在根目录 WAV，配置在 `skin.ini`。`author.json` 是可重复绘制的配色输入。可以直接修改素材和配置，再通过制作套件检查、打包和普通导入。

原生 BMS 用青蓝刻线、浅色键面、短黑键和玫红皿轨。分数、Hi-Speed 和血槽跟随控制台，曲目信息、判定统计及 MIN/BPM/MAX 围绕 BGA 布置。mania 使用紫色和暖色中键，顶部显示血量、分数、准确率和 BPM。两玩法均以无框文字显示判定结果和有效的 FAST/SLOW 提示。

`author.json` 使用 `compactLayout: true` 保留这版生成配方。该选项仅供作者工具生成普通文件，游戏不读取它；未声明的旧作品继续使用原配方。

BMS 的 BGA 最大宽高和竖直位置由 `[Bms]` 中的 `BgaWidth`、`BgaHeight`、`BgaVerticalPosition` 控制。单舞台设置 `BgaSidePanel: 1`，曲名、BGA 和统计沿同一列贴近读谱区。无素材时也画外框。独立键区高度由 `KeyAreaHeight` 控制。轨道底色、分隔线、音符和长条分文件绘制。

转盘、底板、键帽和仪表由离线配方绘制。`notes/` 保存已适配的 SimpleTou 音符、长条和 Beam，以及静线的皿红素材。`Author.ps1 generate` 会更新配方管理的文件。修改过美术的作者应先保留副本。游戏以等比显示方形转盘纹理，正常构建直接打包作者源中的现有文件。

BMS 的独立键区使用 `BmsScratchKeyRotation: Input`，盘面绕圆心按各自皿轴的方向和位移转动。键盘打皿和没有方向数据的回放在按住期间使用固定转速，松开后停在当前角度。mania 的按下态沿 `KeyImageD`。

BMS 和 mania 的 `plate.png` 将轨道底色与边框合成在同一张底板上。底板铺满读谱区，位于音符之下。BMS 判定线使用 `bms/judgement-line.png` 的不透明红色，由 `HitTargetLineHeight` 控制厚度并贴齐判定端。每轨的 `bms/target.png` 保持透明，按键光来自 SimpleTou Beam。

这是普通皮肤文件，不含隐藏素材、DLL 或特殊作者能力。最终安装保底由经验证的随游戏原件承担；本作者目录不是安装恢复位置。

MIT License · OMS contributors

根目录 WAV 是可重复生成的原创普通音效：normal、soft、drum 三组各含击打、拍手、结束、哨音，以及带滑动音长条使用的 sliderslide、sliderwhistle。音效走普通皮肤读取路径；谱面自带声音仍按游戏既有优先级使用。可使用音频编辑器替换，再检查、打包。

准确率、血量、谱面进度和判定统计由普通公开的只读信息驱动。
