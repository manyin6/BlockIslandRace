# 方块岛 · BlockIslandRace

> **R.E.P.O.** 败者赛车专属视觉主题 · GUID `yue.BlockIslandRace`
>
> 把赛道变成真正的方块岛。丛林、海滩、海面、漂浮云层、浮空岛、草方块赛道，路上会出生物。

[![Version](https://img.shields.io/badge/version-1.3.2-blue)](https://github.com/manyin6/BlockIslandRace/releases)
[![Download](https://img.shields.io/badge/下载-最新版本-brightgreen?logo=github)](https://github.com/manyin6/BlockIslandRace/releases/latest)
[![Game](https://img.shields.io/badge/R.E.P.O.-v0.5.1-orange)](https://store.steampowered.com/app/3241660/REPO/)
[![BepInEx](https://img.shields.io/badge/BepInEx-5-green)](https://github.com/BepInEx/BepInEx)
[![Compatible](https://img.shields.io/badge/compatible-ArenaKeepRacing-blue)](https://github.com/manyin6/ArenaKeepRacing)

---

## 下载

**直接下载安装包：**

📥 **[Releases 页面 · 下载最新 DLL](https://github.com/manyin6/BlockIslandRace/releases/latest)**

1. 点击上方链接进入 Releases
2. 下载 `BlockIslandRace.dll`（或打包的 zip）
3. 放入 `BepInEx/plugins/BlockIslandRace/`
4. 完全重启游戏

> 纯代码现场生成贴图与场景，**不需要 Unity**。

---

## 介绍

专为 [**败者赛车 ArenaKeepRacing**](https://github.com/manyin6/ArenaKeepRacing) 打造的我的世界风格视觉包。

纯本地生成。装了就看到完整方块岛和赛道生物，没装的人仍然看原版，可以一起玩。

---

## 视觉内容

- **天空与大气**：浅蓝雾、白天阳光、慢慢飘动的方块云层
- **大海**：赛道下方整片流动像素水面
- **丛林岛**：赛道两侧按种子生成的远景岛（沙滩、梯田、大树、藤蔓、灌木、瀑布、洞口）
- **浮空岛赛段**：每个赛段下方挂一块草/泥土/石头/煤矿浮空岛，赛段掉下去时一起掉
- **草方块赛道**：赛段地面换草方块，墙换橡木板
- **跑酷草方块**：ArenaKeepRacing 的跑酷块变成真正草方块（顶面草、侧面草边、下面泥土）
- **起点装饰**：箱子 + 床
- **生物**：赛段上刷苦力怕 / 僵尸 / 骷髅 / 末影人 / 铁傀儡 / 村民。体模按 MC 比例。末影人第一次瞬移时本机屏幕会铺一张巨大像素脸。铁傀儡是实心墙，其余为 trigger。只打当前赛段。起点和第一段不刷。

---

## 兼容性

- 仅通过 `ArenaRace.RegisterTrackPiece` Postfix 挂接，并使用 `[HarmonyAfter("yue.ArenaKeepRacing")]` 确保排序
- 不修改比赛逻辑、赛段编号、终点、排行、皇冠、Photon 事件 175（生物另用 176）
- 岛 / 海 / 云 / 箱子床无碰撞体。铁傀儡实心，其余生物 trigger，不把车卡住。
- 未安装 ArenaKeepRacing 也可单独使用（原版赛道同样变成方块岛）

---

## 安装

1. 安装 **BepInEx 5**
2. 从 [Releases](https://github.com/manyin6/BlockIslandRace/releases/latest) 下载 `BlockIslandRace.dll`
3. 将 `BlockIslandRace.dll` 放入：
   ```
   BepInEx/plugins/BlockIslandRace/
   ```
4. 完全重启游戏

纯代码现场生成贴图与场景，**不需要 Unity**。

---

## 联机

使用房间名作为种子，所有安装了本模组的玩家看到的岛屿、浮空岛和生物刷新一致。击杀 / 爆炸 / 末影瞬移走 Photon 事件 176。未安装玩家仍然看原版画面，看不到生物。

---

## 配置

`BepInEx/config/yue.BlockIslandRace.cfg`

| 分组 | 选项 | 默认 | 说明 |
|------|------|------|------|
| 通用 | 启用 | true | 总开关 |
| 世界 | 白天天空 | true | 天空雾气 + 阳光 |
| 世界 | 大海 / 丛林岛 / 云层 | true | 远景开关 |
| 世界 | 太阳投影 | true | 低配可关 |
| 世界 | 海面深度 | 60 | 海面在起点下方米数 |
| 世界 | 岛屿距离 / 间距 | 120 / 170 | 岛离赛道的距离 |
| 世界 | 岛方块大小 | 2 | 远处岛的方块边长（米） |
| 世界 | 最多岛屿 | 10 | 同时显示上限 |
| 世界 | 雾起始 / 雾结束 | 60 / 520 | 雾的距离范围 |
| 赛道 | 赛段下浮空岛 | true | 浮空岛开关 |
| 赛道 | 赛道换贴图 | true | 草方块 / 木板 |
| 赛道 | 跑酷草方块 | true | 跑酷块换草方块 |
| 赛道 | 起点箱子和床 | true | 起点装饰 |
| 赛道 | 方块大小 | 1 | 赛段上方块边长 |
| 赛道 | 贴图平铺 | 1 | 模型不可读时的平铺倍数 |
| 生物 | 启用生物 | true | 赛道生物 |
| 生物 | 音效 | true | 生物音效 |
| 生物 | 生物伤人 | true | 打中赛车时扣玩家血 |
| 生物 | 密度 | 中 | 少 2～3 / 中 4～5 / 多 5～7 / 超多 8～10 |

---

## 构建

```bash
dotnet build BlockIslandRace.csproj -c Release
```

自定义游戏目录：
```bash
dotnet build -c Release -p:GameDir="E:\\SteamLibrary\\steamapps\\common\\REPO"
```

本机没有游戏目录时，会改用 NuGet 参考库（BepInEx 源的 `UnityEngine.Modules` 6000.3.17 + `R.E.P.O.GameLibs.Steam` 0.4.4-ngd.0）。游戏程序集公开参考库目前最新为 0.4.4，与目标游戏 v0.5.1 可能不完全一致。

离线预览：
```bash
cd tools/Preview
dotnet run -c Release
```

---

## 目录结构

- `src/Core/` — 与引擎无关的生成代码（像素贴图、体素、网格、岛屿、浮空岛、云、箱子、床）
- `src/Mobs/` — 赛道生物、音效、jumpscare
- `src/` — BepInEx 插件（Harmony 补丁、材质、场景搭建）
- `tools/Preview/` — 离线预览工具
- `thunderstore/` — Thunderstore 打包文件

---

## 可选音效

把 MP3 放到 `BepInEx/plugins/BlockIslandRace/sfx/`（可分子目录）。没有这些文件时，生物仍会出现，只是没有声音。`sfx/` 目录已加入 `.gitignore`，不会随仓库分发音效文件。

---

## 相关模组

- [**ArenaKeepRacing**](https://github.com/manyin6/ArenaKeepRacing) — 败者赛车（当前兼容 1.4.2）
- [**LoserRacePack**](https://github.com/manyin6/LoserRacePack) — 败者赛车 + 方块岛合包，方便一起开房安装

---

## 许可证

MIT License

---

**方块岛** — 让败者赛车跑在真正的我的世界里。
