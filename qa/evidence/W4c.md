# W4c　客机司机转向和松手

2026-12-16，Windows 本机回环。载人推车时，原来司机会停两三步再跳到新位置。现在同一趟路上，画面每 20 毫秒最多转 **2.75°**，司机最多移动 **0.119 米**，车最多移动 **0.104 米**。正常回环时车和司机的画面晚约 40–60 毫秒。坐稳后，原地转向时乘客笑脸的横向抖动峰值从 2.419 降至 0.024 像素。房主仍负责碰撞、抓放、事件、计时和结算。

[首次转头修正版](../../tmp/desktop/test-032df86d2e514b5db34240b59d7d62a7/OffDuty%20Windows/) · [先前录像测试包](../../tmp/desktop/test-62877e5045eb49148ba851276352d498/OffDuty%20Windows/) · [10 秒双视角录像](../../tmp/check-room/1f7954225de44990a5d01e2e5cea2f40/Frames/一起下班.mp4) · [实现与自查记录](../../tmp/development/off-duty/W4c-report.md) · [原始日志](../../tmp/development/off-duty/W4c/)

**跨显卡复测已通过。** 最初的录像和座位数据来自 Radeon 610M。后续 NVIDIA RTX 5070 Ti Laptop 的 [首次独立全套](../../tmp/desktop/test-4e42730cd1aa4ed3bd8d67c267d370c2/) 在 `W3PlaybackCase` 报错 `Redraw changed motion`。只画背景也能复现。已补强重绘检查并重跑全套，详见末节。NVIDIA 上的座位偏移峰值为 0.111 像素。此后又复测了侧面握车把时首次转头的情况，见最后一节。

## 两个人看到的画面

上半屏是站在电梯口的房主，下半屏是握把的队友。两个正常的 Windows 游戏控制器通过本机 TCP 通信。操作由 QA 脚本经游戏键鼠入口送入，实际从隐藏 WGL 窗口读取 500 对画面，在本机编码为 1080×1920、每秒 50 帧。声音来自队友的游戏内混音。未录制桌面、麦克风或系统声音。

| 录像时间 | 从成片解出的同一帧 |
|---|---|
| 4.16 秒 | [房主看见队友推车，队友双手握住横杆](../../tmp/development/off-duty/W4c/final-208.png) |
| 5.98 秒 | [直行接近电梯，乘客仍在车上](../../tmp/development/off-duty/W4c/final-299.png) |
| 6.68 秒 | [急转中，两边左侧都有黄色斜纹](../../tmp/development/off-duty/W4c/final-334.png) |
| 6.70 秒 | [乘客开始滑落，座位立即清空](../../tmp/development/off-duty/W4c/final-335.png) |
| 6.80 秒 | [车和乘客沿各自路线移动](../../tmp/development/off-duty/W4c/final-340.png) |
| 7.10 秒 | [司机松开把手，乘客进入盖章区](../../tmp/development/off-duty/W4c/final-355.png) |
| 8.54 秒 | [双方都显示 5 人、600 分、42.58 秒、滑落 1 次](../../tmp/development/off-duty/W4c/final-427.png) |

[录像校验](../../tmp/development/off-duty/W4c/37-movie-check.log) 逐一解码 500 帧并验证时间。102 张同一时刻的原始窗口截图与成片对照，平均亮度差 0.26/255，最大 0.41/255。6.70 秒滑落，8.04 秒全员收工。10 毫秒声音包络相关度 0.999990，最佳对齐 0 毫秒。[渲染日志](../../tmp/development/off-duty/W4c/35-reel.log) 记录 10 秒片段用时 32.82 秒，不能据此推算实时帧率。重新解码成片后，逐张比对上表 7 个帧号的 RGB 像素摘要，7 张都与链接中的 PNG 一致。

滑落时画面变化很大。第 334 帧里，司机能看见小方正脸，两只手仍在车把上。第 335 帧里，小方转身滑出，司机看见他的背，座位栏在同一帧变空，车把仍在原处。第 340 帧里，小方的头短暂挡住司机视线中部。第 355 帧司机已松手，双方都显示“停稳盖章”。这是录像里的急转滑落动作。坐稳时的抖动单独用下方 W4cSeat 测量。

## 修改前后

同一类正式操作在同一时刻读取房主、司机已签收位置和实际绘制的司机位置。统计保留所有游戏步，按跨越 ±π 的最短角求转角。对准车把后的普通行驶不加入鼠标转头。另测左右转、抬头低头、按住和点按两种抓握方式。

| 12 趟载人路线，1,794 个样本 | [原始记录](../../tmp/check-room/2ca97ffd6604434c81890d0f588217de/driver.csv) | [本次复测](../../tmp/check-room/baba1ffceafd47c7baf82ab0f98e51d0/driver.csv) |
|---|---:|---:|
| 房主每步转角峰值 | 2.7502° | 2.7502° |
| 司机每步转角峰值 | 8.2506° | 2.7502° |
| 司机每步平移峰值 | 0.3501 米 | 0.1191 米 |
| 车每步平移峰值 | 0.3120 米 | 0.1040 米 |
| 司机转过 3.2° 的次数 | 190 | 0 |
| 司机超过 0.17 米或车超过 0.14 米 | 496 | 0 |
| 司机画面转过 0.1° 的步数 | 236 | 530 |
| 房主转角大于 0.1° 而司机转角小于 0.01° 的步数 | 284 | 98 |
| 司机累计转角 | 1,419.9216° | 1,419.9216° |
| 司机与房主实际位置的最大差距 | 0.2335 米 | 0.3522 米 |
| 司机与自己已签收位置的最大差距 | 0 米 | 0.3521 米 |

房主 516 个转向步被分摊到画面的邻近时刻，转角总量没变。逐行核对 12 趟载人路线，98 个未同步转动的样本都在各段转向开始的前 3 步，分别有 36、36、26 个。司机与握把、乘客与座位的位置偏差均为 0。正常行驶的车和司机画面比最近收到的房主步号晚约 2–3 步，即 40–60 毫秒。原地左右各转 150 步的正常回环里，房主已经转动但司机还没有转动的时刻仍有 5 个，集中在启动和换向。鼠标仍直接改变观察方向。权威握把状态、座位和事件提示不跟着延迟。

| [48 组独立原地转向](../../tmp/check-room/13865151bbf94f5a9c45830cd075f255/pivot.csv) | 每组画面转向次数 | 每组超过 3.2° 的次数 | 最大单步车体转角 | 对房主最大角度差 |
|---|---:|---:|---:|---:|
| [原版本正常回环](../../tmp/check-room/5c1ef6a4fb004e7caf0c779a8853d27e/pivot.csv) | 121 | 119 | 8.2506° | 5.5004° |
| 本次正常回环，12 组 | 302 | 0 | 2.7502° | 8.2506° |
| 模拟固定往返 100 毫秒，12 组 | 303 | 0 | 2.7502° | 16.5012° |
| 同一往返时延，双向每 50 次各有一次额外阻塞 100 毫秒，24 组 | 280 | 7 | 13.7510° | 24.7518° |

所有组停止后的方向差、把手位置差和无新消息的零时长刷新变化均为 0。正常回环与固定时延的鼠标相对瞄准误差在 0.00001° 以内。[逐步记录](../../tmp/check-room/13865151bbf94f5a9c45830cd075f255/spin.csv) 中，重传阻塞时鼠标相对水平瞄准、俯仰误差峰值分别为 2.8648°、1.7189°，与原版本相同。原地转向时，司机与房主记录的实际位置相差最多 0.1669 米，固定往返延迟下为 0.3329 米，重传阻塞时为 0.4972 米。**短时积压仍会卡顿**。这里模拟了 TCP 消息的延迟和重传阻塞，没有改动网卡或系统丢包设置。

- [松手 120 组](../../tmp/check-room/df3522806b0d40e2b199e7130fccc689/coast.csv) 涵盖满速、短刹、停稳、边走边松手。原测试版 [已有 80 组倒退](../../tmp/check-room/88c466bf606c4580a7eafa12c5e5919a/coast.csv)。本次 0 组倒退或越限，司机单步峰值分别为 0.162、0.147、0.090 米。车体峰值 0.104 米。
- [160 组不同时钟](../../tmp/check-room/3e122e65385547b084d95e032c72d96c/cadence.csv) 实际调用两个控制器，用虚拟刷新时钟模拟主机 30–120 Hz、客户 15–144 Hz 和不同先后顺序。主机至少 50 Hz 且客机至少 30 Hz 时，25,184 个稳定转向画面中 109 个未转动，0 个超过两倍转速。包含较低刷新率时为 33,680 帧、832 个未转动、501 个快转，最慢首次响应 200 毫秒。正式 W4cPace 的 6 组输入间隔中，首次转动为 33–134 毫秒，双方都按 20 毫秒刷新时为 100 毫秒。这个数包含等待输入与快照的时间。
- [接近把手](../../tmp/development/off-duty/W4c/08-pace.log) 时，近处一步可达会在房主确认的同一步贴住。远处从侧面靠近 1.91 米，自动转正每步峰值从 0.51 降到 0.17 弧度，与单机对齐速度一致。
- [碰撞、恢复和换人](../../tmp/development/off-duty/W4c/17-contact-edges.log) 实测满速 5.2 米/秒撞椅两次，镜头最大单步 0.17 米，额外转角 0。接触墙体 162 步，扶正第 60 步生效。急转预警、提议收工和滑落分别在 2042、2052、2064 步，Q 有效。另一次由 2 号退出、3 号接手，下一班 3 号换成 2 号正常开局。

## 复测命令和结果

在 `E:\steam游戏` 执行。Windows 10.0.26300.0，PowerShell 7.7.0，Framework64 csc 14.8.10001.0，通用层与 Windows 测试均以 C# 5 编译。每个构建脚本都产生新的临时路径。以下目录名记录本次实际输出。

```powershell
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4cDriver
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4cRelease
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4cPace
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4cContact
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4cSeat
pwsh.exe -NoProfile -File tools/Test-Rules.ps1 -Case All
pwsh.exe -NoProfile -File tools/Test-Play.ps1 -Case All
pwsh.exe -NoProfile -File tools/Check-UnitySources.ps1
pwsh.exe -NoProfile -File tmp/development/off-duty/N1-process.ps1
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case All
```

| 真实操作测试 | 改动前失败 | 同命令改动后通过 |
|---|---|---|
| W4cDriver 载人行驶和原地转向 | [02](../../tmp/development/off-duty/W4c/02-driver-red.log) 载人 20 步转向仅显示 10 次，平移峰值 0.3501 米 | [03](../../tmp/development/off-duty/W4c/03-driver.log) 显示 25 次，平移峰值 0.1191 米，转角总量一致 |
| W4cRelease 松手 | [04](../../tmp/development/off-duty/W4c/04-release-red.log) 30 组有 20 组前冲和倒退 | [05](../../tmp/development/off-duty/W4c/05-release.log) 两项均为 0 |
| W4cPace 靠近和不同刷新速度 | [07](../../tmp/development/off-duty/W4c/07-pace-red.log) 近处迟了 3 步，远处转正跳到 0.51 弧度 | [08](../../tmp/development/off-duty/W4c/08-pace.log) 分别为 0 步、0.17 弧度 |
| W4cContact 椅群 | [13](../../tmp/development/off-duty/W4c/13-contact-red.log) 碰撞镜头跳 0.4200 米 | [14](../../tmp/development/off-duty/W4c/14-contact.log) 镜头最大 0.1700 米 |
| W4cRelease 松手后立刻转头 | [15](../../tmp/development/off-duty/W4c/15-freelook-red.log) 转头偏差 0.12 弧度 | [16](../../tmp/development/off-duty/W4c/16-freelook.log) 转头偏差 0 |
| W4cSeat 坐稳后原地转向 | [33](../../tmp/development/off-duty/W4c/33-seat-red.log) 乘客笑脸横向偏移峰值 2.419 像素 | [34](../../tmp/development/off-duty/W4c/34-seat.log) 峰值 0.024 像素，低于 1 像素阈值 |

有效的首次驾驶复现为 02。后续用例针对复核中发现的问题。W4cSeat 在 1280×720 隐藏窗口内读取乘客整张深红笑脸的横坐标中心，比较动画步号相同且车身确实转动的相邻画面。先前尝试中，30、31 混入背景，32 仅测脸颊而漏报。表中 33 和 34 使用相同的最终取样方式，均得到 9 对可比较画面。

另从保留的 PNG 重新计算一对相邻画面的笑脸中心，按 [W4cSeatCase](../desktop/W4cSeatCase.cs) 的取色范围读取像素。下面是第 4、5 号截图的例子。全程峰值见表中日志。

| 版本 | 第 4 号截图的横坐标 | 第 5 号截图的横坐标 | 变化量 |
|---|---:|---:|---:|
| 修正座位朝向前 | [523.6070](../../tmp/desktop/test-4b0f79a601e7450192f63372f8b04ca3/Frames/W4c-seat-4.png) | [525.9868](../../tmp/desktop/test-4b0f79a601e7450192f63372f8b04ca3/Frames/W4c-seat-5.png) | 2.3798 像素 |
| 修正后 | [522.0785](../../tmp/desktop/test-62877e5045eb49148ba851276352d498/Frames/W4c-seat-4.png) | [522.0785](../../tmp/desktop/test-62877e5045eb49148ba851276352d498/Frames/W4c-seat-5.png) | 0.0000 像素 |

最终 [桌面全套](../../tmp/development/off-duty/W4c/36-desktop-all.log) 输出 `PASS desktop 35 case(s)`。35 项中 34 项实际执行，`W4DeviceCase` 按设计跳过硬件测试。5 组 W4c 全部实际执行，座位偏移峰值再次为 0.024 像素。独立的 [6 组规则](../../tmp/development/off-duty/W4c/43-rules.log)、[23 组共享玩法](../../tmp/development/off-duty/W4c/44-play.log)、[N1 双进程](../../tmp/development/off-duty/W4c/46-n1.log) 也都通过。共享测试仍是 50 步 20 份位置快照，旁观运动滞后 4 步。Unity 6000.3.25f1 [四程序集干编译通过](../../tmp/development/off-duty/W4c/45-unity.log)，源文件数为 13、60、1、6。未启动此前已确认缺少许可的 Unity 编辑器。

[十局延迟与一局仅剩房主](../../tmp/desktop/test-985d2ffb32f44fa0891b4c7a7d8a6e5d/Frames/C2-runs.csv) 的前十局有 132,642 次传输，模拟 2,652 次重传。66,455 次状态比对中有 24,888 份新视图，差异合计 0，最高确认滞后 9 步。第 7–10 局断线后 40–160 毫秒内接手，第 11 局只剩房主，40 毫秒接手。这里使用游戏时间。四种投票场景下司机与房主的侧边警告各有 630 个黄色像素。房主和客机推车时，高速 100/100 块有轮声，旁观、原地转向、停车、扶正均为 0，仍从签收状态取样。

### 独立检查与成片

```powershell
$pkg = 'tmp/desktop/test-62877e5045eb49148ba851276352d498/OffDuty Windows'
$audit = 'tmp/development/off-duty/Audit-Room.ps1'
foreach ($case in 'Driver','Pivot','Coast','Cadence') {
    pwsh.exe -NoProfile -File $audit -Case $case -Long -Package $pkg
}
$encoder = 'tmp/development/qa-encoder/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe'
pwsh.exe -NoProfile -File $audit -Case Reel -Long -ExtraRide -Package $pkg -Encoder $encoder
$film = 'tmp/check-room/1f7954225de44990a5d01e2e5cea2f40/Frames'
python.exe tmp/development/off-duty/MovieCheck.py $encoder "$film/一起下班.mp4" 500 --width 1080 --height 1920 --fps 50 --duo --rush --pilot "$film/sequence.csv" --source "$film/TeamMix.wav"
```

复跑时把 `$pkg` 和 `$film` 分别换成当次脚本报告的临时路径。录像用原有本机 QA 编码器，未将它加入游戏。独立输出为 [38 行驶](../../tmp/development/off-duty/W4c/38-driver.log)、[39 转向](../../tmp/development/off-duty/W4c/39-pivot.log)、[40 松手](../../tmp/development/off-duty/W4c/40-coast.log)、[41 时钟](../../tmp/development/off-duty/W4c/41-cadence.log)。[28 前后统计](../../tmp/development/off-duty/W4c/28-stats.log) 在 Windows 座位朝向修正前生成，最终复核两轮共 7 对 CSV，逐字节一致。成片和截图已用修正后的绘制代码重新生成。

### 本次适用范围

- 修改共享的 [ViewBuffer.cs](../../Game/Assets/OffDuty/Net/ViewBuffer.cs)、Windows 的 [CharacterMotion.cs](../../Windows/CharacterMotion.cs) 与 [CharacterPose.cs](../../Windows/CharacterPose.cs)，增加 5 份 W4c 正式测试。坐稳后用当前显示的车身朝向绘制乘客，保留原本的动作时钟。未改房主和单人运动、协议、声音、素材、档案或正式发布目录。回环和模拟时钟无法代替真实跨机或真人试玩。
- Radeon 610M，隐藏窗口预热 24 帧后各测 500 帧，含交换缓冲的 P95 分别为 1080p 4× 37.032 毫秒、1080p 2× 20.598 毫秒、720p 4× 20.389 毫秒。16.67 毫秒内分别为 133、279、411 帧。**未达到稳定 1080p 60 帧。**
- 录制所用包为 21 个文件，共 1,422,409 字节。程序 SHA-256 为 `92C7F59041EACB405C0671E17180A12463BD583121FD06ABA89CAB81CF5FEF10`。同源码另编的 [全套测试包](../../tmp/desktop/test-985d2ffb32f44fa0891b4c7a7d8a6e5d/OffDuty%20Windows/) 程序 SHA-256 为 `81DACD745CE06E7651159C77BF927A56ADA6B253E2A8CCE44A04E181EC9E3BEA`。录像与 4 组独立检查各自拷贝的程序都和录制包的 SHA-256 一致。两个构建中除程序以外的 20 个文件哈希集合一致。成片共 18,386,795 字节，SHA-256 为 `83642D6613E0AEA86BE6849FBCA028144FADB3FDE1B3864280EC269B65FE092A`。所有包、视频和日志都在临时目录，清理临时文件后链接会失效。

## 追加验收　NVIDIA 静止画面重绘

2026-12-16，GeForce RTX 5070 Ti Laptop GPU，OpenGL 4.6.0 NVIDIA 617.42。此次只更改正式测试 [W3PlaybackCase.cs](../desktop/W3PlaybackCase.cs)，保留游戏、渲染、网络及独立检查原样。以下两条命令均从项目根运行，隐藏窗口，无硬件音频输出。

```powershell
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W3Playback
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case All
```

[旧检查](../../tmp/desktop/test-09a58fd1de944ea2a9b51e92d5d400fd/) 报 `Redraw changed motion`。改为检查全部像素后，[首次严格复现](../../tmp/desktop/test-fc6b8c23da704b3da3742de2de066ad1/) 在 4× 抗锯齿下有 29/2,073,600 个像素差 1。即使允许差 1，[重开比较](../../tmp/desktop/test-ec2c641477b84f27be3907b464211dbe/) 仍有一个绿色通道从 215 变成 213。三个过程均以退出码 1 结束。

[独立控制组](../../tmp/desktop/test-5628f32c21ab41478c79d47795f9eb83/) 在人物完全不绘制时，16 对背景里有 8 对在同一点 (1476,378) 出现绿色通道差 2，整屏最多 144 个像素变化。保持 4× 并仅关闭颜色混合，16 对全部相同。只关闭抖色仍有 8 对出现色差 2。单画人物时每对最多 1 个像素差 1。诊断版触发旧阈值而失败。正式版沿用游戏原来的混合和抖色，细节见 [实现与对照记录](../../tmp/development/off-duty/W4c-report.md)。

### 判定方法

1. 关闭多重采样时，两次绘制的全部 RGB 值必须完全相同。
2. 开启 4× 时，整屏变化像素不能超过万分之一，1080p 最多 207 个。每个通道最多差 1。只有两次画面的该点都与各自画人物前读取的背景完全相同，才允许该点差 2。全图最多两处，包含在 207 个之内。
3. 单独验证反例。人物通道差 2、只有一帧能证明为背景、背景差 3、三个背景点都差 2、整行 400 个像素差 1 都会被判为不同。固定镜头让玩家实际前进一步也能检出变化。原有的减少动态效果检查仍保留。

### 最终输出

[定向检查](../../tmp/desktop/test-8c698ceb4b5b44858899c16b92232e4d/) 首次通过，随后四个独立进程全部通过，每次输出 `PASS desktop 1 case(s)`。每次都新建两个 0×、两个 4× 上下文。共 10 个无抗锯齿上下文中，所有静止画面逐像素完全一致。10 个 4× 上下文中，变化最多的一对为重开画面的 80 个像素，其中两个差 2 的位置均符合双帧背景检查。没有丢弃比较帧或选择性重试。

[跨显卡修正后的 NVIDIA 全套](../../tmp/desktop/test-38565bfc5a8a49c0bab505ce1d9a8040/) 退出码 0，输出 `PASS desktop 35 case(s)`，其中 34 项实测，`W4DeviceCase` 按设计跳过。下表是本次全套每张 1920×1080 画面中变化的像素数。4× 两轮每个通道最多差 1。

| 静止场景 | 0× 第一轮 / 第二轮 | 4× 第一轮 / 第二轮 |
|---|---:|---:|
| 实时与冻结 | 0 / 0 | 29 / 29 |
| 恢复正常动作 | 0 / 0 | 29 / 29 |
| 离开者与观察者 | 0 / 0 | 3 / 0 |
| 重开与重置 | 0 / 0 | 68 / 52 |

载人峰值仍为 2.7502°、司机 0.1191 米、车 0.1040 米。30 次松手均无倒退或跳变。座位 9 对同一步画面峰值 0.111 像素。W4Clock 单机固定路线含交换缓冲的 1080p 4×、1080p 2×、720p 4× P95 分别为 4.125、4.252、4.689 毫秒，16.67 毫秒内各有 500、500、499 帧。上述数值仅代表该显卡此次隐藏窗口测试。新版重绘用例未在 Radeon 610M 上重跑。

## 第一轮修复　靠近车把时轻动鼠标

2026-12-16，Windows 本机 TCP 回环，RTX 5070 Ti Laptop。侧面抓住车把时，游戏会先帮司机转正。之前轻动一下鼠标，画面有时会突然补完两三步转向。现在鼠标立即响应，剩下的自动转向仍按原速度显示。**每步自动转向峰值从 0.51 降到 0.17 弧度**，与房主一致。这里测的是靠近把手，正常握稳行驶的转角峰值仍为 2.7502°。

仅改 [ViewBuffer.cs](../../Game/Assets/OffDuty/Net/ViewBuffer.cs) 与 [W4cPaceCase.cs](../desktop/W4cPaceCase.cs)。首次签收水平转头时，将已经显示过的鼠标转角与自动转正的余量分开。没有改房主裁定、输入、抓放、位置、俯仰、网络发送或游戏渲染。上方录像来自这次转头修正前的 62877 包。

| 实测 | [改前](../../tmp/desktop/test-d23fae732a71466dbb032b95aeafc53f/) | [改后](../../tmp/desktop/test-032df86d2e514b5db34240b59d7d62a7/) |
|---|---:|---:|
| 第 3 步开始转头，扣除鼠标后每步最大角度 | 0.17 弧度 | 0.17 弧度 |
| 第 4 步开始转头 | 0.34 弧度 | 0.17 弧度 |
| 第 5 步开始转头 | 0.51 弧度 | 0.17 弧度 |
| 独立检查中，包含鼠标量的司机单步转角峰值 | 29.7938° | 10.3132° |
| 独立检查中，超过对应转角上限的步数 | 128 | 0 |

正式新增检查为 12 局，每局 36 步。左右两方向分别测单次和连续转头，随后按 A 转弯。修正前 `W4cPace` 退出码 1，报 `Mouse input must not release several automatic turn steps at once`。修正后输出 `PASS desktop 1 case(s)`，逐步对照的鼠标与俯仰误差、累计自动转角误差及最后朝向误差都为 0.000000 弧度。

主控另用独立 Grip 检查覆盖 2、4 人，点按和按住等 240 组。逐行核对 [改前 9,360 个样本](../../tmp/check-room/dcd71ae410f64ed1b879c7c8049c5509/grip.csv) 和 [改后 9,360 个样本](../../tmp/check-room/2c85e47d4885416cb6553510ef4af669/grip.csv)，输入、房主朝向和离把距离完全相同。扣除鼠标后的转角峰值为 9.7403°，最终方向差和离把距离均为 0。检查使用的程序与 [修正包](../../tmp/desktop/test-032df86d2e514b5db34240b59d7d62a7/OffDuty%20Windows/) 的 SHA-256 均为 `2666B3ED07443CCBE1E630A2CF88C0A7000BC02EE1BCFDE734899C890FF20F16`。

### 复测命令和输出

```powershell
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case W4cPace
Push-Location -LiteralPath 'tmp/desktop/test-032df86d2e514b5db34240b59d7d62a7/Frames'
try {
    foreach ($test in 'W4cPace','W4cDriver','W4cContact','W4cRelease','W4cSeat') {
        & '../QA/Desktop tests.exe' $test
        if ($LASTEXITCODE -ne 0) { throw "$test failed" }
    }
} finally { Pop-Location }
pwsh.exe -NoProfile -File tools/Check-UnitySources.ps1
pwsh.exe -NoProfile -File tools/Test-Play.ps1 -Case All
pwsh.exe -NoProfile -File tools/Test-Rules.ps1 -Case All
pwsh.exe -NoProfile -File tmp/development/off-duty/N1-process.ps1
pwsh.exe -NoProfile -File tools/Test-Desktop.ps1 -Case All
```

主控独立检查使用 `pwsh.exe -NoProfile -File tmp/development/off-duty/Audit-Room.ps1 -Case Grip -Long -Package 'tmp/desktop/test-032df86d2e514b5db34240b59d7d62a7/OffDuty Windows'`。

- 五组定向用例都通过。[完整桌面回归](../../tmp/desktop/test-2085b83950d94ce4b9bdb75ff61eeaff/) 返回 `PASS desktop 35 case(s)`，34 项实测、1 项音频硬件测试按设计跳过。30 次松手均无倒退或跳变，司机和车的最大载人位移仍为 0.1191、0.1040 米。座位 9 对同一步画面峰值 0.111 像素。
- [共享玩法 23 组](../../tmp/play/Play-58123be9e02042769967631f898b87ef.exe)、[规则 6 组](../../tmp/rules/Rules-f3db52d7c8894b258049bfcf62f57464.exe)、[独立进程 TCP 抢人抢车](../../tmp/play/N1-2d49b97161824494899fdde67dd4e68f.exe) 通过。50 步仍是 20 份位置快照，旁观画面滞后 4 步。[Unity 离线编译](../../tmp/tests/source-effaf42eadf845c98a0ac2ae39d8b9ee/) 四个程序集通过。未运行 Unity 编辑器，也未在跨机网络或长时间积压下单独测试这次转头。
