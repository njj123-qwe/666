# 下班了，捞人！ · 反加班 0.4.0 源码

这个包包括 Windows 试玩版的源代码、游戏内资源、构建工具和自动测试。另附共享规则和 Unity 原型工程。概念图、演示视频和已经编译好的游戏分别保存，构建 Windows 试玩版不依赖这些文件。

## 从零编译

完整解压到一个空目录，例如 `E:\OffDuty`。打开 PowerShell 7，进入包含 `tools`、`Windows`、`Game`、`Rules` 的文件夹。使用 64 位 Windows 和 .NET Framework 4.8 自带的 C# 编译器，运行画面还要有可用的 OpenGL 显卡驱动。Windows 构建不依赖 Unity 编辑器。

```powershell
$player = "build/Windows/OffDuty-" + [Guid]::NewGuid().ToString("N")
./tools/Build-Desktop.ps1 -Output $player
./tools/Test-Play.ps1 -Case Showdown
./tools/Test-Tower.ps1 -Case Showdown -Folder $player
./qa/tower/VerifyRelease.ps1 -Folder $player
```

生成目录必须全新。成功后打开 `$player` 指向的文件夹，双击 `OffDuty.exe`，保留旁边的 `Data` 和 `试玩说明.txt`。想看玩法，可在源码里打开 `Windows/四层公司试玩说明.txt`。

## 改玩法从哪里开始

| 想改的内容 | 文件 |
|---|---|
| 选部门、换工位和保存行程 | `Rules/Runtime/TowerDraw.cs`、`TowerTicket.cs` |
| 扩建和暗室入口 | `Game/Assets/OffDuty/Portable/DepartmentLayout.cs`、`AnnexPlan.cs` |
| 补给、部门机关、伤害与击退 | 同目录的 `ShowdownPlay.cs`、`DepartmentPlay.cs`、`ManagerFight.cs`、`DeskWeapons.cs` |
| 图鉴与本机存档 | 同目录的 `StampBook.cs`、`Windows/CollectionDisplay.cs` |
| 网络传输 | `Game/Assets/OffDuty/Net/ShowdownWire.cs`、`TowerWire.cs` |
| 模型、动作、声音和提示 | `Windows/RivalCostume.cs`、`RivalActing.cs`、`SupplyModels.cs`、`ShowdownAudio.cs`、`ShowdownHud.cs` |

一局由房主决定结果。设备和界面读取这一局的状态。要加新道具，请一起核对 `ShowdownFrame.cs` 里的取值范围、`ShowdownWire.cs` 的编解码与本地预测，并在 `qa/play` 增加拾取、使用和联机测试。收藏位与老存档一一对应，已有位不要改号。要扩充当前三十枚的结构，记得处理存档迁移、界面容量和通信版本。

## 完整复测

接着在同一个 PowerShell 窗口运行。画面测试需要可创建 OpenGL 窗口的 Windows 桌面。测试输出在当前项目的 `tmp`，不需要玩家自己的收藏存档。

```powershell
./tools/Test-Rules.ps1 -Case All
./tools/Test-Play.ps1 -Case All
./tools/Test-Desktop.ps1 -Case All
./tools/Test-Tower.ps1 -Case All -Folder $player
```

联机用本机回环，正式多人试玩还需要几台机器连同一可信局域网。要另外录制这版的操作演示，给 `Test-Tower.ps1 -Case Showdown` 再传入 `-Encoder` 和本机 FFmpeg 的完整路径。源码包不包含编码器。

打包新源码可运行 `./tools/Export-TowerSource.ps1 -Output output/my-source.zip`，使用尚不存在的文件名。
