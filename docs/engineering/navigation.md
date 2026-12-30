# 地形、寻路与集结

[文档目录](../README.md) · [运行时结构](architecture.md) · [玩家的地图决策](../design/terrain.md)

## 三个位置要分清

| 对象 | 例子 | 负责的代码 |
| --- | --- | --- |
| 命令目标 | 兵营与车厂的集结旗、右击的地面坐标 | [FieldOrder](../../Assets/Scripts/FieldOrder.cs)、[Skirmish](../../Assets/Scripts/Skirmish.cs) |
| 实际落位 | 坦克旁移到宽度足够的车位，步兵在另一排展开 | [FormationPlan](../../Assets/Scripts/FormationPlan.cs) |
| 正在经过的位置 | 进桥前排队、穿过桥面、出桥后重新展开 | [March](../../Assets/Scripts/March.cs)、[Grid](../../Assets/Scripts/Grid.cs) |

收到同一个旗点的单位可以有不同的最终位置。排查“走偏”时，先比较 `DestinationFor(unit)` 和对应的集结旗，再看 `unit.goal` 是否有足够的空间，最后才是 `unit.pos` 的移动轨迹。

## 陆地

- [ReachTerrain](../../Assets/Scripts/ReachTerrain.cs) 读取自由开局地形。坐标从战场中心起算，逻辑使用二维平面，画面把它映射到 Unity 的 XZ 平面。向东、向北为正。
- [Grid](../../Assets/Scripts/Grid.cs) 维护可通行格、净空和建筑占地。对车辆而言，中心格可走仍可能不足以停下整辆车。矿车还需要预留返程和出入口，相关计算在 [HaulRoad](../../Assets/Scripts/HaulRoad.cs)。
- [RouteSearch](../../Assets/Scripts/RouteSearch.cs) 用整数代价和堆搜索路径。邻居遍历顺序和同分时的选择会影响回放，比较新旧方案时要用同一初始局面与命令序列。
- [FormationPlan](../../Assets/Scripts/FormationPlan.cs) 按队形、占地和朝向安排位置。大地图的旗点增援按兵种寻找可用位置，步兵横纵间距为 1.88、1.95 米，车辆为 3.76、5.55 米。若两条补给线交叉，先看停靠区、建筑出口与分矿通道。
- [March](../../Assets/Scripts/March.cs) 将通道使用情况计入行军，路线失效时按组修复。做拥堵回归时同时记录先头过桥时间、尾队过桥时间、停止前进的最长时段和到达分布。

## 水面

![上层桥面与下层水道](../Tide/Crossing.jpg)

[Hydrography](../../Assets/Scripts/Hydrography.cs) 管理航道、油田、下水点与海岸。[Tideway](../../Assets/Scripts/Tideway.cs) 处理舰艇可达性、水面设施占地与射界，[FleetMovement](../../Assets/Scripts/FleetMovement.cs) 负责舰队移动。

1. 可登陆的滩头需要接得上陆路。建港还得容纳船坞、朝向及下水空间。让一个点同时承担两种资格，会把部分可登陆海岸错误地排除。
2. 七座桥要同时通过桥面陆军和桥下舰船的测试。三处浅滩开放陆路并截断水路。斜穿格角时同时检查相邻两格。
3. 部署页按初始泊位估算航程。实际航线允许因新平台、交通和己方已知障碍而变化。射界预览不能借未侦察的海上建筑泄露敌情。
4. 登陆艇抵岸后的卸载、运力分配和远征建港由 [Amphibious](../../Assets/Scripts/Amphibious.cs) 等文件处理。油田与港区建造约束见 [HarbourWorks](../../Assets/Scripts/HarbourWorks.cs)。

## 从改图到回归

只编译游戏时无需重新烘焙。地图维护使用 Python、NumPy、Pillow，交互海图检查使用 Node.js。下面的完整检查会在临时目录生成资源并逐项比较，原始工程资源保持不变。

```sh
python3 -B SourceArt/Tide/verify_bake.py --samples 128
node AgentScripts/tide_chart.cjs
node AgentScripts/tide_controls.cjs
```

仅核对现有水网可加 `--lanes-only`。修改地图时参考 [导出步骤](../../SourceArt/Tide/README.md)，先输出到新的临时目录，核对 12 项资源、初始点与泊位，再更新 [TideGuide](../../AgentScripts/TideGuide.cs) 导出的海图数据。Windows 上用 `py -3` 代替 `python3`。

地图或规则改变后，重放同岸、隔河、近岸炮击、内陆防守和远征开港五类案例。若改变了旧开局码的含义，先处理旧存档、回放和联机版本，再更新期望值。
