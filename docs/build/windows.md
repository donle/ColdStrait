# 在 Windows 上构建

[文档目录](../README.md) · [Mac 构建](macos.md) · [验收和性能](../engineering/testing.md)

**目标为 Windows x64，后端为 Mono。** Windows 原生构建和 Mac 交叉构建共用 [同一个入口](../../Assets/Editor/DesktopBuild.cs)，输出相同的目录结构。

## 第一次打开

1. 安装 [Unity Hub](https://unity.com/download)，登录并激活可用的许可。从 [版本归档](https://unity.com/releases/editor/archive) 安装 **6000.7.1f1**。Windows 编辑器自带 Windows Standalone Mono 目标。这里没有 IL2CPP 的 C++ 编译步骤。
2. 使用已获得该私有仓库访问权的账号克隆。建议选择较短的本地目录。已下载完整源码的读者直接进入工程根目录。

```powershell
git clone https://github.com/donle/ColdStrait.git
Set-Location ColdStrait
```

3. 用 Hub 将含 `Assets`、`Packages` 和 `ProjectSettings` 的文件夹添加为工程。首次导入时保持联网，等待包解析和脚本编译结束。
4. 如果只想试玩，打开 [ColdStrait.unity](../../Assets/Scenes/ColdStrait.unity)，按 Play。需要构建时先退出 Play，在 **File → Build Profiles** 选择 **Windows** 和 **Intel 64-bit / x86_64**，必要时点 **Switch Platform**。在 **Player Settings → Other Settings** 确认 Scripting Backend 为 **Mono**，然后点 **Cold Strait → Build → Windows 64-bit**。选项说明见 [Unity Windows 构建设置](https://docs.unity3d.com/6000.7/Documentation/Manual/WindowsStandaloneBinaries.html)。

## PowerShell 一键打包

准备 Python 3.9 或更高版本和 Python 启动器。脚本只用标准库。如果电脑仅有 `python` 命令，可以把 `py -3` 换成 `python`。先关闭打开同一目录的编辑器。

```powershell
py -3 tools/build.py windows --check
py -3 tools/build.py windows --zip
Start-Process ".\Builds\Desktop\Windows-x64\ColdStrait.exe"
```

快速迭代时运行 `py -3 tools/build.py windows --fast`。默认寻找 `C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe`。自定义安装路径可用下列写法。

```powershell
$env:UNITY_EDITOR = "D:\Unity Editors\6000.7.1f1\Editor\Unity.exe"
py -3 tools/build.py windows --check
py -3 tools/build.py windows --zip
```

## 从 Mac 交叉构建

在 Unity Hub 的 Installs 列表中找到同版本编辑器，从设置菜单选 **Add modules**，安装 **Windows Build Support (Mono)**。参考 [Unity Hub 模块管理](https://docs.unity3d.com/hub/manual/AddModules.html)。如果 `--editor` 指向的是另一份 Unity，该份安装也需要包含模块。

```sh
python3 tools/build.py windows --check
python3 tools/build.py windows --zip
```

## 交付与验证

- 成品目录是 `Builds/Desktop/Windows-x64/`。启动 `ColdStrait.exe`，保持 `ColdStrait_Data`、`UnityPlayer.dll`、`MonoBleedingEdge`、`D3D12`、崩溃处理器及同目录依赖完整。
- `--zip` 会生成 `Builds/Desktop/ColdStrait-0.5.0-Windows-x64.zip`。脚本检查 x64 程序头、图标资源、引擎和 Mono 运行库、DirectX 12 组件、UnityFS 数据、字体许可与 ZIP 校验值。调试符号和 Unity 的备份文件夹会留在本地。
- 日志和报告位于 `Logs/Desktop/Windows-x64.log` 与 `Logs/Desktop/Windows-x64.json`。JSON 中的秒数对应 Unity 的玩家端构建阶段，首次包解析、启动和压缩耗时另计。
- 解压到一个新的文件夹，进入实际战场验证中文、鼠标框选、键盘快捷键、音效和图标。需要测帧时使用 [基准命令](../engineering/testing.md)。本次交叉构建已验证文件结构，Windows 原生运行仍需在目标设备上验证。

## 常见阻断

| 现象 | 先检查 |
| --- | --- |
| 找不到编辑器或模块 | 核对 `--editor` 指向的版本和 `Editor\Data\PlaybackEngines\WindowsStandaloneSupport`。可以通过 Hub 修复对应版本 |
| Unity 提示工程已打开 | 保存工作并关闭该工程，或在当前编辑器中用菜单构建 |
| 启动时缺少 DLL 或数据目录 | 重新完整解压 `--zip` 产物，直接运行解压目录里的程序 |
| 中文出现方框 | 检查 [中文字体](../../Assets/Resources/Fonts/ColdStraitUI.ttf) 与同名 `.meta`，使用 `-straitBundledFont` 验证随包字形 |
| 需要排查显卡驱动差异 | 在目标电脑用 [Unity 图形接口参数](https://docs.unity3d.com/6000.0/Documentation/Manual/PlayerCommandLineArguments.html) `-force-d3d11` 和 `-force-d3d12` 各启动一次，分别保留日志 |
