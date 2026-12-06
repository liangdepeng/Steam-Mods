# 建筑预览建造优化 / Build Preview Improvements

《缺氧》建造模组。按住左键拖动时显示原版白色虚影，往回拉会撤回多出的格子。拖动中按住游戏的「笔直拖拽」键（默认左 Shift）可拉直，松开左键后按原版规则提交蓝图。Esc 或右键取消整段预览。新增和回撤的虚影使用原版放置音。

Preview a line of buildings while dragging. Pull back to retract extra cells, hold the game's Straight Drag binding (Left Shift by default) to straighten the preview, and release the left mouse button to submit the final plans. Esc or right-click cancels the preview.

[Steam 创意工坊 / Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3851609976) · [版本记录 / Changelog](CHANGELOG.md)

## 支持的建筑 / Supported buildings

| 分类 | 建筑 |
| --- | --- |
| 攀爬设施 / Climbing structures（3） | 梯子、消防滑杆、塑料梯子 / Ladder, Fire Pole, Plastic Ladder |
| 砖块 / Tiles（14） | 砖块、隔热砖、网孔砖、透气砖、金属砖、地堡砖、塑料砖、窗户砖、地毯砖、土培砖、雪砖、木砖、橡胶砖、存储砖 / Tile, Insulated Tile, Mesh Tile, Airflow Tile, Metal Tile, Bunker Tile, Plastic Tile, Window Tile, Carpet Tile, Farm Tile, Snow Tile, Wood Tile, Rubber Tile, Storage Tile |
| 背景建筑 / Background building（1） | 变温板 / Tempshift Plate |

## 安装与发布包 / Installation and packages

| 文件或目录 | 用途 |
| --- | --- |
| [PreviewBuild-0.1.8.zip](dist/PreviewBuild-0.1.8.zip) | 手动安装包 / Manual installation |
| [PreviewBuild-0.1.8-installer.zip](dist/PreviewBuild-0.1.8-installer.zip) | Windows 首次安装包 / Windows installer for a fresh installation |
| [PreviewBuild-0.1.8-source.zip](dist/PreviewBuild-0.1.8-source.zip) | 源码、测试和开发文档 / Source, tests, and developer notes |
| [PreviewBuild-0.1.8-Steam](dist/PreviewBuild-0.1.8-Steam) | 工坊上传目录和封面 / Workshop upload content and cover image |
| [PreviewBuild-0.1.8-test-results.txt](dist/PreviewBuild-0.1.8-test-results.txt) | 本次离线验证记录 / Offline verification results |
| [archive](dist/archive) | v0.1.0 历史发布包 / Historical v0.1.0 packages |

工坊用户可以订阅作品，然后在游戏主菜单的「模组」中启用。手动安装时先退出游戏，把安装包里的 PreviewBuild 文件夹解压到 Windows「文档」下的 Klei\OxygenNotIncluded\mods\local，再启动游戏启用。Windows 首次安装也可解压安装器 ZIP 后运行 Install-PreviewBuild.cmd。

For a local installation, close the game and extract the PreviewBuild folder into Klei\OxygenNotIncluded\mods\local in your Documents folder. Start the game and enable the mod from the Mods menu.

## 构建与验证 / Build and verification

使用 PowerShell 7 和 .NET SDK。把示例路径替换成自己的《缺氧》安装目录。构建使用本机游戏安装里的程序集，输出写入 dist/PreviewBuild。

Use PowerShell 7 and the .NET SDK. Replace the example path with your game installation. The build uses assemblies from that installation and writes its output to dist/PreviewBuild.

~~~powershell
.\build.ps1 -GameDir 'H:\SteamLibrary\steamapps\common\OxygenNotIncluded'
.\tests\verify.ps1 -GameDir 'H:\SteamLibrary\steamapps\common\OxygenNotIncluded'
~~~

v0.1.8 的最低游戏构建号为 766087。已在 Windows 单人模式 U60-766087-V 验证加载。其他 DLC 组合和联机运行待验证。

Version 0.1.8 targets game build 766087 or later. Loading was verified in Windows single-player on U60-766087-V. Other DLC combinations and multiplayer still need testing.

- [技术开发文档](docs/缺氧预览建造-技术开发文档.md)
- [游戏内测试用例](docs/缺氧预览建造-测试用例.md)

## 许可证 / License

本项目采用 Apache License 2.0。The project is licensed under the Apache License 2.0.

[仓库许可证 / Repository license](../../LICENSE)
