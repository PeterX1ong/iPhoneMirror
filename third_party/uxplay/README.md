# 打包的 uxplay（可选）

把 `uxplay.exe` 及其依赖的 DLL 放进这个文件夹，构建时会复制到输出目录的 `uxplay\` 下，程序会优先使用这里的版本。

不放也可以：程序会自动使用 `C:\msys64\ucrt64\bin\uxplay.exe`（编译方法见根目录 README）。

UxPlay 源码：https://github.com/FDH2/UxPlay（GPL-3.0）
