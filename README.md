# OpenRA Red Alert 2 Yuri's Revenge
# 开源红警复刻尤里的复仇  
A Red Alert 2 Yuri's Revenge mod for OpenRA Engine

## Screenshots / 截图  
<details>
 <summary>spoiler</summary>
 <img src="https://media.moddb.com/images/members/4/3399/3398047/openra-yr.1.PNG" />  
 <img src="https://media.moddb.com/images/members/4/3399/3398047/voxelbrowser.PNG" />  
</details>

## OpenRA migration / 引擎迁移

**M06 · Skirmish AI, combat and interface.** This development build targets one OpenRA release.
CI checks the M04 rules, six tilesets and bundled maps, opens an offline Arena lobby
on loopback and validates player color selection, starting units and early build
requirements for ten factions. On Linux it also opens and dismisses the installer
with an empty support directory under Xvfb.

M05 已加入首次启动和遭遇战大厅测试。自动检查覆盖十个国家、四档开局配置、
基地车展开目标、基础生产条件和采矿卸货接口。本地已使用原版资源加载主菜单和 Arena 遭遇战。

Local checks with installed content cover the six tilesets, sprite frames and shadows.
The main menu and Arena have been tested on Linux with software OpenGL.
The startup check also validates the bot's refinery and worker configuration, squad
exclusions and support power order names. Local Arena simulations with three bots
used 5,000 starting credits, normal unit costs and accelerated simulation time.
Separate tests started the Psychic Dominator and Weather Control Device fully
charged to check ownership, armor and area damage.

M06 已在 Arena 测试三方 AI 自主展开、采矿、生产和交战。超武测试使用预充能，
验证了心灵控制器的目标归属和闪电风暴的伤害。

M06 第二阶段调整了尤里 AI 的开局采矿顺序，修正基因突变器作用范围和短局胜负条件。
首页可直接进入遭遇战大厅。账户面板在多人游戏菜单中，原有单人游戏入口仍可用。
自动检查覆盖大厅和三阵营指令图标。战役及长时间平衡测试仍需单独进行。

For a manual smoke test with installed content, open Skirmish from the main menu,
change the map, and return to the lobby. Start a match and select a combat unit.
Check the highlighted stance, attack-move cursor, and the production tabs.
In a short game, losing the last required structure or MCV should end the match
even with ordinary infantry left. With Short Game off, the infantry still count.

Some structures
use idle frames during construction. Thirteen extra flags use bare poles and four
extra fence colors share the black fence art because their sprites are absent from
the base archives.

- Engine [release-20250330](https://github.com/OpenRA/OpenRA/tree/b4f3d8ae02b6bd6f4a3a5441e6d0daf7c5073787)
- Build and packaging scripts adapted from [OpenRAModSDK](https://github.com/OpenRA/OpenRAModSDK/tree/df103939c7e472e715b9fce7cbaf7e35b54dc037)
- Use the .NET 6 SDK (6.0.428 recommended). Unix also needs Make, Python 3, unzip and curl or wget.
- Start in the repository root. If an older engine directory exists, move it aside first.
  The scripts never replace an existing engine directory. To use a local checkout, put the
  exact pinned release in engine/ with its VERSION stamped and set AUTOMATIC_ENGINE_MANAGEMENT="False" in user.config.

| Task | Windows x64 | Linux / macOS |
| --- | --- | --- |
| Build engine only | `make.cmd engine` | `make engine` |
| Load installer manifest | `utility.cmd yr-content --resolved-rules World` | `Mod=yr-content ./utility.sh --resolved-rules World` |
| Build engine and mod | `make.cmd all` | `make` |
| Load the YR assembly | `utility.cmd yr --display-content-path` | `./utility.sh --display-content-path` |
| Full game rules lint (M04) | `make.cmd test` | `make test` |
| Check lobby and build paths | `utility.cmd yr --yr-check-startup` | `./utility.sh --yr-check-startup` |
| Also verify installed packages, cursors and deployment audio | `utility.cmd yr --yr-check-startup --content` | `./utility.sh --yr-check-startup --content` |
| Check installed sprites | `utility.cmd yr --check-missing-sprites` | `./utility.sh --check-missing-sprites` |
| Resolve sprite and shadow frames | `utility.cmd yr --yr-check-sequences` | `./utility.sh --yr-check-sequences` |
| Start Arena directly | `launch-game.cmd Launch.Map=arena` | `./launch-game.sh Launch.Map=arena` |
| Launch | `launch-game.cmd` | `./launch-game.sh` |

To verify installer package and source mappings after building the engine, run
`dotnet run --project tests/Installer -c Release` from the repository root.
It uses the engine's MiniYaml parser and ModContent classes. The engine's full
`--check-yaml` lint expects gameplay resources and reports an untested
`ResourceTypeInfo.Name` field on the installer-only manifest.

The SDK places OpenRA.Mods.YR.dll alongside the game, utility and server in engine/bin.
The separate yr-content manifest uses only engine assemblies. No original game data is
included by the migration. The legacy Chinese importer and its two launch profiles
remain available for porting. They still depend on the later translation migration.
Developer builds use maps/yr/yr-dev-20250330 under the support directory.
Old user maps are left untouched. Copy a map for compatibility testing before converting it.

## Install the content / 安装资源

Use `--display-content-path` to locate the content directory. The required archives
from your own installation belong in the following subdirectories. Optional movie
and music archives are excluded from the startup check.

运行上表的 `--display-content-path` 查看资源路径。请将本地安装中的必需文件放到对应目录，
解压后保留 MIX 文件本身。运行 `--yr-check-startup --content` 可逐项列出无法读取的文件。

| Directory under Content | Required files |
| --- | --- |
| `ra2/` | `ra2.mix`, `language.mix` |
| `yr/` | `ra2md.mix`, `langmd.mix` |

https://github.com/cookgreen/Yuris-Revenge/wiki/安装资源 (Simplified Chinese)  
https://github.com/cookgreen/Yuris-Revenge/wiki/Install-the-content (English)   

For an installed build, run the content, missing sprite and frame checks in order.
Pass a single tileset ID such as `URBAN` to `--yr-check-sequences` for a quicker retest.
Keep the pinned engine's `global mix database.dat` in the engine directory.
The filename index is needed to find assets inside the MIX archives.

装好资源后，依次运行上表的资源、图片和动画帧检查。可用 `--yr-check-sequences URBAN`
单独检查城市地形。请保留引擎目录中的 `global mix database.dat` 文件名索引。

## Contribution / 参与提交  
You can post a pull request:  
https://github.com/cookgreen/Yuris-Revenge/pulls  

## Wiki / 维基  
You can check more information on wiki:  
https://github.com/cookgreen/Yuris-Revenge/wiki  
(PS: The wiki has both English and Simplified Chinese version)  

## Issue / 问题  
If you meet any problem, please post an issue:  
https://github.com/cookgreen/Yuris-Revenge/issues  

## License / 许可证
GPLv3
