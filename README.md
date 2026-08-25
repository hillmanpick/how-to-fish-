# How to Fish Settings Mod

`How to Fish` 单机游戏的可配置 Mod，提供不透明、圆角、大字体的中文 `F10` 面板。安装器是一个独立 EXE，会自动寻找 Steam 游戏目录、备份存档、安装或更新 Mod，然后启动游戏。

> 当前版本：`2.2.3`
> 适配：Windows x64、Unity `6000.4.4f1`、BepInEx 6 Mono、Steam 游戏版本（build `24911270`）

## 下载与使用

1. 从 [Releases](https://github.com/hillmanpick/how-to-fish-/releases/latest) 下载 `HowToFishModLauncher_2.2.3.exe`。
2. 双击启动器。如果没有自动找到游戏，选择包含 `How to Fish.exe` 的内层目录。
3. 点击“安装 / 更新并启动”。
4. 进入存档后按 `F10` 打开或关闭设置面板。

朋友只需要这一个 EXE，不需要安装开发工具，也不要求 Steam 库位于相同路径。

Windows 首次运行从网上下载的个人程序时可能显示 SmartScreen 提示，这是因为 EXE 没有商业代码签名。可以先核对 Release 中提供的 SHA-256，再选择“更多信息 → 仍要运行”。

`HowToFishModLauncher_2.2.3.exe` SHA-256：

```text
450FA65EAC2DF84EE52D1DDF49C3B5C2ED596034CA53B4952655B1BEFC1C04D8
```

## 2.2.3 界面

- 面板背景完全不透明，避免与游戏画面混在一起。
- 窗口、按钮、输入框采用圆角样式。
- 使用较大的中文字体，优先选择微软雅黑。
- “获取物品”使用游戏当前语言中的物品名称；游戏设置为中文时只显示中文名，不显示内部 ID。
- 开关直接显示“已开启 / 已关闭”，状态颜色不同。
- 去除 Unity 默认窗口和滚动条的白边，所有窗口状态都使用同一套深色背景。
- 所有倍率与速度均可直接输入，并显示允许的最小值和最大值；负数与越界值不会生效。
- 鱼饵从库存列表、`Resources/Baits` 和鱼竿默认配置三处汇总去重，分页显示完整总数；可添加的支持单独添加或“全部 +1”，鱼竿自带饵会标明无需添加。
- 启动器新增“自动搜索”和“手动选择”：自动读取 Steam 注册信息与 `libraryfolders.vdf`，扫描全部 Steam 库；找不到时在界面直接显示 Steam“浏览本地文件”的操作说明。
- 修复部分鱼竿默认饵缺少本地化字段时导致整个鱼饵列表中止；单个名称异常会安全回退，并提供“重试扫描鱼饵”。

## 功能

- 武器：伤害倍率、全部武器皮肤、准心、无限弹药、无需换弹、无后坐力、无散布、全自动、射速倍率。
- 生存：无限生命、保持满饱腹度、防御倍率。
- 金钱：按输入数量增加金钱。
- 移动：步行、奔跑、跳跃、游戏速度、飞行模式和飞行速度。
- 钓鱼：极品鱼、立即上钩、鱼不攻击、鱼不逃脱、鱼重量、收线速度、鱼线长度、抛竿力度、不消耗鱼饵。
- 世界：船速、怪物头部倍率、轮盘必胜、摇奖极品皮肤、Boss 上岸时间不限。
- 解锁：快捷栏位、船只装备、船只外观、武器皮肤和 Steam 成就。
- 工具：按中文名称获取游戏注册的钥匙、武器、鱼和物品，完整扫描并分页显示全部鱼饵，坐标传送。

所有持续功能默认关闭，倍率默认是 `1.0`。飞行模式使用 `W/A/S/D` 移动、`Space` 上升、`Left Ctrl` 下降。

## 启动器会做什么

- 自动扫描常见 Steam 库并允许手动选择游戏目录。
- 安装内嵌的 BepInEx 6 Mono 与本 Mod。
- 安装前把存档复制到游戏目录下的 `HowToFishModBackups`。
- 如果发现可能冲突的 `BepInEx\plugins\xmod`，会移动到 `DisabledMods`，不会删除。
- 通过 Steam URI 启动正版游戏。

启动器不会上传存档，不包含个人 Steam 账号或硬编码的电脑路径。

## 注意事项

- 这是面向单机游玩的非官方 Mod，请自行备份存档。
- “解锁 Steam 成就”是永久操作，本 Mod 无法撤销；只有在 `F10` 面板主动点击该按钮时才会执行。
- 增加金钱、解锁皮肤、船只和快捷栏会写入当前进度。
- 游戏更新后，内部类或方法可能变化。如果面板失效，请查看日志并等待适配更新。
- 不要同时启用多个修改相同数值的 Mod，否则效果可能叠加或冲突。

存档通常位于：

```text
%USERPROFILE%\AppData\LocalLow\Dazed Games\How to Fish\Saves
```

日志位于：

```text
游戏目录\BepInEx\LogOutput.log
%USERPROFILE%\AppData\LocalLow\Dazed Games\How to Fish\Player.log
```

正常加载时，BepInEx 日志会包含：

```text
How to Fish Settings Mod 2.2.3 loaded
```

## 卸载

删除以下文件即可停用本 Mod：

```text
游戏目录\BepInEx\plugins\HowToFishSettingsMod\HowToFishSettingsMod.dll
```

一次性写入存档或 Steam 的解锁不会自动回滚。启动器建立的备份可用于手动恢复存档。

## 从源码编译

Mod 源码位于 `src/HowToFishSettingsMod`，使用目标游戏目录中的程序集编译：

```powershell
powershell -ExecutionPolicy Bypass -File .\src\HowToFishSettingsMod\build.ps1 `
  -GameDirectory "D:\SteamLibrary\steamapps\common\How to Fish\How to Fish"
```

启动器源码位于 `src/HowToFishLauncher`。其中 `payload.zip` 是启动器的内嵌安装内容：

```powershell
powershell -ExecutionPolicy Bypass -File .\src\HowToFishLauncher\build-launcher.ps1
```

已验证的 `Assembly-CSharp.dll` SHA-256：

```text
FA8C6F47874E69FE07B9C978F35CC05372DF2BDD3535DE5F5FAC355F999A5762
```

## 开源与第三方组件

本仓库中的自编代码采用 [MIT License](LICENSE)。安装载荷包含 [BepInEx](https://github.com/BepInEx/BepInEx) 及其运行依赖；Harmony 来自 [Harmony](https://github.com/pardeike/Harmony)。这些第三方组件分别遵循其上游许可证。本项目与游戏开发者及上述项目均无隶属关系。
