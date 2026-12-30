# 北岬装备的模型源文件

[查看 14 项对照](../../output/pdf/NorthCape.pdf) · [看 66 秒实机动作](../../docs/NorthCape/Review.mp4) · [模型表与素材来源](../../docs/素材.md) · [四张原画与提示词](../Concepts/Prompts.md)

## 先看一辆坦克

1. 用 Blender 打开 [NorthCape.blend](NorthCape.blend)。场景里按行摆好了八座设施和四辆车。靠近前排的小物件是步兵装备与弹体。
2. 在右上角的大纲视图展开 **Lancer**，选中炮塔或车体。按小键盘句点聚焦。没有数字键盘时，使用三维视图的 **View → Frame Selected**。按住鼠标中键拖动可绕着它看。
3. 看[车辆原画](../../Assets/Resources/Concepts/01-Armour.png)中的炮塔外缘和两侧护板，接着看[渲染特写](../../docs/NorthCape/Lancer_proof.png)。装甲靠弧形截面逐层外扩，炮塔下缘和车体之间留出一圈阴影，车首两个吊耳、灯组和侧面的负重轮各有独立形状。
4. 在游戏主菜单按 C 看原画，按 V 切换旧模型。切回新模型，点「行驶」看履带，再点「射击」看炮管后坐。

**编辑前先另存一份。** 这份 Blender 工程供检查、手工调整和渲染，保留了高精度网格和可动部件。完整人物由 Unity 给骨架配装后生成，请在 Unity 中查看 [Rifle](../../Assets/Resources/Forces/Rifle.prefab) 和 [Grenadier](../../Assets/Resources/Forces/Grenadier.prefab)。

## 改哪个文件

| 想修改的内容 | 位置 |
|---|---|
| 枪骑、风隼、骤雨、拓荒 | [armour.py](armour.py) 中的 `lancer`、`kite`、`volley`、`mule` |
| 指挥部、兵营、炮台、雷达 | [docks.py](docks.py) 中的 `bastion`、`barracks`、`sentry`、`relay` |
| 电站、熔炼厂、战车厂、中央中继塔 | [works.py](works.py) 中的 `dynamo`、`smelter`、`foundry`、`beacon` |
| 头盔、护肩、护膝、发射筒与弹体 | [gear.py](gear.py) 中的 `infantry_kit` 和 `flight_models` 及各自调用的造型函数 |
| 曲面、倒角、管线、阵营色、粗糙度 | [forge.py](forge.py) 与 [enamel.json](enamel.json) |
| 轮组、履带、雷达、风扇、吊机、炮口与卷帘门 | [EquipmentMotion.cs](../../Assets/Scripts/EquipmentMotion.cs) |
| 步兵配件挂点与行走、瞄准、后坐 | [InfantryOutfit.cs](../../Assets/Editor/InfantryOutfit.cs) 与 [RifleMotion.cs](../../Assets/Scripts/RifleMotion.cs) |

脚本以米为单位，Blender 中 Z 轴朝上，车头朝 +Y，多数建筑入口朝 −Y。展台总图额外旋转了车身和炮台，方便在同一个画面里看正面。导出时会转换为 Unity 的 Y 轴朝上。改动炮塔、炮管和轮轴位置时，保留部件名称、父子关系及转轴。改变发射筒位置时也要移动对应的 `Muzzle` 挂点。

## 把改动带回 Unity

**手工编辑 .blend 后保存，游戏里的模型不会自动更新。** 当前流程由 [bake.py](bake.py) 读取上面的造型脚本，一次生成可编辑的场景与供 Unity 使用的文件。要复现游戏里的版本，请修改相应的脚本。重新运行生成器会在输出目录创建一份新的场景。

在终端进入包含 `Assets` 和 `SourceArt` 的 ColdStrait 根目录，使用本机 Blender 5.3.1。下面把结果写到新目录，便于先确认外观。

```sh
dest="$(mktemp -d /private/tmp/NorthCape.XXXXXX)"
printf '%s\n' "$dest"
"/Applications/Blender.app/Contents/MacOS/Blender" -b --factory-startup -t 5 \
  --python-exit-code 1 -P SourceArt/Drydock/bake.py -- "$dest" --pack --review --icons
```

只想试一辆坦克时，给最后一行加上 `--only=Lancer`。仅生成测试图时可加 `--fast`，它会跳过遮蔽采样并降低渲染质量。局部生成的文件只含选中的模型，不能拿它的总场景或统计表替换全套版本。

- **网格**　将修改过的同名 `.fjmesh` 复制到 [Forces](../../Assets/Resources/Forces)，保留 Unity 的 `.meta` 文件。[ForceImporter](../../Assets/Editor/ForceImporter.cs) 会读入两档网格和共用转轴。配件和弹体只有一档。
- **图标**　将四辆车、八座设施的同名透明 PNG 放入 [Icons](../../Assets/Resources/Forces/Icons)。文件名以 `_proof.png` 结尾的是大幅检查图，存入 [docs/NorthCape](../../docs/NorthCape)。两张步兵图标取自 Unity 装配后的角色，需要单独更新。
- **场景和材质**　全量生成后确认为同一版时，将 `NorthCape.blend`、`counts.json` 和 `enamel.json` 更新到本目录。更改配色后，在 Unity 退出播放，点 **Cold Strait → Prepare shipyard finishes**。持久的颜色修改应写入 `forge.py`，以便下次导出保留。
- **人物**　只改步兵配件时，等 `InfantryKit.fjmesh` 导入完成后点 **Cold Strait → Fit field equipment**。若连人体、步枪或基础动作也改过，先点 **Cold Strait → Prepare coast infantry**。这两个菜单会写回对应的预制体，保留好手工改过的版本。
- **现场检查**　在 [ColdStrait.unity](../../Assets/Scenes/ColdStrait.unity) 点播放，检查图鉴近景、实景和战场远景。独立应用需要重新构建才会反映修改。

要用前一步导出的完整场景再生成总图和应用图标，在同一终端继续运行下方命令。[presentation.py](presentation.py) 仅调整这次渲染，不保存对 Blender 源场景的修改。

```sh
"/Applications/Blender.app/Contents/MacOS/Blender" -b "$dest/NorthCape.blend" -t 5 \
  --python-exit-code 1 -P SourceArt/Drydock/presentation.py -- "$dest" --icon --parade
```

生成的 `Parade.png` 是[总图](../../docs/NorthCape/Parade.png)，`FleetMark.png` 对应[应用图标](../../Assets/Art/Drydock/FleetMark.png)。

## 看模型时常用的五个词

- **剪影辨识度**　只看轮廓，也能认出一辆车是火箭车还是采矿车。
- **倒角**　把尖锐的边切成窄斜面或圆弧，让光线在装甲边缘形成细亮线。
- **环境光遮蔽**　模拟缝隙和部件接触处被周围物体挡住光线而变暗的效果。正式导出时从表面向外采样 12 个方向。
- **细节层次（LOD）**　按模型在画面里所占的大小切换精细度，近景看清细节，远景降低绘制负担。
- **转轴**　零件转动时围绕的直线。转轴偏离车轮中心，行驶时轮胎就会一上一下地跳。
