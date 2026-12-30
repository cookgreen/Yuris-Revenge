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

**M04 · OpenRA YAML migration.** The SDK, C# code and rules target one engine release.
CI builds the mod and runs OpenRA.Utility against the default rules, six tilesets
and all bundled maps. These checks run without the original game archives.

M04 已迁移基础规则、武器、资源、动画引用及地图内嵌规则。持续集成会加载规则并检查
六套地形和所有内置地图。检查不读取原版游戏素材，当前版本仍为开发版。

The next test needs a local game installation. Check sprite filenames and frame
ranges, construction and muzzle animations, harvesting and docking, garrison
orders, support powers, and campaign scripts in a live match. Some structures
currently use their idle sequence during construction. Aircraft no longer
inherit ground-only chronoshift behavior.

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
| Launch after migration | `launch-game.cmd` | `./launch-game.sh` |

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
https://github.com/cookgreen/Yuris-Revenge/wiki/安装资源 (Simplified Chinese)  
https://github.com/cookgreen/Yuris-Revenge/wiki/Install-the-content (English)   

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
