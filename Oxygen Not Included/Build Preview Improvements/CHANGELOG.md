# 版本迭代记录 / Changelog

## v0.1.8

- 新增变温板和存储砖，支持范围扩展到 18 种建筑。
- v0.1.8 已发布到 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3851609976)。工坊发布包的最低游戏构建号为 766087。

Added Tempshift Plates and Storage Tiles, bringing the total to 18 supported buildings. This version is on the Steam Workshop and targets game build 766087 or later.

## v0.1.7

- 新增消防滑杆和塑料梯子，两种建筑都支持拖动预览、回撤、Shift 拉直和松手提交。

Added drag previews, retraction, Shift alignment, and release-to-place for Fire Poles and Plastic Ladders.

## v0.1.6

- 复用原版的地图边界计算和拖动期间的界面输入处理。松手提交时，材料、建造合法性和建筑替换由原版建造工具逐格裁决。

Reused the game's world bounds and drag input handling. The vanilla build tool decides materials, valid placement, and replacement for each cell on release.

## v0.1.5

- 修复地图边缘的梯子虚影可能跨行连接的问题。增加建筑、动画和建造上下文的有效性检查，并在提交时复核建造状态。

Fixed ladder previews connecting across map rows at the edge of the map. Added validity checks for buildings, animations, and the active build context.

## v0.1.4

- 修复梯子虚影在已有建筑旁计算接缝时的空引用崩溃。未初始化的建造预制体会使用默认标签，并补充了空标签回归检查。

Fixed a crash when computing ladder preview connections next to existing buildings. Uninitialized construction prefabs now use fallback tags, with a regression check for missing tags.

## v0.1.3

- 回拉撤回虚影时，逐格播放原版放置音效。

Retracting a preview plays the original placement sound for each removed ghost.

## v0.1.2

- 预览改用原版白色建造虚影和砖块贴图。拖动新增可建格时播放原版放置音效，松手时跳过已经播放过的音效。

Switched to the game's white construction ghosts and tile textures. New valid preview cells play the original placement sound once.

## v0.1.1

- 移除额外的「预览建造」开关。启用模组后，选中受支持的建筑即可直接开始预览拖建。

Removed the separate preview toggle. Supported buildings enter preview mode as soon as the player starts dragging with the mod enabled.

## v0.1.0

- 首个测试版。普通梯子和支持的砖块可在拖动时预览并回撤，中途按 Shift 拉直，松手提交。Esc 或右键取消本次操作。

First test release for regular ladders and supported tiles, with drag previews, retraction, mid-drag Shift alignment, release-to-place, and cancellation with Esc or right-click.
