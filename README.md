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

**M02 · build infrastructure only.** The gameplay sources still need API migration.
This development branch is expected to fail during C# compilation until those changes land.
当前为构建系统迁移阶段，玩法代码和规则尚待适配，暂时无法作为可玩版本发布。

- Engine [release-20250330](https://github.com/OpenRA/OpenRA/tree/b4f3d8ae02b6bd6f4a3a5441e6d0daf7c5073787)
- Build and packaging scripts adapted from [OpenRAModSDK](https://github.com/OpenRA/OpenRAModSDK/tree/df103939c7e472e715b9fce7cbaf7e35b54dc037)
- Use the .NET 6 SDK (6.0.428 recommended). Unix also needs Make, Python 3, unzip and curl or wget.
- Start in the repository root. If an older engine directory exists, move it aside first.
  The scripts never replace an existing engine directory. To use a local checkout, put the
  exact pinned release in engine/ with its VERSION stamped and set AUTOMATIC_ENGINE_MANAGEMENT="False" in user.config.

| Task | Windows x64 | Linux / macOS |
| --- | --- | --- |
| Build engine only | `make.cmd engine` | `make engine` |
| Check installer after engine build | `utility.cmd yr-content --check-yaml` | `Mod=yr-content ./utility.sh --check-yaml` |
| Build engine and mod | `make.cmd all` | `make` |
| Build and lint YR | `make.cmd test` | `make test` |
| Launch after migration | `launch-game.cmd` | `./launch-game.sh` |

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
