# Hobo Auto QTE Success

Unofficial BepInEx 6 (IL2CPP) plugin for **Hobo: Tough Life 1.20.010** that makes the
game's slider QTE skill checks succeed automatically.

《Hobo: Tough Life》（乞丐模拟器）1.20.010 的 QTE 自动成功插件。滑条 QTE 不用再卡时机，
按一下判定键就会按成功结算；默认开启，游戏内可以随时按 **F8** 关闭/重新开启。

> 非官方 Mod，与 Perun Creative 无关。Not affiliated with Perun Creative.

## 中文说明

### 功能

- 强制滑条 QTE 使用成功结果 `UI.MiniGameContent.Result.good (3)`，跳过原版的位置判定。
- 默认开启；游戏内按 **F8** 可随时切换开/关。
- 开关状态保存在 `BepInEx\config\com.dsh.hobotoughlife.autoqte.cfg`。
- 只修改内存里的判定结果，不改存档，也不修改游戏本体文件。

### 兼容版本

- **已测试**：Steam `Hobo: Tough Life 1.20.010_0306142909`（Unity 2020.3.35f1，IL2CPP）。
- 加载器：BepInEx 6.0.0-be.794（Unity IL2CPP，Windows x64）。
- 其他游戏版本没有测试；如果游戏更新了 QTE 相关方法，插件会在日志里报错而不会强行打补丁。

### 安装

1. 安装 **BepInEx 6（Unity IL2CPP，Windows x64）** 到游戏根目录。
   官方开发构建：<https://builds.bepinex.dev/projects/bepinex_be>
2. 先启动一次游戏再退出，让 BepInEx 生成配置文件与 `BepInEx\interop` 程序集。
3. 从本仓库的 [Releases](https://github.com/Fool1st/hobo-tough-life-auto-qte/releases/latest)
   下载 `HoboAutoQTE.dll`，放到：

   ```text
   <游戏目录>\BepInEx\plugins\HoboAutoQTE.dll
   ```

4. 从 Steam 正常启动游戏。进入存档后触发 QTE，直接按平时按的判定键（左键或 E）即可。

配置示例（`.cfg`）：

```toml
[General]
Enabled = true
ToggleKey = F8
```

### 启动日志

`BepInEx\LogOutput.log` 中应该看到：

```text
[Info   :Hobo Auto QTE Success] [AutoQTE] Patched UI.MiniGameFieldGenerator.getFieldAtPosition(Int32).
[Info   :Hobo Auto QTE Success] [AutoQTE] Auto-success is ON. Press F8 to toggle.
[Info   :Hobo Auto QTE Success] [AutoQTE] Hotkey component registered.
```

第一次触发 QTE 时会多出一行：

```text
[Info   :Hobo Auto QTE Success] [AutoQTE] First QTE judgement forced to Good (success). Auto-success is working.
```

按 F8 切换时会出现 `Auto-success switched ON/OFF` 日志。

### 原理

原版滑条 QTE 最终调用：

```csharp
UI.MiniGameFieldGenerator.getFieldAtPosition(int position)
```

该函数根据指针位置返回 `good (3)` 或 `bad (1)`。插件用 Harmony 前缀：

```csharp
private static bool ForceSuccessPrefix(ref MiniGameContent.Result __result)
{
    if (!Enabled.Value) return true; // 执行原版逻辑
    __result = MiniGameContent.Result.good;
    return false;                    // 跳过原版判定
}
```

**版本细节**：1.20.010 的枚举里仍有 `excellent (4)`，但原版 `getFieldAtPosition` 已经
不会再返回它，QTE 的各个监听器也没有处理 4 的成功分支（例如翻垃圾桶 QTE 对 4 直接
空返回）。所以这里必须返回当前版本实际使用的成功值 `good (3)`。v1.0.0 曾使用
`excellent`，日志虽显示拦截但游戏不结算，已在 v1.0.1 修复并实测通过。

### 从源码构建

需要 .NET SDK 6+、本体游戏，以及已启动过一次的 BepInEx 6 IL2CPP。
仓库不包含游戏程序集或 BepInEx 二进制，编译时直接引用本机游戏目录下的
`BepInEx\core` 与 BepInEx 自动生成的 `BepInEx\interop`。

```powershell
# 自动查找 Steam 游戏目录：
.\build.ps1

# 或显式指定游戏目录：
.\build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\Hobo Tough Life"
```

如果本机 PowerShell 执行策略禁止运行脚本，可以用：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

也可以手动执行：

```powershell
dotnet build .\src\HoboAutoQTE\HoboAutoQTE.csproj -c Release `
  -p:BepInExDir="C:\Program Files (x86)\Steam\steamapps\common\Hobo Tough Life\BepInEx"
```

编译结果：`src\HoboAutoQTE\bin\Release\HoboAutoQTE.dll`。

### 已知限制

- 只在单人模式实测；联机请自行评估（建议只在单人存档用）。
- 只覆盖使用 `MiniGameFieldGenerator.getFieldAtPosition` 的滑条/QTE 小游戏；
  如果某个剧情或小游戏使用完全独立的判定函数，则不在覆盖范围内。
- 游戏更新后方法名/布局可能改变，以日志里的 `Patched ...` / `Could not find ...` 为准。
- 使用 Mod 前建议先备份存档。

### 卸载

关闭游戏，删除 `BepInEx\plugins\HoboAutoQTE.dll` 即可。要恢复原版判定也可以先按 F8
或在配置里把 `Enabled` 设为 `false`。

---

## English

### What it does

**Hobo Auto QTE Success** is a small BepInEx 6 plugin for the Unity IL2CPP Windows build
of *Hobo: Tough Life* 1.20.010. It Harmony-patches
`UI.MiniGameFieldGenerator.getFieldAtPosition(int)` and returns
`UI.MiniGameContent.Result.good` while enabled, so timing/QTE skill checks succeed
regardless of pointer position. Press **F8** to toggle it in-game.

### Install

1. Install BepInEx 6 IL2CPP (Windows x64) into the game folder and launch the game once.
2. Download `HoboAutoQTE.dll` from the Releases page.
3. Drop it into `BepInEx\plugins\`.
4. Launch the game normally. The config file is
   `BepInEx\config\com.dsh.hobotoughlife.autoqte.cfg`.

Requires BepInEx 6 and the game's BepInEx-generated interop assemblies to build from source.
Build with `.\build.ps1` or `dotnet build ... -p:BepInExDir=<game>\BepInEx`.

### Technical note

In build 1.20.010 the native method only returns `good` (3) for success or `bad` (1).
The enum still contains `excellent` (4), but the minigame listeners have no success branch
for it (the bin QTE treats it as a no-op). Always force `Result.good` on this build.

### Limitations

- Tested only on Steam build `1.20.010_0306142909`, single-player.
- Only QTEs that evaluate through `MiniGameFieldGenerator.getFieldAtPosition` are covered.
- If the game updates and the method cannot be found, the plugin logs an error and leaves
  the game untouched.
- Back up your save before using mods.

## Credits

- **BepInEx** and **HarmonyX** for modding support.
- Reverse-engineering lead: the community's older pre-IL2CPP QTE patches targeted the
  same `getFieldAtPosition` function; v1.0.1 corrects the success value for 1.20.010.
- No game assets or game assemblies are redistributed in this repository.

## License

[MIT](LICENSE)
