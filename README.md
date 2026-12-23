# Quick Presets · 地图与掉落预设

在《Stick Fight: The Game》中分别保存官方地图和武器掉落设置。按 **左 Ctrl + P** 打开预设面板，同一套地图可以搭配不同的掉落预设。

## 安装

1. 退出游戏，确认已安装 [BepInEx 5](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5)。本版使用 5.4.23.5 编译和测试。
2. 从 [Releases](https://github.com/Kruziikloksu/stick.plugins.quickpresets/releases/latest) 下载 `QuickPresets-版本号.zip`，将压缩包里的 `BepInEx` 文件夹合并到含有 `StickFight.exe` 的游戏目录。
3. 核对安装位置为 `BepInEx/plugins/QuickPresets/QuickPresets.dll`，确保只加载一份插件。快捷键可在 `BepInEx/config/local.stickfight.quickpresets.cfg` 中修改。

## 保存与切换

先在原版菜单调好设置，再按左 Ctrl + P 进入对应页，点击「保存当前设置」并命名。可重命名、覆盖或删除预设。点击「应用」切换，当前预设会标记为「使用中」。手动改动该页记录的设置后，标记会消失。

| 页签 | 保存内容 | 应用效果 |
| --- | --- | --- |
| 官方地图 | 官方分类、单张地图开关、随机或顺序选图 | 下次选图使用新设置。保留工坊和本地地图的开关。 |
| 武器掉落 | 原版菜单公开的武器分类、单项开关和掉落频率 | 对局中更新掉落池及计时，保留菜单以外项目的开关。 |

联机时沿用游戏的设置权限，请由有权限的房主应用。若没有可选地图，游戏可能回退到全部地图。聊天或地图编辑器开启时无法打开面板。

## 分享

点击「复制码」，将完整字符串发给对方。对方复制后，在对应页点「剪贴板导入」，确认名称再点「应用」。导入只保存预设，不会立即改动当前对局。

| 类型 | 分享码前缀 | 本地目录 |
| --- | --- | --- |
| 地图 | `SFP-M2:` | `BepInEx/config/QuickPresets/Maps/` |
| 掉落 | `SFP-D2:` | `BepInEx/config/QuickPresets/Drops/` |

分享码包含预设名称和开关数据，不包含地图文件。备份时保留两个目录中的 `.sfp` 文件即可。

## 构建与测试

需要 Windows、.NET SDK、PowerShell 和已安装 BepInEx 5 的游戏目录。首次还原依赖需要访问 NuGet。将示例路径换成本机游戏目录。

```powershell
$env:STICKFIGHT_GAME_DIR = 'D:\SteamLibrary\steamapps\common\StickFightTheGame'
dotnet build .\QuickPresets.csproj -c Release
.\Tests\Run.ps1
```

生成文件为 `bin/Release/net35/QuickPresets.dll`。测试使用模拟菜单和临时目录，覆盖预设读写、分享码、选图和掉落设置。

## 使用许可 / License

© 2026 Kruziikloksu。本项目采用[个人非商业使用许可（中英双语）](LICENSE.md)。允许个人非商业使用、学习和本地修改。可免费转发完整、未改动的官方安装压缩包，须注明插件名、作者和本仓库链接。发布修改版、重新打包或商用须先取得作者明确书面许可。

Personal, non-commercial use, study and local modification are permitted. You may share the complete, unchanged official installation archive for free with the plugin name, author credit and repository link. Modified releases, repackaging and commercial use require prior written permission. See the [full bilingual license](LICENSE.md).

## 依赖

运行依赖游戏本体、Unity、BepInEx 5 和加载器提供的 [HarmonyX](https://github.com/BepInEx/HarmonyX)。这些组件与构建用的 .NET Framework 参考程序集均未打包分发。
