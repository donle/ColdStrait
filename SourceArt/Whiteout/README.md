# 极夜航线的模型、环境与声音

[试玩说明](../../README.md)　·　[实机画面](../../docs/Whiteout/index.html)　·　[原始模型与授权](../../docs/素材.md)

## 从 Blender 到战场

[Whiteout.blend](Whiteout.blend) 是本次新增的可编辑装备和港口部件。[北岬工程](../Drydock/NorthCape.blend) 中保留了我方车辆、生产设施和步兵装备。两组模型沿用同一套材质和坐标规范。红方主战坦克「北极星」与青方「枪骑」采用不同的炮塔、车体和行走机构，实战中的价格和战斗属性对等。

| 文件 | 用途 | 近景三角面 | 远景三角面 |
|---|---|---:|---:|
| Boreal | 敌方主战坦克 | 59,748 | 7,564 |
| Skua | 侦察支援机 | 4,948 | 1,870 |
| WhiteGull | 白鸥号渡轮 | 11,006 | 2,882 |
| Freight | 货柜 | 15,264 | 2,148 |
| Vein | 露天矿脉 | 7,656 | 1,296 |
| Pallet | 码放货物 | 10,176 | 1,432 |
| Quay | 岸段与码头 | 9,020 | 2,364 |
| Terminal | 客运站 | 7,860 | 2,356 |

面数取自 [counts.json](counts.json)，每行的两个数字对应导出时生成的两档模型。海岸步兵和反装甲兵另用 [MarchingKits.cs](../../AgentScripts/MarchingKits.cs) 烘焙共用现有骨架的远景网格，分别为 4,173 和 6,476 个三角面。近景仍播放原有骨骼动作。

![白鸥号驶离码头的三维实景](../../docs/Whiteout/Vessel.jpg)

### 重新导出

1. 在项目根目录执行下面的 Blender 命令，输出放在独立工作目录。建模参数在 [whiteout.py](../Drydock/whiteout.py)，面片生成、磨损和部件层级在 [forge.py](../Drydock/forge.py) 与 [bake.py](../Drydock/bake.py)。
2. 比对导出的面数和透视图，确认部件轴心没有偏移后，将需要更新的 `.fjmesh` 文件覆盖到 [Forces](../../Assets/Resources/Forces) 中，保留 Unity 现有的 `.meta`。带有 `FJ02` 头的部件由 [ForceImporter](../../Assets/Editor/ForceImporter.cs) 导入。仅修改 `.blend` 不会自动更新程序化导出的模型。
3. `--pack` 保存 Blender 工程，`--icons` 额外渲染图标，`--only=Boreal` 可选单种模型。远景岩石来自项目已有的 CC0 岩石。第二条命令单独输出它们的简化网格。
4. 弹体与车体动作在 [FlightView](../../Assets/Scripts/FlightView.cs)、[EquipmentMotion](../../Assets/Scripts/EquipmentMotion.cs) 中。新增或更名可动部件时同步检查炮口、履带和开火动作。

```sh
"/Applications/Blender.app/Contents/MacOS/Blender" -b -t 8 -noaudio -P "$PWD/SourceArt/Drydock/bake.py" -- "$PWD/Temp/WhiteoutBake" --whiteout --pack
"/Applications/Blender.app/Contents/MacOS/Blender" -b -t 8 -noaudio -P "$PWD/SourceArt/Whiteout/rock_lod.py" -- "$PWD/Temp/WhiteoutRocks"
```

## 画面与界面

- [菜单与战役画面](Prompts.md) 为本次生成的原创插图，分别使用 [Strait.png](../../Assets/Resources/Front/Strait.png) 和 [Crossing.png](../../Assets/Resources/Front/Crossing.png)。选择项、文字、飘雪、光晕独立绘制。主菜单插画不参与战斗建模。
- [侦察地形图](../../AgentScripts/ReconPass.cs) 取自三张实机场景的俯视渲染。[RadarChart](../../Assets/Scripts/RadarChart.cs) 叠加视野、部队、镜头范围与目标点。
- [海岸地貌](../../Assets/Scripts/Headland.cs) 和 [针叶林](../../Assets/Scripts/FirGeometry.cs) 使用低细节网格和实例化批次。[海面](../../Assets/Resources/Ground/Tide.shader)、[车辙](../../Assets/Resources/Ground/TrackBed.shader) 与 [地面指示](../../Assets/Resources/Ground/Stencil.shader) 由着色器处理。
- [面板材质](../../Assets/Resources/Front/Instrument.shader) 与 [面板形状](../../Assets/Scripts/DeckSurface.cs) 分工绘制拉丝、切角、凹槽和刻度。[指令盘](../../Assets/Scripts/CommandWheel.cs) 根据选中对象改变扇区含义。图案来自 [Insignia](../../Assets/Scripts/Insignia.cs)，指针由 [OrderPointers](../../AgentScripts/OrderPointers.cs) 生成。
- Unity 导入辅助脚本在 [AgentScripts](../../AgentScripts)。`FieldImports` 管理图像与地貌材质，`MarchingKits.Run` 构建步兵远景网格，`ReconPass.Run` 生成地图底图。修改资源后再按需执行。成品已含对应资源。

## 声音

[音频目录](../../Assets/Resources/Audio) 仅包含本项目的声音。使用 Sound 生成的原创配乐和拟音经过剪辑、循环衔接与音量调整。环境底噪和部分短音效沿用程序合成。[FieldAudio](../../Assets/Scripts/FieldAudio.cs) 控制混音和播放。

- `Icewatch` 与 `Windward` 是两条长音轨，使用流式 Vorbis。短音效采用加载时解压的 PCM，导入设置见 [FieldMix.cs](../../AgentScripts/FieldMix.cs)。
- `Tracks` 根据可见车辆的运动和镜头高度淡入淡出。`Deck`、`Latch`、`Confirm` 用于面板、切换和确认反馈。`Contact`、`Burst`、`Cannon`、`Hulk`、`Impact` 用于警报和交火。
- 主音量与音效、环境声、配乐三个通道可在 F1 中独立调整。演示片中的立体声直接取自游戏混音。
