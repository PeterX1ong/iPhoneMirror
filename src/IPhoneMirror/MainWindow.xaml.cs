using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using IPhoneMirror.Models;
using IPhoneMirror.Services;
using Microsoft.Win32;

namespace IPhoneMirror;

public partial class MainWindow : Window
{
    private const int MaxLogChars = 200_000;

    private readonly UxPlayRunner _runner = new();
    private MirrorSettings _settings = MirrorSettings.Load();

    public MainWindow()
    {
        InitializeComponent();
        LoadSettingsToUi();

        _runner.OutputReceived += line => Dispatcher.InvokeAsync(() => AppendLog(line));
        _runner.Exited += code => Dispatcher.InvokeAsync(() =>
        {
            AppendLog($"uxplay 已退出（代码 {code}）");
            SetRunningUi(false);
        });

        foreach (var line in EnvironmentCheck.Run(_settings.ResolveUxPlayPath()))
            AppendLog(line);
    }

    private void StartStop_Click(object sender, RoutedEventArgs e)
    {
        if (_runner.IsRunning)
        {
            _runner.Stop();
            SetRunningUi(false);
            return;
        }

        if (!TryReadSettingsFromUi(out var error))
        {
            MessageBox.Show(this, error, "设置有误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _settings.Save();

        try
        {
            _runner.Start(_settings.ResolveUxPlayPath(), _settings.BuildArguments());
            SetRunningUi(true);
        }
        catch (Exception ex)
        {
            AppendLog($"启动失败：{ex.Message}");
            SetRunningUi(false);
        }
    }

    private void Check_Click(object sender, RoutedEventArgs e)
    {
        TryReadSettingsFromUi(out _);
        foreach (var line in EnvironmentCheck.Run(_settings.ResolveUxPlayPath()))
            AppendLog(line);
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "uxplay.exe|uxplay.exe|可执行文件|*.exe", Title = "选择 uxplay.exe" };
        if (dlg.ShowDialog(this) == true)
            UxPlayPathBox.Text = dlg.FileName;
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        TryReadSettingsFromUi(out _);
        _settings.Save();
        _runner.Dispose();
    }

    // ---------- 界面 <-> 设置 ----------

    private void LoadSettingsToUi()
    {
        UxPlayPathBox.Text = _settings.UxPlayPath;
        DeviceNameBox.Text = _settings.DeviceName;
        WidthBox.Text = _settings.Width.ToString();
        HeightBox.Text = _settings.Height.ToString();
        FpsBox.Text = _settings.Fps.ToString();
        FullScreenBox.IsChecked = _settings.FullScreen;
        AudioBox.IsChecked = _settings.EnableAudio;
        DebugBox.IsChecked = _settings.DebugLog;
    }

    private bool TryReadSettingsFromUi(out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(DeviceNameBox.Text)) { error = "设备名称不能为空。"; return false; }
        if (!int.TryParse(WidthBox.Text, out var w) || w is < 320 or > 7680) { error = "宽度应在 320–7680 之间。"; return false; }
        if (!int.TryParse(HeightBox.Text, out var h) || h is < 240 or > 4320) { error = "高度应在 240–4320 之间。"; return false; }
        if (!int.TryParse(FpsBox.Text, out var fps) || fps is < 1 or > 120) { error = "帧率应在 1–120 之间。"; return false; }

        _settings = new MirrorSettings
        {
            UxPlayPath = UxPlayPathBox.Text.Trim(),
            DeviceName = DeviceNameBox.Text.Trim(),
            Width = w,
            Height = h,
            Fps = fps,
            FullScreen = FullScreenBox.IsChecked == true,
            EnableAudio = AudioBox.IsChecked == true,
            DebugLog = DebugBox.IsChecked == true,
        };
        return true;
    }

    private void SetRunningUi(bool running)
    {
        StartStopButton.Content = running ? "停止投屏" : "开始投屏";
        StatusText.Text = running
            ? $"等待连接：在 iPhone 控制中心点「屏幕镜像」→「{_settings.DeviceName}」"
            : "未启动";
        StatusText.Foreground = running ? Brushes.SeaGreen : Brushes.Gray;
    }

    private void AppendLog(string line)
    {
        if (LogBox.Text.Length > MaxLogChars)
            LogBox.Text = LogBox.Text[^(MaxLogChars / 2)..];
        LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}");
        LogBox.ScrollToEnd();
    }
}
