# 潮门三角洲的战场和舰队

[可旋转的 Blender 场景](Tidemouth.blend)包含四艘舰艇、三座海上设施和一枚浮标。场景按米建模，船艏沿 Blender 的 +Y，转入 Unity 后为 +Z。运行游戏直接读取 Assets 下的资源。以下导出步骤仅用于改图、改模或核对版本，均从工程根目录执行。

## 地形和通航

```sh
python3 -B SourceArt/Tide/bake_tide.py --sketch --yards --output Logs/CoastDraft
python3 -B SourceArt/Tide/bake_tide.py --output Logs/CoastExport
python3 -B SourceArt/Tide/verify_bake.py --samples 128
```

使用 Python、NumPy 和 Pillow。草图用于快速检查切岸、道路和可部署范围。完整导出复用回澜群岬的地表和陆路计算，单独生成 T51 资源。将导出目录中的 Ground 和 Front 与 Assets/Resources 下同名目录对照，保留 Unity 导入设置。验证工具重新生成临时文件，比对十二份游戏资源，并对随机密布设施后的水网做连通测试。加 `--lanes-only` 可单测现有资源。

- [bake_tide.py](bake_tide.py) 定义五块陆地、海岸样条、桥、浅滩、主路、矿区和推荐落点。战场中心为原点，向东、向北为正。
- [bake_channels.py](bake_channels.py) 生成船只通行网、十处油田和靠岸对。桥面是陆军路线，桥下是水路。浅滩切断航道。可登陆的滩头与能容纳平台、下水点的深水泊位分开计算。
- [bake_crossings.py](../Reach/bake_crossings.py) 为小队与宽队形计算各自的过河距离。T51 在五岸之间共有二十个入口，出发时把桥头和浅滩的实际排队代价计入路线。
- [swell.py](swell.py) 烘焙水面数据，配合着色器表现不同水深和近岸浪线。
- [TideGuide.cs](../../AgentScripts/TideGuide.cs) 在 Unity 内执行 `TideGuide.Run`，用运行时寻路器重新导出手册的地图数据。变动落点或目标后，复查 [plot.js](../../docs/Tide/plot.js) 的推荐开局，再执行 `node AgentScripts/tide_chart.cjs`。脚本内的计数是 0.5.0 回归基线。改变可用地块或规则时需同步评估开局码、存档兼容和联机版本。

### 海图的射界与航线

[TideGuide.cs](../../AgentScripts/TideGuide.cs) 将可航行水域按行压缩成 `lanes`，每段依次记录西端横坐标、纵坐标、连续格数。一个格点相隔 1 米。离线图用这些数据、炮舰射程、指挥部半径与泊位阻挡半径计算射界。部署时减去初始船坞占地。基地扩张模式没有初始船坞。实战中的 [Tideway](../../Assets/Scripts/Tideway.cs) 只扣除玩家已知的海上设施，避免暴露战争迷雾里的动态情报。

修改水道后，在工程根目录运行 [海图检查](../../AgentScripts/tide_chart.cjs)。脚本按格恢复航道，检查高桥、浅滩、深水泊位与滩头。每个初始和备用泊位都要能通往十座油田。逐段走查时，斜穿格角的路径要求两侧都可通行。参考航程从下水点算起，开局后新建的平台和舰艇避让可能改变实际航程。再用 [TideCoverage.cs](../../AgentScripts/TideCoverage.cs) 将部署预览与实际射界逐格核对。

## 模型和图标

```sh
blender -b --factory-startup --threads 7 --python-exit-code 1 --python SourceArt/Drydock/bake.py -- Logs/TideArtExport --tide --icons --pack --review
```

[shipwright.py](shipwright.py) 使用项目造型工具构建船体、甲板、炮塔、烟囱、艇艏跳板和平台。可附加 `--only=Ferry,Shipyard` 仅检查指定模型。`.fjmesh` 交给工程的 [ForceImporter](../../Assets/Editor/ForceImporter.cs)，放在 Assets/Resources/Forces。小图标放在 Assets/Resources/Icons。后缀为 `_proof.png` 的审核图和 Blender 源场景不打入玩家包。

| 模型 | 近景三角形 | 远景三角形 |
| --- | ---: | ---: |
| 燕鸥巡逻艇 | 12,416 | 1,520 |
| 箭鲨鱼雷艇 | 14,464 | 2,356 |
| 镇海炮舰 | 19,992 | 1,932 |
| 海象登陆艇 | 18,176 | 1,628 |
| 浮式炮台 | 16,728 | 2,316 |
| 海上采油台 | 26,980 | 3,976 |
| 潮门船坞 | 36,314 | 3,138 |
| 油田浮标 | 1,336 | 304 |

数据来自 [counts.json](counts.json)。船尾泡沫由 [TideSurface](../../Assets/Scripts/TideSurface.cs) 沿实际航迹拼入一份动态网格。沉没动画保留有限数量的残骸，视觉效果不参与战斗判定。

## 音效

```sh
python3 -B SourceArt/Tide/soundings.py --out Logs/TideSoundExport
```

[soundings.py](soundings.py) 使用固定随机源合成四个环境和动作音效。资源在 Assets/Resources/Audio，游戏中由 [FieldAudio](../../Assets/Scripts/FieldAudio.cs) 混合。手册短片另用 [tide_film.py](../../AgentScripts/tide_film.py) 按录制时导出的音效事件对齐。
