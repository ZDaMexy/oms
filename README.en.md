# OMS

[简体中文](README.md) | **English** | [日本語](README.ja.md)

> A Windows rhythm-game client for BMS and osu!mania — offline-first and portable, no installation required.

[![Website](https://img.shields.io/badge/website-oms.zdamexy.work-FF6B35)](https://oms.zdamexy.work/)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2B-0078D6)
![Runtime](https://img.shields.io/badge/.NET-8.0-512BD4)
![License](https://img.shields.io/badge/license-MIT-green)

OMS starts from [osu!lazer](https://github.com/ppy/osu), removes osu!, Taiko and Catch, and brings **BMS** and **osu!mania** together into a single, more modern client: offline-first, portable, with direct-read local chart import. Judgement, scoring, gauges and speed semantics are aligned with IIDX / LR2 / beatoraja, so players familiar with those platforms will feel at home quickly. Learn more on the official site: [oms.zdamexy.work](https://oms.zdamexy.work/).

## Table of Contents

- [Features](#features)
- [Requirements](#requirements)
- [Installation](#installation)
- [Usage](#usage)
  - [Offline-first](#offline-first)
  - [BGA playback](#bga-playback)
- [Building from source](#building-from-source)
- [Documentation](#documentation)
- [Project status](#project-status)
- [Contributing](#contributing)
- [License](#license)
- [Acknowledgements](#acknowledgements)

## Features

- **Five play modes** include osu!mania, BMS (5K), BMS (7K), BMS (14K) and PMS (9K). Legacy BMS 9K charts are available in PMS (9K) and retain their original score category.
- **Judgement & scoring** — four judgement systems, EX / DJ scoring with backlight (lamp) feedback.
- **Multiple gauges** — ASSIST EASY / EASY / NORMAL / HARD / EX-HARD / HAZARD / GAS, switchable across the OMS LEGACY, beatoraja, LR2 and IIDX rule families so the clear feel matches the platform you know.
- **BGA playback** — static backgrounds, image and video BGA, and the POOR layer, with window size and position configurable by skins; legacy video formats can also play with ffmpeg (see [Usage](#bga-playback)).
- **Training & assist mods** — Mirror / Random (including R-RANDOM / S-RANDOM and custom patterns), Auto Scratch / Auto Note and other practice-oriented mods.
- **Input integration** — keyboard, XInput, Raw Input and DirectInput/HID software paths are connected; real-device coverage, analog scratch and calibration still require validation.
- **BMS difficulty tables** — import from local directories and public URL sources, MD5 matching, browse grouped by table.
- **Portable distribution** — installation-free full package with a relocatable data root.

## Requirements

- Windows 10 22H2 or later
- Built on .NET 10 / DesktopGL / osu-framework

## Installation

Download the latest portable full package `oms_YYYYMMDD.zip` from [GitHub Releases](https://github.com/ZDaMexy/oms/releases), extract it, and run directly — no installation required.

To update, close the game, extract the full new package into a separate directory, then run its `Update-OMS.ps1` and specify the existing installation directory. The updater preserves the existing portable/non-portable mode, user data and custom storage location, and retains the replaced program files. See the [release guide](doc_md/other/RELEASE.md) for details. In-game online auto-update is disabled by default.

## Usage

Charts are read directly from the filesystem: put BMS charts in `chartbms/` and mania charts in `chartmania/` — no conversion to `.osz` is needed. You can also register and scan multiple external / internal library roots in Settings → Maintenance.

### Offline-first

OMS keeps its core gameplay, libraries and user-data paths offline by default. The legacy osu! API address remains empty. Upstream legacy accounts and official chart packages, legacy in-client news / chat, multiplayer and spectator features remain hidden or disabled.

Independent OMSIR connects to `https://oms.zdamexy.work`. Register or log in directly from the account button at the top right; logging in enables submission of supported new plays after local saving. The client profile shows your individual plays, and the account menu retries pending submissions. Open a specific chart's leaderboard from song selection or your play history; public boards are also available without logging in. BMS supports source selection and proven comparable conditions; mania uses its actual scoring conditions. You can play offline while logged out.

The original website is deployed and awaits acceptance. It provides a chart directory, public personal best records, player rankings, news and download / help pages, plus approved metadata queries and original-package links for the two BMS sources and Sayobot. Website public best records are separate from your complete play history in the client. Real accounts, manual play, offline restart, package import and player-app integrations still await acceptance. See [P3-IR status](doc_md/subline/P3-IR/DEVELOPMENT_STATUS.md).

In the in-game Beatmap Listing, choose one of the five modes and then a source. The four BMS-family modes use [Ginger Rush](https://gingerrush.com/) and [616 / Alvorna](https://616.sb/bms/download). osu!mania uses Sayobot. The BMS sources support keyword search, difficulty tables and table levels. Returning to a BMS-family mode restores the last BMS source. Search, filters and scroll position are saved for each mode and source combination during the session. Expand a song card to select a difficulty, download its package and open the imported chart in song select. Downloads continue when the listing closes. Use the search icon or Enter to retry a difficulty table. You can browse and download without an OMS account and preview imported charts in local song select. See the [five-mode guide](doc_md/other/OMS_PLAY_MODES_20261201.md) and the [download contract](doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#第三方-bms-浏览下载).

Select osu!mania in the same Beatmap Listing to use its sole source, the [Sayobot mirror](https://osu.sayobot.cn/). Search by title, artist, mapper or original beatmap set ID, and filter by keys, star range and approval status. Expand a card to select a difficulty; the no-video package downloads into `chartmania`, and its completion icon or notification opens that exact difficulty. Mixed-mode packages import only mania. Downloads continue when switching modes or sources, or closing the listing. The mirror is contacted only after entering osu!mania mode, without an official account. Stars come from mirror metadata; music previews use local song select. Official downloads, separate online previews and resume are unavailable. See the [mania download contract](doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#sayobot-mania-浏览下载).

The November 26 release candidate imported live Sayobot samples containing both mania-only and mixed-mode sets and verified the original MD5s. Opening the exact chart from the live listing, large packages and full-song play remain separate acceptance checks. See the [candidate evidence](doc_md/subline/P1-F/CHANGELOG.md#2026-11-26-windows-候选及六月升级) and [current P1-A status](doc_md/subline/P1-A/DEVELOPMENT_STATUS.md).

**BMS difficulty tables** also support import / refresh from local paths and public URLs, independently of any private OMS server.

### BGA playback

During BMS play, skins can position and size up to 16 BGA windows, using Fit, Fill or Stretch, or disable the windows while retaining separate information panels. All windows share the chart's presentation, and rebuilding the display layout preserves playback progress. Older skins without an explicit window declaration retain automatic placement: usually right for 1P, left for 2P, right for a centred playfield, and four corners for 14K, with adjustments when space is limited. Explicitly declared windows that overlap protected gameplay or HUD areas are hidden as a group rather than repositioned. See the [complete skinning manual](skin-authoring/docs/SKINNING.md) for instructions and examples (in Chinese).

Static backgrounds, image BGA, the POOR layer and `.mp4` video work directly, with a blurred version of the chart background shown full-screen. "Show BGA" in the BMS settings turns the windows off. BGA currently applies to native BMS only; BMS charts converted to mania do not include it.

Legacy video formats (`.mpg`, `.wmv`, `.avi`, `.flv`) cannot be decoded by the built-in player and show a static image by default. To play them you need an ffmpeg binary:

- Install it on the system PATH: `winget install ffmpeg` (restart OMS once if it is already running), or
- Download [ffmpeg](https://www.gyan.dev/ffmpeg/builds/) and place `bin\ffmpeg.exe` in the OMS program directory (next to `osu!.exe`) or the data directory (default `%APPDATA%\oms`).

Then keep "ffmpeg完整BGA支持" (full BGA support via ffmpeg) enabled in the BMS settings. On first entry, loading waits for up to about eight seconds: a timely transcode starts the video from the beginning, while a timeout keeps the static image until the video is ready. `bga-video-cache\` is reused only within the current process session; restarting OMS clears it and retranscodes on demand.

## Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and one of Visual Studio, JetBrains Rider or Visual Studio Code. Prefer opening `osu.Desktop.slnf`.

Clone on a non-system drive. Load the development storage entry in each new PowerShell before building, testing, packaging or running development checks. Restore the relevant projects after first switching caches instead of reusing old assets; see the [development storage rules](AGENTS.md#开发磁盘约束).

```powershell
# Clone
git clone https://github.com/ZDaMexy/oms.git
cd oms

# Use checkout-local development caches for this PowerShell and its children
. .\UseDevelopmentStorage.ps1

# Build
dotnet build osu.Desktop.slnf -p:Configuration=Release -p:GenerateFullPaths=true -m -verbosity:m

# Run
dotnet run --project osu.Desktop

# Run the BMS tests
dotnet test osu.Game.Rulesets.Bms.Tests/osu.Game.Rulesets.Bms.Tests.csproj --no-restore
```

## Documentation

The full product boundaries, development plan, current status and technical constraints all live under [`doc_md/`](doc_md/README.md):

- [Product constraints & release gate](doc_md/mainline/OMS_COPILOT.md)
- [Development plan](doc_md/mainline/DEVELOPMENT_PLAN.md)
- [Current status & open issues](doc_md/mainline/DEVELOPMENT_STATUS.md)
- [Changelog](doc_md/mainline/CHANGELOG.md)

Repository navigation and the "code changes must update the docs" discipline are described in [AGENTS.md](AGENTS.md); `CLAUDE.md` is only a compatibility redirect.

## Project status

OMS is in the final stages of **Phase 1.x** (local BMS, osu!mania and skinning). Both built-in skins in the development build support the BMS modes and osu!mania. Open Settings → Skin to choose 静线 or SimpleTou for a ruleset or key count. Fresh installs select SimpleTou for osu!mania and the built-in IIDX Style skin 静线 for BMS and PMS. 静线 supplies any required components missing from the selected skin. SimpleTou uses the artwork and sounds from Lazer’s original skin with layouts for the key counts supported by OMS. The former 星轨 built-in has been retired. Players can refresh the fixed `chartskin` folder from Settings. Authors can check, package and import skins, or use the component editor to adjust layouts and properties, import images and save a separate copy. See the [skin authoring kit](skin-authoring/README.md).

Visual, hardware and long-session acceptance are still pending. Independent IR is an opt-in trial. Other Phase 3 online features remain frozen. See the [current development status](doc_md/mainline/DEVELOPMENT_STATUS.md).

## Contributing

Feedback via [Issues](https://github.com/ZDaMexy/oms/issues) and Pull Requests are welcome. Before submitting code, please note:

- Prefer building with `osu.Desktop.slnf`; Release must be error-free and introduce no unexplained warnings. See [DEVELOPMENT_STATUS.md](doc_md/mainline/DEVELOPMENT_STATUS.md) for the current known-warning baseline.
- Run `osu.Game.Rulesets.Bms.Tests` when changing BMS-related logic.
- Any change that alters a plan, status, constraint or verification conclusion must update the corresponding governance doc under [`doc_md/`](doc_md/README.md) **in the same commit**, then run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\CheckDocumentation.ps1` and `git diff --check` (see [AGENTS.md](AGENTS.md)).

## License

This project is licensed under the [MIT License](LICENCE), inherited from upstream osu!lazer.

OMS is a directed fork of osu!lazer; its goals and content have diverged noticeably from upstream, and it is not a mirror or alternative release source of [`ppy/osu`](https://github.com/ppy/osu).

## Acknowledgements

- [osu!lazer](https://github.com/ppy/osu) and [osu-framework](https://github.com/ppy/osu-framework) — the upstream foundation of OMS.
- IIDX, LR2 and beatoraja — direction references for judgement, gauge and speed semantics.
