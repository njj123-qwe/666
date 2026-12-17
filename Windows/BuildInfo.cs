#if OFFDUTY_APPLICATION
using System.Reflection;

[assembly: AssemblyProduct("下班了，捞人！")]
#if OFFDUTY_SHIFT_TRIAL
[assembly: AssemblyTitle("下班了，捞人！ · 十六楼班表试验")]
[assembly: AssemblyDescription("十六楼办公室 · 1–4 人合作试玩版")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]
[assembly: AssemblyInformationalVersion("0.2.0-test1")]
#else
[assembly: AssemblyTitle("下班了，捞人！ · 四层公司试玩版")]
[assembly: AssemblyDescription("四层公司 · 1–4 人合作试玩版")]
[assembly: AssemblyVersion("0.4.0.0")]
[assembly: AssemblyFileVersion("0.4.0.0")]
[assembly: AssemblyInformationalVersion("0.4.0-preview")]
#endif
#endif
