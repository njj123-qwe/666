# W4b　单人和合作的声音、交接与盖章

2026-12-16，Windows 10.0.26300.0 x64，PowerShell 7.7.0，Framework64 csc 14.8.10001.0，C# 5，桌面警告视为错误。只读正式程序的混音样点和私有 WGL 后缓冲。房间只连 127.0.0.1，使用空档案或每次新建的临时档案，没有打开声卡、录制系统声音、使用真人输入、修改防火墙或系统设置。

[正式测试包](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/OffDuty%20Windows/) · [截图和声音目录](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/) · [完整桌面日志](../../tmp/development/off-duty/W4b/24-desktop-all.log) · [实现报告](../../tmp/development/off-duty/W4b-report.md)

## 怎么看画面

| 实际操作 | 结果与画面 |
| --- | --- |
| 小方进绿区，停稳 1 秒 | [按住](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-hold.png) 可继续握着，也能松手放下。[点按](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-tap.png) 再点左键才主动放下。保持和主动放下两局都计 100。旧版两张提示区域相同，修正后 3,376 个亮度样点不同。 |
| 房主握把，队员在旁 | [停稳能接小方](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-busy.png)，[车在动时等停稳](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-moving.png)，[松开后能推车](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-free.png)。司机太近被镜头隐藏时，提示里仍有玩家编号。 |
| 队员握把，房主在旁 | [2 号握着车把](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-guest-driving.png)，[放开后房主可接](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-host-can-drive.png)。 |
| 发起收工 | [房主倒数](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-vote-host.png) 和 [队员按 Q](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-vote-guest.png)。实测只有队员能取消，取消后有冷却。另看 [投票时急转](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/C2-turn-vote-driver.png) 和 [取消后急转](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/C2-turn-continued-driver.png)，方向斜纹仍保留。 |
| 正常同车双人 | [房主](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-live-host.png) 和 [客机](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-live-guest.png) 看到同一步 +30，累计 230 分。 |
| 客机跳过盖章当步 | [房主](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-late-host.png) 和 [客机](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-late-guest.png) 都显示 +30。此前同一路线的 [旧客机](../../tmp/desktop/test-607ea1520eec44deb4589a0525229948/Frames/W4b-late-guest.png) 只显示两人一起盖章。 |
| 客机开车，房主短暂停顿 | [房主](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-host-stall-host.png) 和 [客机](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-host-stall-guest.png) 仍然显示 +30。 |
| 同步徒手送两人 | [房主](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-hand-host.png) 和 [队员](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-hand-guest.png) 得 200，没有 +30。同一局先拿 230，随后徒手送两人，[房主](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-after-cart-host.png) 与 [队员](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-after-cart-guest.png) 共 430，不重复奖励。[再送单人](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-after-pair.png) 只显示这次送达。 |
| 结算首帧 | [超时](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-receipt.png)、[房主全员送达](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-all-host.png)、[队员全员送达](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-all-guest.png)。5 人共 600 分，仅含全员 +100。红章下沿在 y=290，分数条从 298 开始。上沿垫纸区实测 582 个浅色像素。 |

## 可复听的 QA 样本

全部是 48 kHz、单声道、有符号 16 位 PCM，直接按正式混音器输出顺序写 WAV。样本不进发布包。以下数值以 32767 为正峰值上限，RMS 可用来对比平均强弱。

| 路线 | 实测 |
| --- | --- |
| [关门的钟声](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-door.wav) | 起始半秒静音，4 秒测得 4 次轻响，峰值 608。另保留 0.2 秒尾音。不同班表种子、无效班表练习局的门外样点完全一样。 |
| [开门，步行，顶墙，停住](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-walk.wav) | 2.5 秒走 11.25 米，8 次脚步。每回调 20 毫秒与 100 毫秒均为 503.92 RMS，峰值 4523。音量 80% 调到 40% 后为 251.88 RMS，峰值 2261。原地、受阻、停住的检查区间峰值均为 0。 |
| [空车加速和刹停](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-caster.wav) | 慢行、快行、制动、停稳分别为 226.64、543.77、1427.64、0.00 RMS。 |
| [站在返岗同事旁](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-return.wav) | 来电无人处理，同事跑回工位。跳过返岗提示头 0.24 秒，随后 1.12 秒有 6 次更密的脚步，379.91 RMS，峰值 3907。角色回到工位后恢复静音。 |
| [房主自己推车](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-cart-p1.wav) · [队员自己推车](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-cart-p2.wav) | 两端各有 100/100 个高速采样块清晰可测。另一端静止、原地转向、停车、扶车分别为 0 峰值。两端各走 9 米测得 7 次脚步，重复轮询没有多播。 |

### 整局满音量

三次完整的键鼠路线，每次送 3 人后长按 E 收工，得 300 分。逐个样点比较每步一次 960 样点和重复呈现后两次各 480 样点。以每 20 毫秒 RMS ≥ 32 为约 −60 dBFS 的有声门槛，统计只用于比较，不能代替听感评分。

| 样本 | 步数 | 达到门槛 | 满音量峰值 | 削波 | 分块差异 |
| --- | ---: | ---: | ---: | ---: | ---: |
| [电话 M1K](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-trip-M1K.wav) | 1,533 | 695 | 17,220 | 0 | 0 |
| [椅子 T2P](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-trip-T2P.wav) | 1,567 | 731 | 16,170 | 0 | 0 |
| [打蜡 W1K](../../tmp/desktop/test-aab1b7b3b3974f7f8fc1fd9192951551/Frames/W4b-trip-W1K.wav) | 1,660 | 704 | 16,590 | 0 | 0 |

在七类原音起始的 120 毫秒内，对照打包 WAV 和同一帧只混合原提示的输出。开门、电话、上车、椅群、打蜡、盖章测得的波形相关系数均为 1.0000。打滑和高速车轮同响时，原声与加入车轮后的相关系数 0.99435，原声比新增车轮强 19.4 dB。第一版同段为 0.97323、12.6 dB，随后减弱提示音下方的车轮声。上述数值来自这三条实际路线，并非所有事件组合的上限。


## 前后复测

| 问题 | 第一次复现 | 修正后 |
| --- | --- | --- |
| 操作提示、联机交接和得分 | [01](../../tmp/development/off-duty/W4b/01-controls-red.log) 盖章在第 953 步，客机第 958 步才看到，奖励标签记在 −100。点按和按住提示没有差异。结算章下沿到 297。[02](../../tmp/development/off-duty/W4b/02-busy-red.log) 接人可用时没有司机编号位置。 | [03](../../tmp/development/off-duty/W4b/03-controls.log) 三项通过，编号区域 1,967 个深色像素。[20](../../tmp/development/off-duty/W4b/20-role-stall.log) 附加客机开车，房主停顿和收工检查通过。 |
| 结算章上沿 | [16](../../tmp/development/off-duty/W4b/16-receipt-red.log) 深色表头压住红章，上沿没有浅色分隔。 | [17](../../tmp/development/off-duty/W4b/17-receipt.log) 首帧保留浅色衬底，章的下沿未进入分数条。 |
| 日常动作和失焦 | [04](../../tmp/development/off-duty/W4b/04-foley-red.log) 步行静音，测试车碰到办公桌无法跑到全速。改用中央通道后 [05](../../tmp/development/off-duty/W4b/05-foley-red.log) 走、推、返岗和门外全静音。[06](../../tmp/development/off-duty/W4b/06-room-red.log) 房主和队员各 0 次脚步，高速 0/100，客机切回时旧来电峰值 11,910。 | [07](../../tmp/development/off-duty/W4b/07-foley.log) 和 [08](../../tmp/development/off-duty/W4b/08-room.log) 新增行进声通过。最终客机切回峰值 0。 |
| 打滑提示被遮 | [09](../../tmp/development/off-duty/W4b/09-mix.log) 三局打滑起音相关系数和强度差均低于测试门槛 0.98 和 16 dB。 | [10](../../tmp/development/off-duty/W4b/10-mix.log) 及 [22](../../tmp/development/off-duty/W4b/22-mix.log) 通过，整局按块拆分与重复状态共比较 4,569,600 个样点，全相同。 |
| 停下与重新开始 | [18](../../tmp/development/off-duty/W4b/18-boundaries.log) C# 5 拒绝测试中同一条 var 的多个声明，改为显式 short[]。 | [19](../../tmp/development/off-duty/W4b/19-boundaries.log) 和 [21](../../tmp/development/off-duty/W4b/21-boundaries.log) 通过。推车首个 480 样点加 48,000 样点大块的 CLR 线程分配计数增量为 0。未续报位移时尾声停止。第 8999 步步声 612.93 RMS，下步超时和重开幕静音。 |
| 验包 | [27](../../tmp/development/off-duty/W4b/27-check.log) 独立检查用的相对路径与已有验包脚本的完整路径比较，误判程序自身为多余文件。 | [28](../../tmp/development/off-duty/W4b/28-check.log) 同一包改传完整路径通过，附所有 WAV 格式、时长和散列。 |

### 最后一次全套运行

- [桌面](../../tmp/development/off-duty/W4b/24-desktop-all.log) 的原始结尾为 `PASS desktop 30 case(s)`。其中 W4Device 明确打印 `SKIP hardware. Explicit -Case W4Device only.`。三局静音路线峰值全为 0。第 9000、8999 步的压哨章峰值分别为 6,887、7,058，原波形相关系数均为 1.00000。M/T/W 在 8999 步尚有预警，抵达结算时峰值全为 0，各唤醒一次清队列。
- 同一轮 W4bControls 的停车窗口实测正常 34 毫秒、客机停顿 143 毫秒、房主停顿 106 毫秒。两端都把奖励记在原盖章步 1025、953、941。客机分别到 1025、958、945 步才呈现。C2News 在普通、长按、倒数、取消四种急转状态下，两端左侧均测得 630 个黄色像素。C1Process 分进程两人两局分别 430、430 分，四人一局 630 分。C2Delay 的 10 局多人延迟和 1 局只余房主均无结果差异。
- [规则](../../tmp/development/off-duty/W4b/25-rules-all.log) 6 组通过，含无车无事件硬性要求的 264 局最低人数过关。[共享玩法](../../tmp/development/off-duty/W4b/26-play-all.log) 23 组通过，含同一步争抢和停稳 15 步后接人。
- [独立验包](../../tmp/development/off-duty/W4b/28-check.log) 通过，21 个文件共 1,420,873 字节，原有模型和 7 个原声 WAV 保留。程序 SHA-256 为 `AE19DA8845AC58DE90CA7D062BF9CCEC2FEBB203A17ED658B492A6AF8C1B42B6`。23 张 W4b 图片与 9 个 WAV 单独存放在同级 Frames 目录。

### 帧耗时

AMD Radeon(TM) 610M，OpenGL 4.6，隐藏窗口。W4Clock 每档预热 24 帧后测 500 帧，以下耗时单位均为毫秒。完整帧包括绘制、glFinish 和 SwapBuffers。

| 客户区 / 多重采样 | 输入、步进与混音 P95 | 完整帧中位数 | P95 | 最慢 | ≤16.67 毫秒 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1920×1080 / 4× | 0.091 | 27.547 | 67.785 | 215.836 | 98/500 |
| 1920×1080 / 2× | 0.094 | 8.097 | 18.761 | 65.339 | 467/500 |
| 1280×720 / 4× | 0.082 | 6.162 | 7.444 | 10.742 | 500/500 |

不能宣称 1080p 稳定 60 帧。声卡实际输出、硬件延时、真人听感、可见窗口和不同电脑之间的局域网体验仍待验证。本次仅测 Windows 本地处理和本机环回。测试生成的原始图、音和程序位于 tmp，清理临时目录后需重跑才会重新生成，目录名随运行改变。

## 实际命令

在 `E:\steam游戏` 执行。焦点用例多次运行的顺序和退出码见 [原始日志目录](../../tmp/development/off-duty/W4b/)。最后两个脚本固定核验这一次的包，前一个保留失败现场。

```powershell
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4bControls
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4bFoley
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4bRoomAudio
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4bMix
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4Audio
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4Input
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4bBoundaries
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case All
pwsh.exe -NoProfile -File tools/Test-Rules.ps1 -Case All
pwsh.exe -NoProfile -File tools/Test-Play.ps1 -Case All
pwsh.exe -NoProfile -File tmp/development/off-duty/W4b/27-check.ps1
pwsh.exe -NoProfile -File tmp/development/off-duty/W4b/28-check.ps1
```
