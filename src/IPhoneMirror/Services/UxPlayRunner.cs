using System.Diagnostics;
using System.IO;

namespace IPhoneMirror.Services;

/// <summary>
/// 管理 uxplay.exe 子进程：启动、停止、转发日志。
/// 事件可能在后台线程触发，UI 层需要自己切回 Dispatcher。
/// </summary>
public sealed class UxPlayRunner : IDisposable
{
    private Process? _process;

    public event Action<string>? OutputReceived;
    public event Action<int>? Exited;

    public bool IsRunning => _process is { HasExited: false };

    public void Start(string exePath, IEnumerable<string> arguments)
    {
        if (IsRunning)
            throw new InvalidOperationException("uxplay 已经在运行。");
        if (!File.Exists(exePath))
            throw new FileNotFoundException("找不到 uxplay.exe", exePath);

        var psi = new ProcessStartInfo(exePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // uxplay 依赖的 DLL（GStreamer 等）通常和 exe 放在一起
            WorkingDirectory = Path.GetDirectoryName(exePath)!,
        };
        foreach (var a in arguments)
            psi.ArgumentList.Add(a);

        _process?.Dispose(); // 上一次自行退出的进程

        var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        p.OutputDataReceived += (_, e) => { if (e.Data != null) OutputReceived?.Invoke(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) OutputReceived?.Invoke(e.Data); };
        p.Exited += (_, _) =>
        {
            int code;
            try { code = p.ExitCode; } catch { code = -1; }
            Exited?.Invoke(code);
        };

        OutputReceived?.Invoke($"> {exePath} {string.Join(' ', psi.ArgumentList.Select(Quote))}");
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        _process = p;
    }

    public void Stop()
    {
        if (_process is null) return;
        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                _process.WaitForExit(3000);
            }
        }
        catch (InvalidOperationException)
        {
            // 进程已经退出
        }
        finally
        {
            _process.Dispose();
            _process = null;
        }
    }

    public void Dispose() => Stop();

    private static string Quote(string s) => s.Contains(' ') ? $"\"{s}\"" : s;
}
