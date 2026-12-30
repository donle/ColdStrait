# 双汊湾的地貌与部队

[战场手册](../../docs/Estuary/index.html)　·　[地图和兵力验证](../../docs/Estuary/验证.md)　·　[前版模型与音频](../Whiteout/README.md)

![双汊湾中桥与河心岛](../../docs/Estuary/Span.jpg)

## 渡口与矿脉

[Estuary.blend](Estuary.blend) 保留可编辑部件。[estuary.py](../Drydock/estuary.py) 定义桥面、钢梁、桥墩、铆钉、标线、浮标与富矿石。近远两档三角面数来自导出时的 [counts.json](counts.json)。

| 模型 | 场景位置 | 近景 | 远景 |
|---|---|---:|---:|
| Viaduct | 东西两侧的中央宽桥 | 22,960 | 2,760 |
| Span | 南、北两路的四座侧桥 | 22,240 | 2,616 |
| TideGauge | 标明浅滩通行带的浮标 | 3,392 | 960 |
| Motherlode | 河心岛的四处富矿 | 11,744 | 2,096 |

用 Blender 5.3 在工程根目录运行以下命令即可重做这组模型。导出器读取 Python 建模参数。若只调整了 Blender 工程，先将需要保留的改动同步回建模脚本。确认面数和轴向后，将导出的 `.fjmesh` 放入 [Forces](../../Assets/Resources/Forces)，保留已有 `.meta`。Unity 的 [ForceImporter](../../Assets/Editor/ForceImporter.cs) 读取两档网格。

```sh
"/Applications/Blender.app/Contents/MacOS/Blender" -b -t 8 -noaudio -P "$PWD/SourceArt/Drydock/bake.py" -- "$PWD/Temp/EstuaryBake" --estuary --pack
```

## 改动地形后

[FieldLayout.Delta](../../Assets/Scripts/Operations.cs) 给出地图外框、矿区、岩脊与中继塔坐标。[DeltaTerrain](../../Assets/Scripts/DeltaTerrain.cs) 计算河岸、中桥、浮标位置、路面、湿地和高地。东岸是西岸绕地图中心旋转 180° 的结果。地图俯视图的上方为正 Z 轴。[EstuaryStage](../../Assets/Scripts/EstuaryStage.cs) 和 [MarshGrass](../../Assets/Scripts/MarshGrass.cs) 负责场景布置、草丛实例和远景层次。

1. 在编辑模式运行 [EstuarySurface.Run](../../AgentScripts/EstuarySurface.cs)。它会一起更新 2048 × 1536 的线性地表纹理 `DeltaSurvey.png`、地形图层 `DeltaRelief.png`，以及单塔和三塔两套可建区域 `DeltaLots.bytes` 和 `DeltaTowers.bytes`。建筑半径改变也要重做可建区域。建造时仍逐个检查动态占用、工地连接和矿车通道。
2. 改变泥沙、碎石的纹理生成规则时，单独运行 [EstuaryGrain.Run](../../AgentScripts/EstuaryGrain.cs) 更新 `Alluvium.png`。[Estuary.shader](../../Assets/Resources/Ground/Estuary.shader) 将材质与地形字段混合。
3. 在演出场景 `ColdStrait` 的播放模式运行 [ReconPass.Delta](../../AgentScripts/ReconPass.cs)。以 1536 × 1056 正交俯视图生成 `output/Strait/ReconDelta.jpg`，复制到 `Assets/Resources/Front`，停止播放后运行 [FieldImports.Recon](../../AgentScripts/FieldImports.cs)。离线手册使用同一张底图。坐标或地形调整后同步检查其路线和矿区编号。
4. 运行 [EstuaryTrials.Geography](../../AgentScripts/EstuaryTrials.cs)、[BuildAreas](../../AgentScripts/BuildAreas.cs) 和 [EstuaryFlow.Full](../../AgentScripts/EstuaryFlow.cs) 复核可建区域、渡口和分队调度。烘焙文件已包含在工程里，日常运行无须重复生成。

## 会战接管

[WestBank.bytes](../../Assets/Resources/Front/WestBank.bytes) 保存一局双汊湾前 3,600 步的 80 条指令、玩家视野、编队和镜头。运行时重放这些指令。修改地形、兵种、经济、寻路或电脑行为后，请先在编辑模式运行 [EstuaryStrategy.Inspect](../../AgentScripts/EstuaryStrategy.cs)，核对三线驻点、队伍人数、矿站状态和接管后最初几秒的损失。调整脚本后用同文件的 `EstuaryStrategy.Bake` 更新记录，再在播放模式运行 [WestBankChecks.Verify](../../AgentScripts/WestBankChecks.cs)，核验选择、接管、存档、继续、重开和新战局。模拟规则如果与旧存档不兼容，须同时处理 `FieldRecord.Revision` 和联机版本。

## 大部队渲染

仓库随附由 `ConvoyBake.Portable` 生成的 [FieldColumn.asset](../../Assets/Resources/Front/FieldColumn.asset)。有可选人物包时，[ConvoyBake.Run](../../AgentScripts/ConvoyBake.cs) 在播放模式从工程里的车辆、骨架和动画制作 `Convoy.asset`（本地可选）。更换上述资源后再运行。每种步兵有 22 帧三维姿势。车体、炮塔、可后坐的炮管分别打批次，枪炮口跟随姿势或炮塔。远景由 [CompanyView](../../Assets/Scripts/CompanyView.cs) 选择可见实例，近景继续用精细模型与骨骼。视距切换不改变 [Skirmish](../../Assets/Scripts/Skirmish.cs) 中的状态、碰撞和射程。

[FlightView](../../Assets/Scripts/FlightView.cs) 和 [FieldFx](../../Assets/Scripts/FieldFx.cs) 在第一帧战场画面准备弹体与粒子。两种弹体在地面下短暂绘制，关闭阴影，粒子全透明。[ContactChecks.Run](../../AgentScripts/ContactChecks.cs) 要在进入播放模式后的主菜单首先执行，用来核实弹体回收和战局状态。实机首射时长由 [FieldBenchmark](../../Assets/Scripts/FieldBenchmark.cs) 记录。

## 河道、落位与回放

地形格、建筑占地与出口余量由 [Grid](../../Assets/Scripts/Grid.cs) 维护。[RouteSearch](../../Assets/Scripts/RouteSearch.cs) 使用项目内已有的 Burst 编译整数寻路循环。每张地图持有自己的搜索数组，每次调用只借用数组，不跨帧持有内存视图。更改邻接顺序、地表代价或相同优先级下的处理顺序都可能改变一局对战，先用 [RouteChecks](../../AgentScripts/RouteChecks.cs) 复核。

[FormationPlan](../../Assets/Scripts/FormationPlan.cs) 先分配整块队形，再逐车确认占位，避开采矿通道。将矿车和战斗单位混编时要留意车身长度。给队伍下令和预览使用相同的落位规则，预览只计入已经发现的敌军建筑。[March](../../Assets/Scripts/March.cs) 让相近的单位共享路径，在通道前收窄，再在开阔地展开。复测脚本和数据见 [过河与改令记录](../../docs/Estuary/验证.md)。

[人物、步枪、素材来源与制作记录](../../docs/Estuary/制作与来源.txt)　·　[项目原始素材清单](../../docs/素材.md)
