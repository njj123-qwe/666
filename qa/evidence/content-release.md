# 换班更新单 · 茶水间换成小叶

2026-12-16 · Windows 内部预演 · **继续保留正式版 0.2，试验版 0.2-test1 未对外发布**

本轮只问一件事。小叶能扶住一次快滑下车的同事，玩家会为了她先去茶水间吗？打蜡、其他三处站位、推车配件、人数和时限都保持原样。正常开门仍然随机抽，门外没有选班入口。

| 版本 | 数据来源 | 门边、茶水间、右横道口、东北 | 主事件 |
|---|---|---|---|
| 0.2 · 正式与回退 | [shifts.csv](../../Rules/Content/shifts.csv) | W2 · 小方、林姐、阿蓝、袁叔 | 打蜡 |
| 0.2-test1 · 内部试验 | [shifts-alt.csv](../fixtures/shifts-alt.csv) | W3 · 小方、小叶、阿蓝、袁叔 | 打蜡 |

班表均为无 BOM 的 UTF-8。正式班表的 SHA-256 是 `D765A12DBDD7E4A298AF192AD3D6E4D8461E6A52B18D84C054466B66F4826236`，候选为 `DC4EDC356D117646EF02B207DD203731B9BEB11CC610D3094A1ACBCE8A70AD1F`。两份各 110 字节。唯一一行变化为 `W2,A,D,B,C,W` → `W3,A,E,B,C,W`。W2 继续指向林姐。改其他站位也需要另取新编号。

## 怎样预演

在项目根运行下列命令。前两条检查规则和真实的本机 TCP，最后一条编译并核对完整的两种 Windows 包，再从原包恢复。所有安装内容、成绩和截图都放在这次新建的临时目录里。

```powershell
pwsh.exe -NoProfile -File tools/Test-Rules.ps1 -Case Update
pwsh.exe -NoProfile -File tools/Test-Play.ps1 -Case Session
pwsh.exe -NoProfile -File tools/Test-ShiftTrial.ps1
```

[本轮日志](../../tmp/development/off-duty/C3/18-trial-damage.log) 中的 [Before](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Before/) 和 [Candidate](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Candidate/) 各含 `OffDuty.exe` 与完整 `Data`。脚本调用 [Build-Desktop.ps1](../../tools/Build-Desktop.ps1) 时，正式包仅给 `-Output`，内部候选另加 `-ShiftTrial`。两个输出目录都必须是新目录。试验版的编译选项同时交给打包检查和游戏程序，限定在这一份候选数据。正式发布检查会拒绝试验包。

组队前关闭旧进程，每台测试机使用同一份完整包。仅适用于相互信任的局域网，协议版本为 3。版本号相同但班表字节不同，仍会拒绝进房。程序和班表交叉放错、文件打不开或数据损坏时，不能建房也不能加入。单人可以进入无主事件的 [练习班](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Frames/C3-Practice-open.png)，并在 [结算](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Frames/C3-Practice-results.png) 看到不计纪录。

## 实测与未测

- [工作簿](../../outputs/01a27a04-3610-74d0-bcc9-c7c2d2abbf31/下班了捞人-迭代工作簿.xlsx) 的“换班预演”已选 W2、W3、茶水间、E。核对 44 份受影响名单，36 份改送小叶，另外 8 份原本就没接茶水间那位。6 张班表 × 2 件配件 × 4 种人数共 48 种开局，264 份最低名单全能过关。
- 单人、防滑垫、相同键鼠路线都用时 33.28 秒、300 分。[换班前](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Frames/C3-Before-pantry.png) 和 [回退后](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Frames/C3-Restored-pantry.png) 第二位是林姐，[试验版](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Frames/C3-Candidate-pantry.png) 是小叶。
- 另测推车急转。第 33 步，[W2 的小方滑落](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Frames/C3-Before-turn.png)，[W3 的小叶扶住了小方](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Frames/C3-Candidate-turn.png)。继续急转到第 141 步，W3 的小方也滑落了。小叶只能帮一次。
- **真人路线尚未测。** 自动脚本事先指定了路线。后续匹配相同玩家人数和配件，先观察首接地点、接人顺序与推车次数，再问玩家为什么这么走。有无主动绕去茶水间仍待记录。未验证实体多机连接。Unity 编辑器缺少有效许可，本轮只完成源码编译。

## 何时停发，怎样回退

出现新卡住、重复计分、强迫送某人、开门前泄漏、跨版本进房、不同端结算不一致、旧复测单失效或旧成绩改变时，立即停用候选。若真人盲测没有带来预期的路线选择，保留 W2，先复盘原因。

1. 关闭所有测试进程，保留日志、出错的复测单与原来的 0.2 整包。不要编辑安装目录内的单个 CSV，也不用清除档案。
2. 在新目录恢复 0.2 的 `OffDuty.exe` 和整个 `Data`。本轮 [Restored](../../tmp/desktop/change-69db82335c124ee7bc886ac46bd48a4d/Restored/) 从 Before 复制，21 个文件逐一比对相同。所有同伴切回同一个完整版本再重新建房。临时目录清理后，可用上面的命令重新演练。
3. 核对正式班表摘要，确认旧 W2 复测单能打开、茶水间为林姐、旧成绩仍可读。本轮回退前后旧成绩均为 1,664 步、300 分，原文件字节和写入时间没变。试验成绩独立保存。之后再次运行 Session 和 Update 检查。

[详细验收、失败样例与回归结果](C3.md) · [逐文件及截图核对](../../tmp/development/off-duty/C3/25-proof.log)
