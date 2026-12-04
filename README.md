# iPhoneMirror

把 iPhone 屏幕无线投到 Windows 电脑上。iPhone 端不用装任何 App，直接用系统自带的「屏幕镜像」。

本项目是一个 WPF 桌面程序（C# / .NET 8），用开源 AirPlay 接收端 [UxPlay](https://github.com/FDH2/UxPlay) 作为投屏核心。程序负责参数设置、启动和停止 uxplay，并显示日志。

> 当前是早期版本：投屏画面显示在 uxplay 自己的窗口里，还没有嵌进主界面。

## 功能

- 自定义在 iPhone 上显示的设备名称
- 设置分辨率、帧率，可选全屏
- 可选是否传输声音
- 一键开始/停止，实时显示日志
- 启动前检查环境
- 设置自动保存在 `%APPDATA%\iPhoneMirror\settings.json`

## 工作原理

```
iPhone「屏幕镜像」 ──AirPlay(Wi‑Fi)──▶ uxplay.exe ──▶ GStreamer 解码并显示
                                          ▲
                        iPhoneMirror（WPF）启动、配置、收集日志
```

uxplay 负责 AirPlay 协议的全部工作：mDNS 服务发现、配对加密、FairPlay 解密、H.264 视频解码和音频解码。

## 环境要求

- Windows 10 / 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [MSYS2](https://www.msys2.org/)，用来编译 UxPlay
- iPhone 和电脑在**同一个、允许设备互访**的局域网里（见下方「常见问题」）

UxPlay 1.74 及以上版本自带 mDNS 实现，**不需要安装 Bonjour**。

## 安装

### 1. 编译 UxPlay

先用 PowerShell 装好 MSYS2：

```powershell
winget install --id MSYS2.MSYS2 --exact
```

然后打开 **MSYS2 UCRT64** 终端，依次执行：

```bash
pacman -Syu   # 第一次可能要执行两遍
pacman -S --needed git \
  mingw-w64-ucrt-x86_64-{cmake,gcc,ninja,pkgconf,libplist,openssl} \
  mingw-w64-ucrt-x86_64-{gstreamer,gst-plugins-base,gst-plugins-good,gst-plugins-bad,gst-libav}

git clone --depth 1 https://github.com/FDH2/UxPlay.git
cd UxPlay && mkdir build && cd build
cmake -G Ninja .. -DCMAKE_BUILD_TYPE=Release
ninja
cmake --install . --prefix /ucrt64
```

编译出的程序会装到 `C:\msys64\ucrt64\bin\uxplay.exe`，iPhoneMirror 会自动找到它。

### 2. 运行 iPhoneMirror

```powershell
git clone https://github.com/PeterX1ong/iPhoneMirror.git
cd iPhoneMirror
dotnet run --project src/IPhoneMirror
```

## 使用

1. 点「开始投屏」。第一次运行时 Windows 防火墙会弹窗，请允许 uxplay 访问网络。
2. 在 iPhone 上打开控制中心 →「屏幕镜像」→ 选择你设置的设备名称（默认是「我的电脑」）。

## uxplay.exe 的查找顺序

1. 界面里手动填的路径
2. 程序目录下的 `uxplay\uxplay.exe`：把 uxplay 和它依赖的 DLL 放进仓库的 `third_party/uxplay/`，构建时会自动复制过去
3. `C:\msys64\ucrt64\bin\uxplay.exe`

## 常见问题

**iPhone 的「屏幕镜像」里找不到电脑**

- 校园网和公司网（比如 eduroam）一般会隔离设备，iPhone 和电脑互相看不到。这时可以打开 Windows 的「设置 → 网络和 Internet → 移动热点」，让 iPhone 连上电脑开的热点。
- 检查防火墙有没有允许 uxplay.exe 访问当前网络（专用或公用）。
- 电脑开着 VPN 或有多块网卡时，mDNS 可能发到了别的网卡上，可以先关掉 VPN 再试。
- 勾选「详细日志」后重新开始，查看日志里的输出。

**画面卡顿或延迟高**：降低分辨率或帧率，尽量用 5GHz Wi‑Fi。

## 项目结构

```
src/IPhoneMirror/
  MainWindow.xaml(.cs)          界面
  Models/MirrorSettings.cs      设置的读写，生成 uxplay 参数
  Services/UxPlayRunner.cs      管理 uxplay 子进程
  Services/EnvironmentCheck.cs  环境检查
third_party/uxplay/             （可选）放打包好的 uxplay.exe 和 DLL
```

## 后续计划

- [ ] 把视频窗口嵌进主界面
- [ ] 截图、录屏（uxplay 的 `-mp4` 参数）
- [ ] 托盘图标、窗口置顶
- [ ] 打包成不需要 MSYS2 的绿色版

## 许可证

本项目代码以 [MIT 许可证](LICENSE) 发布。

## 致谢

投屏核心是 [UxPlay](https://github.com/FDH2/UxPlay)（GPL-3.0）。本仓库不包含 UxPlay 的代码，只把它当作独立进程调用，所以本项目的 MIT 许可证不受影响。如果你分发 uxplay.exe，需要单独遵守 GPL-3.0 的要求，例如同时提供它的源码或源码链接。
