# OMS 进程内视频依赖

Windows x64 游玩和故事板视频使用这里的四个共享库。源码、补丁与签名见 [`source.lock.json`](source.lock.json)，交付库的摘要见 [`runtime-manifest.json`](runtimes/win-x64/native/runtime-manifest.json)。外部 `ffmpeg.exe` 只用于可选转码。

软件验收与遗留项见 [P1-L 状态](../../doc_md/subline/P1-L/DEVELOPMENT_STATUS.md#最近一次验证)。[12 月 15 日重编](../../doc_md/subline/P1-L/CHANGELOG.md#2026-12-15-修复视频库加载中止)修复 Windows 偶发加载中止。10 月的静态运行库重链和 11 月的首次从零重编分别对应之前的构建。

## 文件职责

| 路径 | 用途 |
| --- | --- |
| [`source/`](source/) | 官方签名发布源码、公开key/签名、固定维护补丁的完整对应来源 |
| [`prepare.py`](prepare.py) | 核对摘要/签名、受限解包，并按顺序零fuzz应用补丁 |
| [`build.sh`](build.sh) | 使用全新work/output编译四库；不修改NuGet缓存 |
| [`abi-probe.c`](abi-probe.c)、[`binding-abi.json`](binding-abi.json) | 当前框架实际消费字段与AutoGen布局基线 |
| [`verify_native.py`](verify_native.py) | 检查四库身份、导出、输入协议、导入依赖及原生/托管布局 |
| [`runtimes/win-x64/native/`](runtimes/win-x64/native/) | 受版本控制的必要DLL、FFmpeg许可与二进制manifest |
| [`FFmpeg.Native.targets`](FFmpeg.Native.targets) | 替换SDK资产，保留NuGet/RID/目标路径并旁带对应源码与许可 |
| [`SOURCE-NOTICE.txt`](SOURCE-NOTICE.txt)、[`notices/`](notices/) | FFmpeg及实际编译器运行库的完整许可与来源SHA |

## 源码构建与核对

在 F 盘仓库的 Linux 工具链中运行。需要含 `realpath -m` 的 GNU coreutils、Python ≥ 3.12、GnuPG、GNU patch、bash、make、nasm 和带 `gcc-ar`、`gcc-nm` 的 MinGW-w64 交叉 GCC。版本见 [`notices/provenance.json`](notices/provenance.json)。`prepare.py` 用隔离公钥库查验摘要、签名和指纹，再按顺序应用固定补丁。

先把随仓源码复制到可写缓存。下方示例中 `ffmpeg-rebuild` 是本次新目录名，重复构建时换用未占用的名称。

```bash
mkdir -p .dev-cache/native/ffmpeg-source-cache
cp native/ffmpeg/source/* .dev-cache/native/ffmpeg-source-cache/
bash native/ffmpeg/build.sh \
  .dev-cache/native/ffmpeg-source-cache \
  .dev-cache/temp/ffmpeg-rebuild \
  .dev-cache/native/ffmpeg-rebuild/win-x64
```

工作目录和输出目录必须不存在。已有缓存仍会复核摘要和签名。`-static -static-libgcc` 只静态链接编译器支持库，`-l:lib%.dll.a` 精确选用四库的导入库。

启用 LTO 时，FFmpeg 的 `makedef` 需要通过 `gcc-nm` 读取函数符号，归档用同一工具链的 `gcc-ar`。如果导出定义只剩 `EXPORTS`，即使 DLL 对外能列出函数，另一库仍可能把函数当成数据引用，加载地址相距较远时进程会中止。保留 `--disable-auto-import`，让错误在链接时暴露。

在 Windows x64 上用同一次构建的头文件探针核对输出。

```powershell
. .\UseDevelopmentStorage.ps1
python native/ffmpeg/verify_native.py `
  .dev-cache/native/ffmpeg-rebuild/win-x64 `
  --abi-probe .dev-cache/temp/ffmpeg-rebuild/abi-probe.exe `
  --write-manifest .dev-cache/native/ffmpeg-rebuild/win-x64/runtime-manifest.json
```

`--write-manifest`拒绝覆盖；核对现有输出时可用`--check-manifest`。源码相同不保证不同构建的文件摘要相同；审核新四件套、许可与manifest后整体替换，不能单换不同主ABI的DLL或放宽验证器迁就缺失依赖。

## 集成与验收

仓库[`Directory.Build.targets`](../../Directory.Build.targets)导入本目录targets。普通portable build与显式`win-x64`输出必须都只携带补丁四库；新输出同时检查实际DLL摘要与`.deps.json`的RID/相对路径。显式其它RID/x86/ARM与缺件失败，不回退到NuGet旧媒体库；BASS不由此配方升级。

运行`FFmpegNativeDependencySecurityTest`核实际框架加载路径/摘要与布局，再按P1-L运行共享BGA的播放、暂停、seek/reset、POOR、布局及释放回归；共享更新按主线矩阵补充验证。通过软件测试不代签逐谱保真、GPU帧时或实体设备体验。

所有包含此依赖的可执行输出都应保留`licenses/ffmpeg/`下的对应源码、构建配方、签名和完整运行库许可，single-file工具也旁带该目录。正式发行由既有打包入口另行验收；本目录和本次安全修复不授权生成Windows发行包。
