# 美术、模型与资源边界

[文档目录](../README.md) · [桌面图标](../design/icon.md) · [地图烘焙](navigation.md)

## 下载源码后已经具备的资源

| 资源 | 运行时入口 | 继续制作 |
| --- | --- | --- |
| 原创陆军、舰艇、岸防设施 | [Forces](../../Assets/Resources/Forces)、[Models](../../Assets/Resources/Models) | [北岬装备](../../SourceArt/Drydock/README.md)、[潮门建模](../../SourceArt/Tide/README.md) |
| 地形、海岸与水网 | [Ground](../../Assets/Resources/Ground)、[Front](../../Assets/Resources/Front) | [双汊湾](../../SourceArt/Estuary/README.md)、[回澜群岬](../../SourceArt/Reach/README.md) |
| 概念图、菜单和卡片 | [原画](../../Assets/Resources/Concepts)、[单位图标](../../Assets/Resources/Icons) | [原画制作记录](../../SourceArt/Concepts/Prompts.md) |
| 战场音效和音乐 | [Audio](../../Assets/Resources/Audio) | [FieldAudio](../../Assets/Scripts/FieldAudio.cs)、[海浪和机械声合成](../../SourceArt/Tide/soundings.py) |

首次编译无需安装 Blender、导入素材商店包或运行地图脚本。Unity 的资源引用依赖 `.meta` 中的 GUID，移动资源时一起移动其元文件。新建完整项目副本时，保留 `Packages/manifest.json` 和 `Packages/packages-lock.json`。

## 两种步兵如何工作

默认模型由 [foundry.py](../../SourceArt/foundry.py) 定义。[海岸步兵](../../Assets/Resources/Models/Rifle.prefab) 和 [反装甲兵](../../Assets/Resources/Models/Grenadier.prefab) 均已随仓库提供。

- 近景由 [FieldInfantry](../../Assets/Scripts/FieldInfantry.cs) 控制髋、膝、躯干、瞄准和后坐。武器端点跟随姿态。敌我使用不同材质。
- 远景从 [FieldColumn.asset](../../Assets/Resources/Front/FieldColumn.asset) 读取。每种步兵有 22 帧，包括待机、瞄准、4 帧后坐和 16 帧跑步。战车几何分车体、炮塔和炮管，保留射击端点。
- 如果本地另有完整授权的人物装备，近景可使用 `Forces/Rifle` 和 `Forces/Grenadier`，远景可以加载对应的 `Front/Convoy`。相关原始包、预制体、头像和动作缓存由 [.gitignore](../../.gitignore) 排除。历史截图可能出现这套精细人物，兵种、造价、指令与作战规则相同。

修改默认模型后，在 Unity 编辑模式从工程根目录运行以下命令。先确认编辑器已连接 Unity CLI 和项目 Pipeline。只在计划更新资源时运行，它会重写 `FieldColumn.asset` 并保存资产。

```sh
unity command script run --file AgentScripts/ConvoyBake.cs --entry ConvoyBake.Portable --timeout 170
```

检查日志中的 2 种步兵、4 款车辆与武器端点，再跑 [远近景和出兵检查](testing.md)。[ConvoyBake.Run](../../AgentScripts/ConvoyBake.cs) 供使用可选授权骨骼的本机工程在播放模式运行，输出文件不同。

## 字体

macOS 优先读取苹方或冬青黑体，Windows 优先读取 Microsoft YaHei 或 Microsoft YaHei UI。找不到可用字体时，读取 [ColdStraitUI.ttf](../../Assets/Resources/Fonts/ColdStraitUI.ttf)，也可以在启动参数中添加 `-straitBundledFont` 强制复验。子集覆盖当前界面需要的字符，输入自定义文本时仍可能遇到未收录的字。

这份静态字体来自 [Google Fonts 的 Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc)，固定字重为 500，按界面字符裁剪后重命名。保留 [SIL Open Font License 原文](../../Assets/StreamingAssets/Notices/ColdStraitUI-OFL.txt)，Unity 会将这份说明放入 `StreamingAssets/Notices`。[授权条款](https://openfontlicense.org/open-font-license-official-text/)与原始版权声明随字体分发。

只检查字形覆盖时需要安装 fontTools。本次使用 4.60.2。执行第二条命令前准备原字体，文件的 SHA-256 须等于 [脚本](../../tools/subset_font.py) 中的 `EXPECTED`。更新上游版本时重新核对许可和校验值。

```sh
python3 tools/subset_font.py
python3 tools/subset_font.py "/path/to/NotoSansSC[wght].ttf"
```

## 署名与许可

[历史素材清单](../素材.md) 记录了海岸素材、人物包、音频和设定图的来源。Poly Haven 海岸资源保留原作者信息，适用 [Poly Haven 的资产许可](https://polyhaven.com/license)。可选人物包分别遵循原发布者及 [Unity Asset Store 条款](https://unity.com/legal/as-terms)。使用这类素材时，单独检查源文件、派生资源和成品分发的授权范围。

## 首页封面

![寒峡行动封面，坦克与炮舰分列英文标题两侧](../design/Cover.png)

首页以「寒峡行动」作为可选取的中文标题。英文题字和海陆构图由内置 imagegen 编辑生成，画面左侧的坦克取材于[主菜单原画](../../Assets/Resources/Front/Strait.png)，右侧的炮舰、钢桥和油台取材于下方的潮门航道插画。首页的地图、交战和登陆画面来自游戏。桌面图标的生成记录见 [图标设计](../design/icon.md)。

<details>
<summary>展开查看封面提示词原文</summary>

输入图顺序为 [Tidewatch.png](../design/Tidewatch.png)、[Strait.png](../../Assets/Resources/Front/Strait.png)。

```text
Use case: typography-led game key art
Asset type: final, exceptionally wide (3:1 landscape) full-bleed cinematic masthead for an original land-and-sea strategy game. Edit and recomposite the two provided paintings into a single coherent dramatic new panoramic view. Image 1 is the source for the teal armored monitor, its white bow stripe, oil derrick and steel bridge. Image 2 supplies the rugged, realistic main battle tank, lit headlights and snowy mountain atmosphere. Match the source vehicles faithfully. No collage, one environment.
Composition: an elegant, almost symmetrical theatrical three-part panorama. At far left, a large powerful tank viewed from the front three quarters, driving down a rocky shore throwing spray, its gun points slightly inwards. At far right a large teal armored monitor surge through bright white breaking waves toward the viewer, a steel truss bridge curving away behind the ship. Keep both chunky silhouettes anchored towards the outer edges, together framing a clean central window of stormy deep petrol-blue mist over a winding Nordic strait. Tiny silhouettes of two fast boats with curling wakes at the bottom center for scale. Dramatic jagged snow mountain silhouettes in the upper corners. Rich deep shadows, arctic steel blue with restrained orange sparks, warm reflected sunlight at the sides and tiny amber running lights. Strong, legible shapes. No shooting at one another.
Typography is the main focus. Centered exactly in the middle, over the dark mist between tank and ship, set these exact English capital letters on ONE single line: "COLD STRAIT". Large tall bold condensed custom industrial sans-serif game logo, broad tracking, premium flat ivory-white ink with a whisper of weathered metal patina, sharply legible even at small sizes. A very thin straight amber hairline beneath the title with a small centered amber compass diamond. The title must have clear space and high contrast, spanning about 50% of the whole canvas width, no overlap from vehicle barrels. No other lettering, badges, numbers, slogans, logos, flags, UI, credits, borders, mockups or watermark. A collectible military epic, composed and hand-painted to the standard of a premium game launch poster. Keep the banner extremely wide.
```

</details>

## 潮门航道插画

![潮门航道概念插画](../design/Tidewatch.png)

这张早期横幅由内置 imagegen 生成，用油台、钢桥和近岸舰艇呈现两条战线。

<details>
<summary>展开查看横幅提示词原文</summary>

```text
Use case: stylized-concept
Asset type: a single cinematic panoramic strategy-game masthead illustration for an original real-time naval and armored tactics game, Cold Strait. This is wide landscape key art intended to span the width of a gameplay manual. Aim for an ultrawide composition, approximately 3:1. No typography at all.
The exact tactical moment: an ice-blue autumn sea channel winds in an S shape between steep conifered rocky headlands. In the foreground to RIGHT, a powerful teal armored river monitor with a single broad naval gun turret, ivory identification stripe, brass vents, charcoal waterline, small warm lights and rotating radar surges toward the middle-left. Render an imposing three-quarter bow view with a boiling white wake cutting across the foreground, sharp silhouettes, rugged plausible engineered details. At LEFT a wedge of two smaller muted teal fast patrol boats bank away through a turquoise channel, their vivid curving white wakes reading like tactical arrows. In the middle distance a side-on steel truss bridge stretches between granite cliffs over the water with TWO small tracked vehicles driving across, ships passing beneath; at the far left a single golden-lit offshore oil derrick with fine dark steel scaffolding and a small amber gas flare. Beyond, a pale atmospheric mountain pass with one restrained red distant enemy ship firing a thin tracer into spray. Well-defined near, middle and far scale, no clutter.
Premium, confident, hand-painted cinematic military illustration, grounded original hard surface industrial design. Elevated oblique angle above the sea. Sombre petrol navy shadows, cold silver armored plates, marine teal, white foamy water, calm cool blue-gray mist broken by warm gold low side light from the left. Keep light focused on the bridged strait and foreground bow, quiet sky only at top edge. Strong purposeful composition even at page-thumbnail width. No people in closeup. No recognizable real nation, text, flags, logos, numbers or real insignia. No letters, title, labels, border, HUD, frame, mockup, watermark or collage. One scene edge to edge. A very wide horizontal banner.
```

</details>
