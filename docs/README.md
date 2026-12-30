<img align="right" src="../Assets/Art/Drydock/ColdStrait.png" alt="寒峡行动图标" width="100">

# 寒峡行动 · 工程与设计手册

**潮门三角洲　/　0.5.0**

[macOS 构建](build/macos.md)　·　[Windows 构建](build/windows.md)　·　[试玩指令](design/command.md)　·　[实机验收](engineering/testing.md)

## 从源码到第一局

用 Unity Hub 安装 [工程指定的 Unity 6000.7.1f1](../ProjectSettings/ProjectVersion.txt)，登录并激活许可。工程根目录里有 `Assets`、`Packages` 和 `ProjectSettings`。初次打开需要下载依赖、导入资源并编译着色器。

**在编辑器直接试。** 用 Hub 打开根目录，双击 [ColdStrait 场景](../Assets/Scenes/ColdStrait.unity)，点 Play。主菜单按 `Enter` 随机开战，或按 `F8` 自选部署。只想用图形界面构建时，退出播放后在 **File → Build Profiles** 切换至目标平台，再用 **Cold Strait → Build** 选择版本。

**用命令行拿到压缩包。** 关闭打开同一目录的编辑器。在工程根目录使用 Python 3.9+ 运行对应命令。只使用标准库。普通构建无需 Blender、Node.js、Unity CLI、额外 Python 库或单独购买人物素材。

| 构建环境 | 预检 | 编译、签名或校验、打包 |
| --- | --- | --- |
| [macOS → Mac 通用版](build/macos.md) | `python3 tools/build.py macos --check` | `python3 tools/build.py macos --zip` |
| [Windows → Windows x64](build/windows.md) | `py -3 tools/build.py windows --check` | `py -3 tools/build.py windows --zip` |
| [macOS → Windows x64](build/windows.md#从-mac-交叉构建) | `python3 tools/build.py windows --check` | `python3 tools/build.py windows --zip` |

Mac 交叉构建需先添加 **Windows Build Support (Mono)**。遇到找不到 Unity 的提示，用 `--editor` 指定安装位置，或设置 `UNITY_EDITOR`。表中的预检只读文件和编辑器信息，实际编译还会检查场景、资源、平台与脚本后端。

```text
Builds/Desktop/
├── macOS-universal/ColdStrait.app
├── Windows-x64/ColdStrait.exe
├── ColdStrait-0.5.0-macOS-universal.zip
└── ColdStrait-0.5.0-Windows-x64.zip
Logs/Desktop/
├── macOS-universal.log
├── macOS-universal.json
├── Windows-x64.log
└── Windows-x64.json
```

每次运行只生成所选目标。Windows 交付完整目录或 ZIP，直接复制单个 EXE 会缺少播放器和游戏数据。Mac 采用本机临时签名，未做 Apple 公证。构建输出和日志不进入版本库。

## 根据任务查阅

| 想完成的工作 | 阅读入口 |
| --- | --- |
| 了解购买、战斗和联机如何共用一条指令路径 | [运行时结构](engineering/architecture.md) |
| 排查出桥拥挤、增援走偏、舰艇绕远 | [地形、寻路与集结](engineering/navigation.md) |
| 修改模型、步兵远景、字体与授权资源 | [美术和资源边界](engineering/art.md) |
| 复测实际帧率、构建产物和生产界面 | [验收与回归](engineering/testing.md) |
| 调整构建行为或增加架构 | [Unity 构建入口](../Assets/Editor/DesktopBuild.cs) · [命令行工具](../tools/build.py) |
| 设计取胜规则或一组可复现的开局 | [对战和战役](design/modes.md) · [航道与扩张](design/terrain.md) |
| 了解兵营、编队、指令盘和集结旗 | [指挥手册](design/command.md) · [单页按键卡](reference/Tide-Commands.pdf) |
| 更换应用图标 | [图标设计与验收](design/icon.md) |

## 两种编译节奏

[构建脚本](../Assets/Editor/DesktopBuild.cs) 固定入口场景与桌面 Mono 后端，按架构分目录，完成后恢复之前的 Mac 架构选项。保留 `Library` 可以复用导入、着色器与 Bee 构建缓存。首次编译和切换平台一般比同目标增量构建慢。

- **日常迭代**　加 `--fast` 使用 LZ4。Mac 可按芯片选择 `--arch arm64` 或 `--arch x64`，减少每次输出的架构数量。
- **准备交付**　省略 `--fast` 使用 LZ4HC，加 `--zip` 自动打包并验证。压缩行为见 [Unity 对 LZ4HC 的说明](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/BuildOptions.CompressWithLz4HC.html)。
- **排错**　先读 `Logs/Desktop/` 对应平台日志里的首条报错。`.json` 是 Unity 成功构建的记录，最终以命令行的退出码和解压后验证为准。

## 交互海图与版本记录

本地用浏览器打开 [潮门三角洲海图](Tide/index.html#chart)，可查航程、拖动基地、比较炮舰射界、复制开局码。保留同目录内的脚本、图像和影片。在 GitHub 页面上直接查看 [快速开始](Tide/快速开始.txt) 或 [开局图解](design/modes.md)。

[潮门演示](Tide/Waterways-web.mp4)　·　[潮门试玩记录](Tide/验证.md)　·　[回澜群岬](Reach/index.html)　·　[双汊湾](Estuary/index.html)　·　[极夜航线](Whiteout/index.html)　·　[北岬装备](NorthCape/index.html)

旧版的启动文件名、协议和测量记录按当时版本保留。构建当前源码请使用本页上方的两份平台指南。
