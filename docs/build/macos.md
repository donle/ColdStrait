# 在 Mac 上构建

[文档目录](../README.md) · [Windows 构建](windows.md) · [验收和性能](../engineering/testing.md)

| 想要的版本 | Unity 菜单 | 命令行参数 | 生成目录 |
| --- | --- | --- | --- |
| 同时支持 Apple 芯片与 Intel | macOS Universal | `macos` | `macOS-universal` |
| 在 Apple 芯片上快速迭代 | macOS Apple Silicon | `macos --arch arm64` | `macOS-arm64` |
| 单独给 Intel Mac | macOS Intel | `macos --arch x64` | `macOS-x64` |

默认使用通用版。当前工程的 macOS 最低目标版本为 **12.0**。本次使用的 Unity 在构建 Intel 版本时会提示未来移除该架构。要复现通用包，请保留项目所绑定的编辑器版本。

## 第一次打开

1. 安装 [Unity Hub](https://unity.com/download)，登录并激活可用的 Unity 许可。在 [版本归档](https://unity.com/releases/editor/archive) 找到 **6000.7.1f1**，安装与 Mac 对应的编辑器。构建使用随 Mac 编辑器提供的 macOS Standalone Mono。
2. 在终端进入准备存放项目的上级目录。仓库为私有，需要已获访问权限的账号。已下载源码的读者可以跳过克隆，进入包含 `Assets`、`Packages` 和 `ProjectSettings` 的同一层目录。

```sh
git clone https://github.com/donle/ColdStrait.git
cd ColdStrait
```

3. 首选图形界面时，在 Unity Hub 的 Projects 中添加工程根目录。首次导入需要联网解析已锁定的包并编译着色器。等待 Console 不再报错，打开 [ColdStrait.unity](../../Assets/Scenes/ColdStrait.unity)，点击 Play 能看到标题菜单。
4. 在 **File → Build Profiles** 选择 macOS，必要时点 **Switch Platform**。在 **Player Settings → Other Settings → Scripting Backend** 确认 `Mono`。退出 Play 模式，在 **Cold Strait → Build** 选表中的项目。该菜单和命令行共用 [DesktopBuild.cs](../../Assets/Editor/DesktopBuild.cs)。

## 终端构建

准备 Python 3.9 或更高版本。脚本只用标准库。可以直接从干净的工程开始。运行批处理前关闭正在打开**同一目录**的 Unity 编辑器。

```sh
python3 tools/build.py macos --check
python3 tools/build.py macos --zip
open "Builds/Desktop/macOS-universal/ColdStrait.app"
```

只想尽快在手边的 Mac 上试一局，可按处理器选择其一。

```sh
python3 tools/build.py macos --arch arm64 --fast
python3 tools/build.py macos --arch x64 --fast
```

Hub 默认路径为 `/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app`。自定义安装时，`--editor` 可以传 `Unity.app` 或其内部的 Unity 可执行文件，也可以设置 `UNITY_EDITOR`。路径含空格时保留引号。

```sh
python3 tools/build.py macos --editor "/Volumes/Work Drive/6000.7.1f1/Unity.app" --check
```

## 检验结果

- 双击 `Builds/Desktop/macOS-universal/ColdStrait.app` 运行。`--zip` 另生成 `Builds/Desktop/ColdStrait-0.5.0-macOS-universal.zip`。解压后保留整个应用包。
- 查看 `Logs/Desktop/macOS-universal.log` 与 `Logs/Desktop/macOS-universal.json`。单架构版将文件名中的 `universal` 换成表格中的对应架构。
- 菜单和批处理都对产物执行本地临时签名和严格校验。脚本还检查主程序和运行库的架构、应用图标、托管程序集、压缩数据及字体许可。可手动复查通用版。

```sh
APP="Builds/Desktop/macOS-universal/ColdStrait.app"
lipo -archs "$APP/Contents/MacOS/Cold Strait"
codesign --verify --deep --strict --verbose=2 "$APP"
```

架构结果应同时含 `x86_64` 与 `arm64`。临时签名供本地试玩使用。本流程不持有开发者证书，也不提交 Apple 公证。对外发行时另走 [Apple macOS 软件公证流程](https://developer.apple.com/documentation/security/notarizing-macos-software-before-distribution)。

## 常见阻断

- 找不到 `lipo` 时，在 Mac 安装 Command Line Tools，终端运行 `xcode-select --install`，再重试。
- 看不到构建菜单时，先检查是否选对工程目录，清理 Console 的首条脚本错误，确认 [构建脚本](../../Assets/Editor/DesktopBuild.cs) 仍位于 Editor 目录下。
- 从 Mac 交叉构建 Windows 时，按 [Windows 模块说明](windows.md#从-mac-交叉构建) 加装 Windows Build Support (Mono)。两个目标要顺序构建，同一工程不能同时交给两个 Unity 进程。
