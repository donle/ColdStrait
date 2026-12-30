# 桌面验收记录与复测

[文档目录](../README.md) · [macOS 构建](../build/macos.md) · [Windows 构建](../build/windows.md)

## 构建结果

在 [源码提交 c0047dc](https://github.com/donle/ColdStrait/commit/c0047dcfb699f7f543e3a91d1a3a4157cf46f6be) 的全新 GitHub 克隆上验证。两个目标使用独立目录，初始均无项目 `Library`、本地构建产物和可选人物包。主机为 Apple M1 Max，Unity 6000.7.1f1。表中耗时来自各自的 BuildReport，两个任务同时运行，不适合据此比较平台速度。

| 目标 | 结果 | 实际验证边界 |
| --- | --- | --- |
| macOS Universal | 257.19 秒，0 错误，1 警告 | 主程序和四个动态库均有 `arm64` 与 `x86_64`。解压、严格签名校验、Apple 芯片实机对战均通过 |
| Windows x64 | 343.26 秒，0 错误，0 警告 | 从 Mac 用 Windows Build Support (Mono) 交叉编译，解压后核对 x64 PE、运行库、D3D12、资源、图标和字体。未在 Windows 系统上运行 |

Mac 警告来自 Unity 对 Intel 架构的弃用提示。单独运行 `--arch arm64 --fast` 和 `--arch x64 --fast` 也都通过。Intel 验证覆盖二进制结构和签名，未在 Intel 电脑实测。

图标检查还从 EXE 的图标组读取了 9 档资源，并与应用包中的 ICNS 比较。16、32、48、128 和 256 像素共有档位的主体像素颜色一致。

## 从压缩包开始的验收路线

1. 将 ZIP 解压到新的空目录。确认应用图标正确，使用桌面可执行文件启动，查看标题、中文标点和鼠标光标。
2. 按 `F8` 打开潮门部署，载入 `T51/-117,72/87,-88/5241`。按 `Shift + Enter` 停在第 0 秒，按 `9` 召回开局舰队。右击 01 号油田，按 `Enter` 开动。
3. 按 `B` 检查兵营位于第二排左侧，点「陆军」确认首排出现海岸步兵与反装甲兵。训练各一名，观察价格、队列、实际出口和独立集结旗。按 `F7` 切到船坞再按 `U`，面板应切换为海军。
4. 框选一组部队，按住右键拖方向，按 `C` 切换队形。经过桥面后，检查后排能否跟上，前排会否重新展开。缩近、拉远各两次，观察士兵、车辆、炮口与选中环。
5. 单人暂停后保存再加载，确认作战指令和探索进度恢复。局域网另用两台同版机器试建房、出兵和结算。
6. 对照机型、分辨率、画质和测试时长再看性能。若使用其他显卡、Windows 原生机器或另一档画质，应另外记录。

## 实测 · 大规模持续交战

**1920 × 1080，Metal，自动画质，120 帧上限，64 GiB 内存。** 程序来自全新克隆的通用版压缩包，强制使用随包字体。基准场景会补充交战单位以维持压力。采样时共有 281 至 288 个单位，包含海陆战斗。窗口始终在前台，渲染比例为 1.00。

| 采样时间 | 样本 | 平均 FPS | 1% 低帧 | 最低一秒帧数 | P99 帧时 | 最慢帧 |
| --- | --- | --- | --- | --- | --- | --- |
| 180.01 秒 | 21,437 | 119.09 | 79.62 | 117 | 11.750 ms | 23.874 ms |

1% 低帧按最慢 1% 帧的平均耗时换算。有 2 帧超过 16.667 ms，分别为 16.885 和 23.874 ms。结果限于这一台设备和场景，不能推断所有电脑都能持续达到 60 帧。

[汇总数据](results/summary.csv) · [逐秒记录](results/windows.csv) · [两个慢帧](results/intervals.csv) · [采样实现](../../Assets/Scripts/FieldBenchmark.cs)

### macOS 终端

从工程根目录运行。移除 `-straitQuick` 可将 20 秒压力测试扩展至上面的 180 秒。完成时程序会退出并输出 `STRAIT completed`。

```sh
mkdir -p Logs/Desktop/Runtime
"Builds/Desktop/macOS-universal/ColdStrait.app/Contents/MacOS/Cold Strait" \
  -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 \
  -straitBenchmark -straitTide -straitMass -straitQuick -straitBundledFont \
  -logFile "$PWD/Logs/Desktop/Runtime/Battle.log"
python3 -B AgentScripts/benchmark_report.py Logs/Desktop/Runtime/Battle.log
```

### Windows PowerShell

```powershell
New-Item -ItemType Directory -Force Logs\Desktop\Runtime | Out-Null
$log = Join-Path $PWD 'Logs\Desktop\Runtime\Battle.log'
$flags = '-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -straitBenchmark -straitTide -straitMass -straitQuick -straitBundledFont -logFile "' + $log + '"'
Start-Process '.\Builds\Desktop\Windows-x64\ColdStrait.exe' -ArgumentList $flags -Wait
py -3 -B AgentScripts/benchmark_report.py $log
```

### 编辑器回归

以下测试需要已连接 Unity CLI 与 Unity Pipeline。先打开 [入口场景](../../Assets/Scenes/ColdStrait.unity)。保持在编辑模式运行前两项。

```sh
unity command script run --file AgentScripts/CommandChecks.cs --entry CommandChecks.Run --timeout 170
unity command script run --file AgentScripts/TideChecks.cs --entry TideChecks.Run --timeout 170
```

进入 Play 模式，在标题页运行以下各项，过程中不要手动操作。测试脚本位于 `Assets` 外，只供开发检查使用。

```sh
unity command script run --file AgentScripts/DesktopChecks.cs --entry DesktopChecks.Run --timeout 170
unity command script run --file AgentScripts/CompanyChecks.cs --entry CompanyChecks.Run --timeout 170
unity command script run --file AgentScripts/TideControls.cs --entry TideControls.Run --timeout 170
unity command script run --file AgentScripts/PanelChecks.cs --entry PanelChecks.Run --timeout 170
```

检查输出中是否出现 `PASS`，面板检查应为 `issues=[]`。本次独立副本通过六图双方集结、两类步兵实际购买、18,000 次模型状态检查、十处油田比较、远征建港、海军快捷键和 640 × 480 标题布局。更多手册与地图测试见 [寻路回归](navigation.md)。
