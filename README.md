# BlockIslandRace 方块岛

R.E.P.O. 败者赛车的我的世界主题地图（BepInEx 插件，GUID `yue.BlockIslandRace`）。和 [ArenaKeepRacing](https://github.com/manyin6/ArenaKeepRacing) 一起用。

参考风格：丛林岛、白沙滩、瀑布、海面、草地上的箱子和床。

> 离线预览：`tools/Preview` 用同一套生成代码导出贴图和场景，再用 three.js 渲染。游戏里还会叠加 REPO 自己的像素化和后处理。

## 内容

- **天空和大气**：浅蓝雾、白天阳光、方块云层（慢慢飘）
- **大海**：赛道下方整片会流动的像素水面
- **丛林岛**：赛道两侧远处按种子生成，有沙滩、沙沟、梯田地形、2×2 大丛林树、藤蔓、灌木、朝向赛道的瀑布和洞口
- **浮空岛赛段**：每个赛段下面挂一块草 / 泥土 / 石头 / 煤矿的浮空岛，赛段掉下去时跟着一起掉
- **草方块赛道**：赛段地面换成草方块贴图，墙换成橡木板
- **跑酷草方块**：ArenaKeepRacing 的跑酷块（跑酷 / 台阶 / 窄道 / 急弯 / 混合）变成真正的草方块（顶面草、侧面草边、下面泥土）
- **起点**：箱子 + 床

## 和 ArenaKeepRacing 的兼容

- 只挂 `ArenaRace.RegisterTrackPiece` 的 Postfix，并用 `[HarmonyAfter("yue.ArenaKeepRacing")]` 排在它后面
  - ArenaKeepRacing 先用**原始**材质和包围盒摆好跑酷块，本模组再换贴图、加浮空岛，不影响它的布局
  - 跑酷块只换网格和材质，**碰撞体不动**
- 不碰比赛逻辑：赛段编号、终点、排行、皇冠、Photon 事件 175 都不受影响
- 新增的东西全部**没有碰撞体**，不会挡车，也不影响游戏的射线检测
- 没装 ArenaKeepRacing 也能单独用（原版赛道一样变成方块岛）

## 联机

纯本地视觉。用房间名做种子，所有装了本模组的人看到的岛和浮空岛一样；没装的人看到原版画面，不影响一起玩。

## 安装

把 `BlockIslandRace.dll` 放到 `BepInEx/plugins/BlockIslandRace/`，改完要完全重启游戏。
只需要 BepInEx 5，**不需要 Unity**，地图和贴图都是代码现场生成的。

## 配置

`BepInEx/config/yue.BlockIslandRace.cfg`

| 分组 | 选项 | 默认 | 说明 |
| --- | --- | --- | --- |
| General | Enabled | true | 总开关 |
| World | Daylight Sky | true | 天空雾气 + 阳光 |
| World | Sea / Jungle Islands / Clouds | true | 大海 / 丛林岛 / 云层 |
| World | Sun Shadows | true | 太阳投影，低配可关 |
| World | Sea Depth | 60 | 海面在起点下方多少米 |
| World | Island Distance / Island Spacing | 120 / 170 | 岛离赛道的距离 / 岛之间的间距 |
| World | Island Block Size | 2 | 远处岛的方块边长（米） |
| World | Max Islands | 10 | 同时最多几座岛 |
| World | Fog Start / Fog End | 60 / 520 | 雾的起止距离 |
| Track | Floating Island Under Track | true | 赛段下的浮空岛 |
| Track | Retexture Track | true | 赛段换草方块 / 木板贴图 |
| Track | Parkour Grass Blocks | true | 跑酷块换成草方块 |
| Track | Start Chest And Bed | true | 起点的箱子和床 |
| Track | Block Size | 1 | 赛段上方块的边长（米） |
| Track | Track Tiling Fallback | 1 | 赛段模型不可读时的贴图平铺倍数 |

## 构建

- 游戏 v0.5.1（Unity 6000.3 Mono），BepInEx 5，netstandard2.1
- 本机有 `D:\steamnb\steamapps\common\REPO` 时直接引用游戏 DLL；没有就自动用 NuGet 参考库（`R.E.P.O.GameLibs.Steam`、`UnityEngine.Modules`、`BepInEx.Core`）

```
dotnet build BlockIslandRace.csproj -c Release
```

换游戏目录：`dotnet build -c Release -p:GameDir="E:\SteamLibrary\steamapps\common\REPO"`

离线预览（生成贴图 PNG + 场景 JSON）：

```
cd tools/Preview
dotnet run -c Release
```

## 目录

- `src/Core/` 与引擎无关的生成代码：像素贴图、体素、网格、岛 / 浮空岛 / 云 / 箱子 / 床
- `src/` BepInEx 插件：Harmony 补丁、材质、场景搭建
- `tools/Preview/` 离线预览
- `thunderstore/` Thunderstore 打包文件
