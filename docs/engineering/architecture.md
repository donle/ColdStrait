# 一道指令怎样抵达战场

[文档目录](../README.md) · [地形与寻路](navigation.md) · [回归测试](testing.md)

入口是 [ColdStrait.unity](../../Assets/Scenes/ColdStrait.unity)。打开场景后先找 [BattleCommand](../../Assets/Scripts/BattleCommand.cs)，它管理视角、选择、输入和对局生命周期。搜索 `partial class Skirmish` 可以跨文件追踪模拟状态的读写。

```mermaid
flowchart LR
    A["键鼠与指令面板"] --> B["FieldOrder 玩家命令"]
    B --> C{"单人或联机"}
    C -->|单人| D["Skirmish.Execute"]
    C -->|双人| E["DuelLink 房主排序"]
    E --> D
    D --> F["Skirmish.Tick 每秒 30 次"]
    D -->|单人已接受的指令| G["FieldRecord"]
    G -->|读档与回放| D
    F --> H["FrontView 与 CompanyView"]
    F --> I["CommandPanel 与战术地图"]
```

## 例子 · 在兵营购买一名步兵

1. [ProductionPanel.cs](../../Assets/Scripts/ProductionPanel.cs) 用 `facility`、`battalion` 和海军列表决定卡片顺序。卡片的图片、名字、价格和点击事件必须指向同一个 `Kind`。`U` 的上下文切换在 [BattleCommand.cs](../../Assets/Scripts/BattleCommand.cs)。
2. 在 [OperationControl.cs](../../Assets/Scripts/OperationControl.cs) 追踪指令提交。单人模式把命令交给 `Battle.Execute`。局域网模式把命令放入联机队列，由房主确定执行顺序。
3. [FieldOrder.cs](../../Assets/Scripts/FieldOrder.cs) 定义动作和参数。[Manufacturing.cs](../../Assets/Scripts/Manufacturing.cs) 的 `Order` 检查前置条件、资金、生产建筑、人口和队列上限。批量请求最多购买 5 名，会根据剩余额度缩小订单。
4. `Produce` 为工单分配可用设施。大地图中，同一建筑在一个模拟步里只处理一个工单。低电力时生产速度降至正常的 30%。大地图队列最多 30 项，小地图最多 10 项。
5. [Skirmish.cs](../../Assets/Scripts/Skirmish.cs) 的 `Deploy` 选择出口，设置 `trainedBy`。`DestinationFor` 依次读取本建筑独立旗、同类旗和通用旗。[FormationPlan.cs](../../Assets/Scripts/FormationPlan.cs) 将旗点转成适合单位占地的目标位置。
6. [FrontView.cs](../../Assets/Scripts/FrontView.cs) 同步近景和特效，[CompanyView.cs](../../Assets/Scripts/CompanyView.cs) 提交远景实例。两者使用同一支部队的状态。相机拉远、模型切换和动作表现都不应改变模拟结果。

## 时间、存档与双人对战

| 位置 | 约定 | 修改时要看的地方 |
| --- | --- | --- |
| [Skirmish](../../Assets/Scripts/Skirmish.cs) | 固定步长 `1/30` 秒。每方大地图最多 144 个单位，小地图 64 个 | 帧率和游戏速度分开处理。计时与伤害使用模拟步长 |
| [FieldRecord](../../Assets/Scripts/FieldRecord.cs) | 单人记录保存开局参数、带步号的已接受指令以及选择、分组和探索等本地信息。当前版本号为 9 | 修改序列化或重放语义时核对旧存档和状态摘要。正式文件名为 `Tide.sav`、`Tide.replay` |
| [DuelLink](../../Assets/Scripts/DuelLink.cs) | 两台设备以局域网 IPv4、六位房间码和 TCP 38917 建立直连。房主按步组织双方输入 | 先比较两端版本和开局参数。新增动作时同时检查读写顺序、校验逻辑和断线提示 |
| [Operations](../../Assets/Scripts/Operations.cs) | `BattlePlan` 定义战区、模式、难度、开局编成和目标 | 新增规则时保留已有枚举序号，分别验证单人、联机与章节可用性 |

在同一局域网内联调时，使用同一提交构建两端，先创建房间，再由另一端输入房主的局域网地址和房间码。联机菜单不暂停战局，断线后本局不能续接。

## 渲染预算

[FrameBudget.cs](../../Assets/Scripts/FrameBudget.cs) 从质量配置复制运行时管线实例，按画质和画面压力调整渲染比例、阴影与细节。自动模式的目标上限为 120 帧。注意 **帧率上限、平均帧率、1% 低帧** 是三个不同指标。

远景步兵共用姿态网格，战车分车体、炮塔和炮管，舰艇另有雷达、跳板和载荷。拉近时分帧激活细节模型，降低单帧创建开销。性能回归时先比较同样的摄像机、战区和部队规模，再区分主线程、模拟和 GPU 的耗时。见 [复测命令与实测数据](testing.md)。

## 常用修改入口

| 工作 | 先看 | 随后验证 |
| --- | --- | --- |
| 改价格、射程、生产时间 | [Orders.cs](../../Assets/Scripts/Orders.cs) | 面板文字、AI 预算、胜负时间 |
| 改兵种或克制关系 | [Combat.cs](../../Assets/Scripts/Combat.cs) | 伤害、射程、岸上与水面目标限制 |
| 改装载与远征 | [Amphibious.cs](../../Assets/Scripts/Amphibious.cs) | 舱位、碰岸、卸载和新船坞 |
| 改油田或建设范围 | [HarbourWorks.cs](../../Assets/Scripts/HarbourWorks.cs) | 海图、供电、批次、胜利判定 |
| 改地形 | [SourceArt/Tide](../../SourceArt/Tide/README.md) | 通航、出生点、可建性、旧开局码 |
| 改平台输出 | [DesktopBuild.cs](../../Assets/Editor/DesktopBuild.cs) 与 [build.py](../../tools/build.py) | 关闭编辑器，分别从新目录构建并解压检查 |
