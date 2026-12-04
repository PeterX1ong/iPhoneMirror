using System.Diagnostics;
using System.IO;

namespace IPhoneMirror.Services;

/// <summary>
/// 启动前的环境检查。只给提示，不阻止启动。
/// </summary>
public static class EnvironmentCheck
{
    public static IEnumerable<string> Run(string uxplayPath)
    {
        if (!File.Exists(uxplayPath))
            yield return $"[缺失] 找不到 uxplay.exe：{uxplayPath}（见 README 的「准备 UxPlay」）";
        else
            yield return $"[正常] uxplay.exe：{uxplayPath}";

        // UxPlay 1.74 起在 Windows 上自带 mDNS 实现，不再需要 Bonjour；
        // 如果系统里另外跑着 Bonjour（mDNSResponder），两者都会用 UDP 5353，提示一下以便排查
        if (Process.GetProcessesByName("mDNSResponder").Length > 0)
            yield return "[提示] 检测到 Bonjour 服务在运行；如果 iPhone 搜不到电脑，可以试着停掉它";

        yield return "[提示] iPhone 和电脑要连同一个 Wi‑Fi；第一次运行时 Windows 防火墙会弹窗，请允许专用网络访问";
    }
}
