using System.IO;
using System.Text.Json;

namespace IPhoneMirror.Models;

/// <summary>
/// 投屏设置：保存在 %APPDATA%\iPhoneMirror\settings.json，并负责生成 uxplay 命令行参数。
/// </summary>
public sealed class MirrorSettings
{
    /// <summary>uxplay.exe 路径。留空时自动在程序目录下的 uxplay\ 里找。</summary>
    public string UxPlayPath { get; set; } = "";

    /// <summary>在 iPhone"屏幕镜像"列表里显示的名字。</summary>
    public string DeviceName { get; set; } = "我的电脑";

    public int Width { get; set; } = 1920;
    public int Height { get; set; } = 1080;
    public int Fps { get; set; } = 60;

    public bool FullScreen { get; set; }
    public bool EnableAudio { get; set; } = true;
    public bool DebugLog { get; set; }

    private static string SettingsFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "iPhoneMirror", "settings.json");

    public static MirrorSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
                return JsonSerializer.Deserialize<MirrorSettings>(File.ReadAllText(SettingsFile)) ?? new();
        }
        catch (Exception)
        {
            // 配置损坏时回退到默认值
        }
        return new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
        File.WriteAllText(SettingsFile,
            JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>MSYS2 编译安装后的默认位置（和 GStreamer 的 DLL 在同一目录，直接能跑）。</summary>
    public const string Msys2UxPlayPath = @"C:\msys64\ucrt64\bin\uxplay.exe";

    /// <summary>
    /// 实际要启动的 uxplay.exe 路径，依次找：界面里填的路径 → 程序目录\uxplay\ → MSYS2 安装位置。
    /// </summary>
    public string ResolveUxPlayPath()
    {
        if (!string.IsNullOrWhiteSpace(UxPlayPath))
            return UxPlayPath;
        var bundled = Path.Combine(AppContext.BaseDirectory, "uxplay", "uxplay.exe");
        if (File.Exists(bundled))
            return bundled;
        return Msys2UxPlayPath;
    }

    /// <summary>
    /// 生成 uxplay 参数。参数含义见 UxPlay 的 README（uxplay -h）。
    /// </summary>
    public IReadOnlyList<string> BuildArguments()
    {
        var args = new List<string>
        {
            "-n", DeviceName,
            "-nh",                              // 不在名字后面追加 "@主机名"
            "-s", $"{Width}x{Height}",
            "-fps", Fps.ToString(),
        };
        if (FullScreen) args.Add("-fs");
        if (!EnableAudio) args.AddRange(["-as", "0"]);
        if (DebugLog) args.Add("-d");
        return args;
    }
}
